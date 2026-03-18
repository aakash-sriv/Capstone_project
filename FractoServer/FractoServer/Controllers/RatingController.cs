using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using FractoServer.Data;
using FractoServer.Models;
using System.Security.Claims;

namespace FractoServer.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class RatingController : ControllerBase
    {
        private readonly AppDbContext _context;

        public RatingController(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Add a rating for a doctor by the currently logged-in user.
        /// Only allowed if the user has a Confirmed appointment with this doctor in the past.
        /// </summary>
        [HttpPost]
        public IActionResult AddRating([FromBody] Rating rating)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null) return Unauthorized();

            int userId = int.Parse(userIdClaim.Value);

            // Ensure the user has at least one confirmed, past appointment with this doctor
            var now = DateTime.UtcNow;
            var hasCompletedAppointment = _context.Appointments.Any(a =>
                a.UserId == userId &&
                a.DoctorId == rating.DoctorId &&
                a.Status == "Confirmed" &&
                a.AppointmentDate <= now);

            if (!hasCompletedAppointment)
            {
                return BadRequest("You can only rate doctors after a confirmed appointment has been completed.");
            }

            // Prevent duplicate ratings for the same doctor by the same user (simple rule)
            var alreadyRated = _context.Ratings.Any(r =>
                r.DoctorId == rating.DoctorId &&
                r.UserId == userId);

            if (alreadyRated)
            {
                return BadRequest("You have already rated this doctor.");
            }

            rating.UserId = userId;

            _context.Ratings.Add(rating);
            _context.SaveChanges();

            // Recalculate doctor's average rating
            var doctorRatings = _context.Ratings
                .Where(r => r.DoctorId == rating.DoctorId)
                .ToList();

            var avgRating = doctorRatings.Average(r => r.Score);

            var doctor = _context.Doctors.Find(rating.DoctorId);

            if (doctor != null)
            {
                doctor.Rating = avgRating;
                _context.SaveChanges();
            }

            return Ok(rating);
        }

        [HttpGet("doctor/{doctorId}")]
        public IActionResult GetDoctorRatings(int doctorId)
        {
            var ratings = _context.Ratings
                .Where(r => r.DoctorId == doctorId)
                .ToList();

            return Ok(ratings);
        }
    }
}