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
            return Ok(_context.Specializations.ToList());
        }

        [HttpPost]
        public IActionResult AddSpecialization(Specialization specialization)
        {
            _context.Specializations.Add(specialization);
            _context.SaveChanges();

            return Ok(specialization);
        }
    }
}