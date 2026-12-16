using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using shop_project.data;
using shop_project.DTO;
using shop_project.Extensions;
using shop_project.Models;
using shop_project.Services;

namespace shop_project.Controllers
{
    [Route("api/[controller]")]
    public class ProductsController : ApiControllerBase
    {
        private readonly AppDbContext _context;

        private readonly IImageStore _images;

        public ProductsController(AppDbContext context, IImageStore images)
        {
            _context = context;
            _images = images;
        }

        private static readonly System.Linq.Expressions.Expression<Func<Product, ProductDto>> Projection = p => new ProductDto
        {
            Id = p.Id, Name = p.Name, Description = p.Description, Price = p.Price,
            Stock = p.Stock, MinStock = p.MinStock, CategoryId = p.CategoryId, Category = p.Category,
            Type = p.Type, CoinAmount = p.CoinAmount, GamePointsAmount = p.GamePointsAmount, Status = p.Status,
            CreatedAt = p.CreatedAt, UpdatedAt = p.UpdatedAt,
            ImageUrl = p.Images.OrderBy(i => i.SortOrder).ThenBy(i => i.Id).Select(i => ImageStore.UrlPrefix + i.FileName).FirstOrDefault()
        };

        /// <summary>Catalogue with search and filters: ?search=&amp;categoryId=&amp;minPrice=&amp;maxPrice=&amp;inStock=true</summary>
        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<List<ProductDto>>> GetAll(
            string? search, int? categoryId, decimal? minPrice, decimal? maxPrice, bool? inStock,
            bool includeInactive = false)
        {
            var query = _context.Products.AsNoTracking().AsQueryable();

            if (!(includeInactive && IsStaff))
                query = query.Where(p => p.Status == ProductStatus.Active);

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(p => p.Name.Contains(search) || (p.Description != null && p.Description.Contains(search)));
            if (categoryId != null) query = query.Where(p => p.CategoryId == categoryId);
            if (minPrice != null) query = query.Where(p => p.Price >= minPrice);
            if (maxPrice != null) query = query.Where(p => p.Price <= maxPrice);
            if (inStock == true) query = query.Where(p => p.Stock > 0);

            return Ok(await query.OrderBy(p => p.Name).Select(Projection).ToListAsync());
        }

        [HttpGet("{id:int}")]
        [AllowAnonymous]
        public async Task<ActionResult<ProductDto>> GetById(int id)
        {
            var product = await _context.Products.AsNoTracking()
                .Where(p => p.Id == id).Select(Projection).FirstOrDefaultAsync();

            if (product == null) return NotFound();
            if (product.Status != ProductStatus.Active && !IsStaff) return NotFound();

            product.Images = await _context.ProductImages.AsNoTracking().Where(i => i.ProductId == id)
                .OrderBy(i => i.SortOrder).ThenBy(i => i.Id)
                .Select(i => new ProductImageDto { Id = i.Id, Url = ImageStore.UrlPrefix + i.FileName, SortOrder = i.SortOrder })
                .ToListAsync();
            for (int k = 0; k < product.Images.Count; k++) product.Images[k].IsMain = k == 0;
            return Ok(product);
        }

        [HttpGet("by-name/{name}")]
        [AllowAnonymous]
        public async Task<ActionResult<ProductDto>> GetByName(string name)
        {
            var product = await _context.Products.AsNoTracking()
                .Where(p => p.Name == name && p.Status == ProductStatus.Active)
                .Select(Projection).FirstOrDefaultAsync();

            return product == null
                ? NotFound(new { message = $"No product named '{name}' was found." })
                : Ok(product);
        }

        /// <summary>Products whose stock is at or below their minimum level (staff only).</summary>
        [HttpGet("low-stock")]
        [Authorize(Roles = Roles.Staff)]
        public async Task<ActionResult<List<ProductDto>>> LowStock() =>
            Ok(await _context.Products.AsNoTracking()
                .Where(p => p.Status == ProductStatus.Active && p.Stock <= p.MinStock)
                .OrderBy(p => p.Stock).Select(Projection).ToListAsync());

