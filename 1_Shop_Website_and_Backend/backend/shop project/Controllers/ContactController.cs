using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using shop_project.data;
using shop_project.DTO;
using shop_project.Extensions;
using shop_project.Models;

namespace shop_project.Controllers
{
    /// <summary>The "Contact us" form. Anyone can send (limited to 5 per minute per address); staff read the inbox.</summary>
    [Route("api/[controller]")]
    public class ContactController : ApiControllerBase
    {
        private readonly AppDbContext _context;
        public ContactController(AppDbContext context) => _context = context;

        [HttpPost]
        [AllowAnonymous]
        [EnableRateLimiting("contact")]
        public async Task<IActionResult> Send(SendContactDto dto)
        {
            _context.ContactMessages.Add(new ContactMessage
            {
                Name = dto.Name.Trim(),
                Email = dto.Email.Trim(),
                Subject = dto.Subject.Trim(),
                Message = dto.Message.Trim(),
                UserId = User.Identity?.IsAuthenticated == true ? CurrentUserId : null
            });
            await _context.SaveChangesAsync();
            return StatusCode(StatusCodes.Status201Created, new { message = "Thank you! Your message was sent." });
        }

        [HttpGet]
        [Authorize(Roles = Roles.Staff)]
        public async Task<ActionResult<List<ContactMessageDto>>> GetAll() =>
            Ok(await _context.ContactMessages.AsNoTracking().OrderByDescending(m => m.CreatedAt)
                .Select(m => new ContactMessageDto
                {
                    Id = m.Id, Name = m.Name, Email = m.Email, Subject = m.Subject, Message = m.Message,
                    CreatedAt = m.CreatedAt, IsRead = m.IsRead, UserId = m.UserId
                }).ToListAsync());

        [HttpPut("{id:int}/read")]
        [Authorize(Roles = Roles.Staff)]
        public async Task<IActionResult> SetRead(int id, SetReadDto dto)
        {
            var m = await _context.ContactMessages.FindAsync(id);
            if (m == null) return NotFound();
            m.IsRead = dto.IsRead;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = Roles.Staff)]
        public async Task<IActionResult> Delete(int id)
        {
            var m = await _context.ContactMessages.FindAsync(id);
            if (m == null) return NotFound();
            _context.ContactMessages.Remove(m);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
