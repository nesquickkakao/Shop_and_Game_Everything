using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using shop_project.data;
using shop_project.DTO;
using shop_project.Extensions;
using shop_project.Models;

namespace shop_project.Controllers
{
    /// <summary>"What is new" posts about the web site. Everyone may read; staff write.</summary>
    [Route("api/[controller]")]
    public class UpdatesController : ApiControllerBase
    {
        private readonly AppDbContext _context;
        public UpdatesController(AppDbContext context) => _context = context;

        private static SiteUpdateDto ToDto(SiteUpdate u) => new()
        {
            Id = u.Id, Title = u.Title, Body = u.Body, CreatedAt = u.CreatedAt, UpdatedAt = u.UpdatedAt, AuthorName = u.AuthorName
        };

        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<List<SiteUpdateDto>>> GetAll() =>
            Ok(await _context.SiteUpdates.AsNoTracking().OrderByDescending(u => u.CreatedAt)
                .Select(u => new SiteUpdateDto
                {
                    Id = u.Id, Title = u.Title, Body = u.Body, CreatedAt = u.CreatedAt,
                    UpdatedAt = u.UpdatedAt, AuthorName = u.AuthorName
                }).ToListAsync());

        [HttpGet("{id:int}")]
        [AllowAnonymous]
        public async Task<ActionResult<SiteUpdateDto>> GetById(int id)
        {
            var u = await _context.SiteUpdates.FindAsync(id);
            return u == null ? NotFound() : Ok(ToDto(u));
        }

        [HttpPost]
        [Authorize(Roles = Roles.Staff)]
        public async Task<ActionResult<SiteUpdateDto>> Create(SaveSiteUpdateDto dto)
        {
            var u = new SiteUpdate
            {
                Title = dto.Title.Trim(), Body = dto.Body.Trim(), CreatedAt = DateTime.UtcNow,
                AuthorName = User.Identity?.Name
            };
            _context.SiteUpdates.Add(u);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetById), new { id = u.Id }, ToDto(u));
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = Roles.Staff)]
        public async Task<IActionResult> Update(int id, SaveSiteUpdateDto dto)
        {
            var u = await _context.SiteUpdates.FindAsync(id);
            if (u == null) return NotFound();
            u.Title = dto.Title.Trim();
            u.Body = dto.Body.Trim();
            u.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = Roles.Staff)]
        public async Task<IActionResult> Delete(int id)
        {
            var u = await _context.SiteUpdates.FindAsync(id);
            if (u == null) return NotFound();
            _context.SiteUpdates.Remove(u);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
