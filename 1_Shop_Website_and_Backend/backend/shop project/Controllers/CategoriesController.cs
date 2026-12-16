using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using shop_project.data;
using shop_project.DTO;
using shop_project.Extensions;
using shop_project.Models;

namespace shop_project.Controllers
{
    [Route("api/[controller]")]
    public class CategoriesController : ApiControllerBase
    {
        private readonly AppDbContext _context;

        public CategoriesController(AppDbContext context) => _context = context;

        private static CategoryDto ToDto(Category c) => new()
        {
            Id = c.Id, Name = c.Name, ParentId = c.ParentId, Description = c.Description, Image = c.Image
        };

        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<List<CategoryDto>>> GetAll()
        {
            var list = await _context.Categories.AsNoTracking().OrderBy(c => c.Name)
                .Select(c => new CategoryDto
                {
                    Id = c.Id, Name = c.Name, ParentId = c.ParentId, Description = c.Description, Image = c.Image
                }).ToListAsync();
            return Ok(list);
        }

        [HttpGet("{id:int}")]
        [AllowAnonymous]
        public async Task<ActionResult<CategoryDto>> GetById(int id)
        {
            var c = await _context.Categories.FindAsync(id);
            return c == null ? NotFound() : Ok(ToDto(c));
        }

        [HttpPost]
        [Authorize(Roles = Roles.Staff)]
        public async Task<ActionResult<CategoryDto>> Create(SaveCategoryDto dto)
        {
            if (dto.ParentId != null && !await _context.Categories.AnyAsync(c => c.Id == dto.ParentId))
                return BadRequest(new { message = "Parent category does not exist." });

            var category = new Category
            {
                Name = dto.Name.Trim(), ParentId = dto.ParentId, Description = dto.Description, Image = dto.Image
            };
            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = category.Id }, ToDto(category));
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = Roles.Staff)]
        public async Task<IActionResult> Update(int id, SaveCategoryDto dto)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound();

            if (dto.ParentId != null)
            {
                if (!await _context.Categories.AnyAsync(c => c.Id == dto.ParentId))
                    return BadRequest(new { message = "Parent category does not exist." });

                int? cursor = dto.ParentId;
                while (cursor != null)
                {
                    if (cursor == id)
                        return BadRequest(new { message = "A category cannot be its own ancestor." });
                    cursor = await _context.Categories.Where(c => c.Id == cursor)
                        .Select(c => c.ParentId).FirstOrDefaultAsync();
                }
            }

            category.Name = dto.Name.Trim();
            category.ParentId = dto.ParentId;
            category.Description = dto.Description;
            category.Image = dto.Image;

            await _context.Products.Where(p => p.CategoryId == id)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Category, category.Name));

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = Roles.Staff)]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound();

            if (await _context.Categories.AnyAsync(c => c.ParentId == id))
                return Conflict(new { message = "Delete or move its sub-categories first." });
            if (await _context.Products.AnyAsync(p => p.CategoryId == id))
                return Conflict(new { message = "This category still has products." });

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
