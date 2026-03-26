using Microsoft.AspNetCore.Mvc;
using FractoServer.Data;
using FractoServer.Models;

namespace FractoServer.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SpecializationController : ControllerBase
    {
        private readonly AppDbContext _context;

        public SpecializationController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult GetAll()
        {
            try
            {
                return Ok(_context.Specializations.ToList());
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"GetAll specializations error: {ex.Message}");
                return StatusCode(500, new { message = "Failed to load specializations." });
            }
        }

        [HttpPost]
        public IActionResult AddSpecialization(Specialization specialization)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(specialization.SpecializationName))
                    return BadRequest(new { message = "Specialization name is required." });

                _context.Specializations.Add(specialization);
                _context.SaveChanges();

                return Ok(new { message = "Specialization added.", specialization });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"AddSpecialization error: {ex.Message}");
                return StatusCode(500, new { message = "Failed to add specialization." });
            }
        }
    }
}