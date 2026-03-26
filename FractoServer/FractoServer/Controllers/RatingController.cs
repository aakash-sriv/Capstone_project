using System.Text.Json;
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

        private static DateTime AppointmentInstantUtc(DateTime stored)
        {
            return stored.Kind switch
            {
                DateTimeKind.Utc => stored,
                DateTimeKind.Local => stored.ToUniversalTime(),
                _ => DateTime.SpecifyKind(stored, DateTimeKind.Utc),
            };
        }

        private static bool TryReadInt(JsonElement obj, string camelName, out int value)
        {
            value = 0;
            if (obj.ValueKind != JsonValueKind.Object)
                return false;
            if (!obj.TryGetProperty(camelName, out var el))
                return false;
            if (el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out value))
                return true;
            if (el.ValueKind == JsonValueKind.String && int.TryParse(el.GetString(), out value))
                return true;
            return false;
        }

        private static string? ReadOptionalComment(JsonElement obj)
        {
            if (!obj.TryGetProperty("comment", out var el) || el.ValueKind != JsonValueKind.String)
                return null;
            var s = el.GetString();
            return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        }

        /// <summary>
        /// Submit a rating. User comes only from the JWT. Body: appointmentId, score (1–5), optional comment.
        /// Allowed when that appointment belongs to the user and the appointment time is in the past.
        /// </summary>
        [HttpPost]
        public IActionResult AddRating([FromBody] JsonElement body)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
                if (userIdClaim == null) return Unauthorized(new { message = "Invalid session." });

                int userId = int.Parse(userIdClaim.Value);

                if (body.ValueKind != JsonValueKind.Object)
                    return BadRequest(new { message = "Send a JSON object with appointmentId and score." });

                if (!TryReadInt(body, "appointmentId", out var appointmentId) || appointmentId <= 0)
                    return BadRequest(new { message = "appointmentId is required." });

                if (!TryReadInt(body, "score", out var score))
                    return BadRequest(new { message = "score is required." });

                if (score < 1 || score > 5)
                    return BadRequest(new { message = "score must be between 1 and 5." });

                var comment = ReadOptionalComment(body);

                var appointment = _context.Appointments
                    .FirstOrDefault(a => a.AppointmentId == appointmentId && a.UserId == userId);

                if (appointment == null)
                    return BadRequest(new { message = "No matching appointment for your account." });

                if (appointment.Status is "Cancelled" or "Rejected")
                    return BadRequest(new { message = "This appointment cannot be rated." });

                var apptUtc = AppointmentInstantUtc(appointment.AppointmentDate);
                if (apptUtc > DateTime.UtcNow)
                    return BadRequest(new { message = "You can only rate after your appointment time has passed." });

                var doctorId = appointment.DoctorId;

                var alreadyRated = _context.Ratings.Any(r =>
                    r.DoctorId == doctorId &&
                    r.UserId == userId);

                if (alreadyRated)
                    return BadRequest(new { message = "You have already rated this doctor." });

                var rating = new Rating
                {
                    DoctorId = doctorId,
                    UserId = userId,
                    Score = score,
                    Comment = comment,
                };

                _context.Ratings.Add(rating);
                _context.SaveChanges();

                var doctorRatings = _context.Ratings
                    .Where(r => r.DoctorId == doctorId)
                    .ToList();

                var avgRating = doctorRatings.Average(r => r.Score);

                var doctor = _context.Doctors.Find(doctorId);

                if (doctor != null)
                {
                    doctor.Rating = avgRating;
                    _context.SaveChanges();
                }

                return Ok(new { ratingId = rating.RatingId, message = "Rating submitted." });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"AddRating error: {ex.Message}");
                return StatusCode(500, new { message = "Failed to submit rating." });
            }
        }

        [HttpGet("doctor/{doctorId}")]
        public IActionResult GetDoctorRatings(int doctorId)
        {
            try
            {
                var rows = _context.Ratings
                    .Where(r => r.DoctorId == doctorId)
                    .Select(r => new
                    {
                        r.RatingId,
                        r.DoctorId,
                        r.UserId,
                        r.Score,
                        r.Comment,
                    })
                    .ToList();

                return Ok(rows);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"GetDoctorRatings error: {ex.Message}");
                return StatusCode(500, new { message = "Failed to load ratings." });
            }
        }

        [HttpGet("my-doctors")]
        public IActionResult GetMyRatedDoctorIds()
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
                if (userIdClaim == null) return Unauthorized(new { message = "Invalid session." });

                int userId = int.Parse(userIdClaim.Value);

                var ids = _context.Ratings
                    .Where(r => r.UserId == userId)
                    .Select(r => r.DoctorId)
                    .Distinct()
                    .ToList();

                return Ok(ids);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"GetMyRatedDoctorIds error: {ex.Message}");
                return StatusCode(500, new { message = "Failed to load rated doctors." });
            }
        }
    }
}
