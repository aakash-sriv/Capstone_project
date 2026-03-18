using Microsoft.AspNetCore.Mvc;
using FractoServer.Data;
using FractoServer.Models;
using FractoServer.DTOs;
using Microsoft.EntityFrameworkCore;

namespace FractoServer.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DoctorController : ControllerBase
    {
        private readonly AppDbContext _context;

        public DoctorController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("{id}")]
        public IActionResult GetDoctorById(int id)
        {
            var doctor = _context.Doctors
                .Include(d => d.Specialization)
                .Where(d => d.DoctorId == id)
                .Select(d => new DoctorDto
                {
                    DoctorId = d.DoctorId,
                    Name = d.Name,
                    City = d.City,
                    Rating = d.Rating,
                    Specialization = d.Specialization.SpecializationName
                })
                .FirstOrDefault();

            if (doctor == null) return NotFound();
            return Ok(doctor);
        }

        [HttpGet]
        public IActionResult GetAllDoctors()
        {
            var doctors = _context.Doctors
                .Include(d => d.Specialization)
                .Select(d => new DoctorDto
                {
                    DoctorId = d.DoctorId,
                    Name = d.Name,
                    City = d.City,
                    Rating = d.Rating,
                    Specialization = d.Specialization.SpecializationName
                })
                .ToList();

            return Ok(doctors);
        }

        [HttpGet("search")]
        public IActionResult SearchDoctors(string? city, int? specializationId, double? minRating)
        {
            var query = _context.Doctors
                .Include(d => d.Specialization)
                .AsQueryable();

            if (!string.IsNullOrEmpty(city))
                query = query.Where(d => d.City == city);

            if (specializationId.HasValue)
                query = query.Where(d => d.SpecializationId == specializationId);

            if (minRating.HasValue)
                query = query.Where(d => d.Rating >= minRating);

            var doctors = query
                .Select(d => new DoctorDto
                {
                    DoctorId = d.DoctorId,
                    Name = d.Name,
                    City = d.City,
                    Rating = d.Rating,
                    Specialization = d.Specialization.SpecializationName
                })
                .ToList();

            return Ok(doctors);
        }

        [HttpPost]
        public IActionResult AddDoctor(DoctorDto dto)
        {
            var doctor = new Doctor
            {
                Name = dto.Name,
                City = dto.City,
                Rating = dto.Rating,
                //Specialization = dto.Specialization
            };

            _context.Doctors.Add(doctor);
            _context.SaveChangesAsync();

            return Ok(doctor);
        }
    }
}