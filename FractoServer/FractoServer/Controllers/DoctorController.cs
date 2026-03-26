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
            try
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

                if (doctor == null)
                    return NotFound(new { message = "Doctor not found." });

                return Ok(doctor);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"GetDoctorById error: {ex.Message}");
                return StatusCode(500, new { message = "Failed to load doctor details." });
            }
        }

        [HttpGet]
        public IActionResult GetAllDoctors()
        {
            try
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
            catch (Exception ex)
            {
                Console.Error.WriteLine($"GetAllDoctors error: {ex.Message}");
                return StatusCode(500, new { message = "Failed to load doctors." });
            }
        }

        [HttpGet("search")]
        public IActionResult SearchDoctors(string? city, int? specializationId, double? minRating)
        {
            try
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
            catch (Exception ex)
            {
                Console.Error.WriteLine($"SearchDoctors error: {ex.Message}");
                return StatusCode(500, new { message = "Failed to search doctors." });
            }
        }

        [HttpPost]
        public IActionResult AddDoctor(DoctorDto dto)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(dto.Name))
                    return BadRequest(new { message = "Doctor name is required." });

                if (string.IsNullOrWhiteSpace(dto.Specialization))
                    return BadRequest(new { message = "Specialization is required." });

                var spec = _context.Specializations.FirstOrDefault(s => s.SpecializationName == dto.Specialization);
                if (spec == null)
                    return BadRequest(new { message = "Invalid specialization provided." });

                var doctor = new Doctor
                {
                    Name = dto.Name,
                    City = dto.City,
                    Rating = dto.Rating,
                    SpecializationId = spec.SpecializationId,
                    ImageUrl = dto.ImageUrl
                };

                _context.Doctors.Add(doctor);
                _context.SaveChanges();

                return Ok(new { message = "Doctor added successfully.", doctorId = doctor.DoctorId });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"AddDoctor error: {ex.Message}");
                return StatusCode(500, new { message = "Failed to add doctor." });
            }
        }

        [HttpPut("{id}")]
        public IActionResult UpdateDoctor(int id, [FromBody] DoctorDto dto)
        {
            try
            {
                var doctor = _context.Doctors.Find(id);
                if (doctor == null)
                    return NotFound(new { message = "Doctor not found." });

                if (string.IsNullOrWhiteSpace(dto.Name))
                    return BadRequest(new { message = "Doctor name is required." });

                if (string.IsNullOrWhiteSpace(dto.Specialization))
                    return BadRequest(new { message = "Specialization is required." });

                var spec = _context.Specializations.FirstOrDefault(s => s.SpecializationName == dto.Specialization);
                if (spec == null)
                    return BadRequest(new { message = "Invalid specialization provided." });

                doctor.Name = dto.Name;
                doctor.City = dto.City;
                doctor.Rating = dto.Rating;
                doctor.SpecializationId = spec.SpecializationId;
                doctor.ImageUrl = dto.ImageUrl;

                _context.SaveChanges();

                return Ok(new { message = "Doctor updated successfully." });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"UpdateDoctor error: {ex.Message}");
                return StatusCode(500, new { message = "Failed to update doctor." });
            }
        }

        [HttpDelete("{id}")]
        public IActionResult DeleteDoctor(int id)
        {
            try
            {
                var doctor = _context.Doctors.Find(id);
                if (doctor == null)
                    return NotFound(new { message = "Doctor not found." });

                // Manually delete related appointments and ratings to avoid FK constraint errors
                var appointments = _context.Appointments.Where(a => a.DoctorId == id).ToList();
                _context.Appointments.RemoveRange(appointments);

                var ratings = _context.Ratings.Where(r => r.DoctorId == id).ToList();
                _context.Ratings.RemoveRange(ratings);

                // Finally remove the doctor
                _context.Doctors.Remove(doctor);
                _context.SaveChanges();

                return Ok(new { message = "Doctor deleted successfully." });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"DeleteDoctor error: {ex.Message}");
                return StatusCode(500, new { message = "Failed to delete doctor." });
            }
        }
    }
}