        [HttpPost]
        [Authorize(Roles = Roles.Staff)]
        public async Task<ActionResult<ProductDto>> Create(CreateProductDto dto)
        {
            var product = new Product { CreatedAt = DateTime.UtcNow };
            var error = await ApplyAsync(product, dto);
            if (error != null) return error;

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = product.Id }, Projection.Compile()(product));
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = Roles.Staff)]
        public async Task<IActionResult> Update(int id, UpdateProductDto dto)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();

            var error = await ApplyAsync(product, dto);
            if (error != null) return error;
            product.UpdatedAt = DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new { message = "The product was changed by someone else. Reload and retry." });
            }
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = Roles.Staff)]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();

            var filesToDelete = new List<string>();

            if (await _context.OrderItems.AnyAsync(oi => oi.ProductId == id))
            {
                product.Status = ProductStatus.Inactive;
                product.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                _context.CartItems.RemoveRange(_context.CartItems.Where(ci => ci.ProductId == id));
                filesToDelete = await _context.ProductImages.Where(i => i.ProductId == id).Select(i => i.FileName).ToListAsync();
                _context.Products.Remove(product);
            }

            await _context.SaveChangesAsync();
            foreach (var f in filesToDelete) _images.Delete(f);
            return NoContent();
        }

        /// <summary>Uploads one picture (multipart form field "file"). JPEG, PNG, GIF or WebP, up to 5 MB, up to 8 per product.</summary>
        [HttpPost("{id:int}/images")]
        [Authorize(Roles = Roles.Staff)]
        [RequestSizeLimit(ImageStore.MaxBytes + 512 * 1024)]
        public async Task<ActionResult<ProductImageDto>> UploadImage(int id, IFormFile file)
        {
            if (!await _context.Products.AnyAsync(p => p.Id == id)) return NotFound();

            int count = await _context.ProductImages.CountAsync(i => i.ProductId == id);
            if (count >= ImageStore.MaxImagesPerProduct)
                return BadRequest(new { message = $"A product can have at most {ImageStore.MaxImagesPerProduct} pictures." });

            var (fileName, contentType, error) = await _images.SaveProductImageAsync(file);
            if (error != null) return BadRequest(new { message = error });

            int next = count == 0 ? 0 : await _context.ProductImages.Where(i => i.ProductId == id).MaxAsync(i => i.SortOrder) + 1;
            var image = new ProductImage
            {
                ProductId = id, FileName = fileName!, ContentType = contentType!, SizeBytes = (int)file.Length, SortOrder = next
            };
            _context.ProductImages.Add(image);
            await _context.SaveChangesAsync();

            return StatusCode(StatusCodes.Status201Created,
                new ProductImageDto { Id = image.Id, Url = ImageStore.UrlPrefix + image.FileName, SortOrder = image.SortOrder, IsMain = next == 0 });
        }

        [HttpDelete("{id:int}/images/{imageId:int}")]
        [Authorize(Roles = Roles.Staff)]
        public async Task<IActionResult> DeleteImage(int id, int imageId)
        {
            var image = await _context.ProductImages.FirstOrDefaultAsync(i => i.Id == imageId && i.ProductId == id);
            if (image == null) return NotFound();
            string fileName = image.FileName;
            _context.ProductImages.Remove(image);
            await _context.SaveChangesAsync();
            _images.Delete(fileName);
            return NoContent();
        }

        /// <summary>Makes this picture the main one (shown first in the shop); the others keep their order.</summary>
        [HttpPut("{id:int}/images/{imageId:int}/main")]
        [Authorize(Roles = Roles.Staff)]
        public async Task<IActionResult> MakeMainImage(int id, int imageId)
        {
            var all = await _context.ProductImages.Where(i => i.ProductId == id)
                .OrderBy(i => i.SortOrder).ThenBy(i => i.Id).ToListAsync();
            var chosen = all.FirstOrDefault(i => i.Id == imageId);
            if (chosen == null) return NotFound();

            all.Remove(chosen);
            all.Insert(0, chosen);
            for (int k = 0; k < all.Count; k++) all[k].SortOrder = k;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        private async Task<ActionResult?> ApplyAsync(Product product, CreateProductDto dto)
        {
            if (dto.Type == ProductTypes.GameCurrency)
                return BadRequest(new { message = "Coins cannot be sold as a product. Customers earn them when they buy other products." });
            string? categoryName = null;
            if (dto.CategoryId != null)
            {
                categoryName = await _context.Categories.Where(c => c.Id == dto.CategoryId)
                    .Select(c => c.Name).FirstOrDefaultAsync();
                if (categoryName == null)
                    return BadRequest(new { message = "Category does not exist." });
            }

            product.Name = dto.Name.Trim();
            product.Description = dto.Description;
            product.Price = dto.Price;
            product.Stock = dto.Stock;
            product.MinStock = dto.MinStock;
            product.CategoryId = dto.CategoryId;
            product.Category = categoryName;
            product.Type = dto.Type;
            product.CoinAmount = dto.Type == ProductTypes.GameCurrency ? dto.CoinAmount : 0;
            product.GamePointsAmount = dto.Type == ProductTypes.GamePoints ? Math.Max(1, dto.GamePointsAmount) : 0;
            product.Status = dto.Status;
            return null;
        }
    }
}
