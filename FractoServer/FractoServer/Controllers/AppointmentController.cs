using Microsoft.AspNetCore.Mvc;
using FractoServer.Data;
using FractoServer.Models;
using FractoServer.DTOs;
using FractoServer.Hubs;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;

namespace FractoServer.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class AppointmentController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IHubContext<NotificationHub> _hubContext;

        public AppointmentController(AppDbContext context, IHubContext<NotificationHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        [HttpPost]
        public async Task<IActionResult> CreateAppointment(CreateAppointmentDto dto)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
                var userNameClaim = User.FindFirst(ClaimTypes.Name);
                if (userIdClaim == null) return Unauthorized(new { message = "Invalid session." });

                int userId = int.Parse(userIdClaim.Value);
                string username = userNameClaim?.Value ?? "A user";

                // Load doctor to include in the notification
                var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.DoctorId == dto.DoctorId);
                if (doctor == null)
                    return BadRequest(new { message = "Invalid doctor selected." });

                // Validate appointment date is not in the past
                if (dto.AppointmentDate < DateTime.Now.AddMinutes(-5))
                    return BadRequest(new { message = "Cannot book an appointment in the past." });

                // Check if this slot is already booked (not cancelled/rejected)
                bool slotTaken = await _context.Appointments.AnyAsync(a =>
                    a.DoctorId == dto.DoctorId &&
                    a.AppointmentDate == dto.AppointmentDate &&
                    a.Status != "Cancelled" && a.Status != "Rejected");

                if (slotTaken)
                {
                    return Conflict(new { message = "This time slot is already booked. Please choose a different slot." });
                }

                var appointment = new Appointment
                {
                    UserId = userId,
                    DoctorId = dto.DoctorId,
                    AppointmentDate = dto.AppointmentDate,
                    Status = "Pending"
                };

                _context.Appointments.Add(appointment);
                await _context.SaveChangesAsync();

                // Notify Admins
                string timeString = dto.AppointmentDate.ToString("MMM dd, yyyy h:mm tt");
                await _hubContext.Clients.Group("Admins").SendAsync("ReceiveNotification", new
                {
                    Type = "NewBooking",
                    Message = $"{username} has requested a new appointment with Dr. {doctor.Name} on {timeString}.",
                    AppointmentId = appointment.AppointmentId
                });

                return Ok(new { message = "Appointment requested successfully. Waiting for admin approval.", appointmentId = appointment.AppointmentId });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"CreateAppointment error: {ex.Message}");
                return StatusCode(500, new { message = "Failed to create appointment. Please try again." });
            }
        }

        [HttpGet("my")]
        public IActionResult GetMyAppointments()
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
                if (userIdClaim == null) return Unauthorized(new { message = "Invalid session." });

                int userId = int.Parse(userIdClaim.Value);

                var appointments = _context.Appointments
                    .Include(a => a.Doctor)
                    .ThenInclude(d => d.Specialization)
                    .Where(a => a.UserId == userId)
                    .OrderByDescending(a => a.AppointmentDate)
                    .Select(a => new AppointmentResponseDto
                    {
                        AppointmentId = a.AppointmentId,
                        DoctorId = a.DoctorId,
                        DoctorName = a.Doctor.Name,
                        Specialization = a.Doctor.Specialization.SpecializationName,
                        City = a.Doctor.City,
                        AppointmentDate = a.AppointmentDate,
                        Status = a.Status
                    })
                    .ToList();

                return Ok(appointments);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"GetMyAppointments error: {ex.Message}");
                return StatusCode(500, new { message = "Failed to load appointments." });
            }
        }

        [HttpGet("booked-slots/{doctorId}")]
        [AllowAnonymous]
        public IActionResult GetBookedSlots(int doctorId, [FromQuery] string? date)
        {
            try
            {
                DateTime targetDate;
                if (string.IsNullOrEmpty(date))
                {
                    targetDate = DateTime.Today;
                }
                else if (!DateTime.TryParse(date, out targetDate))
                {
                    return BadRequest(new { message = "Invalid date format." });
                }
                targetDate = targetDate.Date;

                var bookedSlots = _context.Appointments
                    .Where(a => a.DoctorId == doctorId
                        && a.AppointmentDate.Date == targetDate
                        && a.Status != "Cancelled"
                        && a.Status != "Rejected")
                    .Select(a => a.AppointmentDate)
                    .ToList();

                return Ok(bookedSlots);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"GetBookedSlots error: {ex.Message}");
                return StatusCode(500, new { message = "Failed to load booked slots." });
            }
        }

        [HttpGet("all")]
        [Authorize(Roles = "Admin")]
        public IActionResult GetAllAppointments()
        {
            try
            {
                var appointments = _context.Appointments
                    .Include(a => a.Doctor)
                    .ThenInclude(d => d.Specialization)
                    .Include(a => a.User)
                    .OrderByDescending(a => a.AppointmentDate)
                    .Select(a => new
                    {
                        a.AppointmentId,
                        a.UserId,
                        UserName = a.User.Username,
                        a.DoctorId,
                        DoctorName = a.Doctor.Name,
                        Specialization = a.Doctor.Specialization.SpecializationName,
                        a.AppointmentDate,
                        a.Status
                    })
                    .ToList();

                return Ok(appointments);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"GetAllAppointments error: {ex.Message}");
                return StatusCode(500, new { message = "Failed to load appointments." });
            }
        }

        [HttpPost("approve/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ApproveAppointment(int id)
        {
            try
            {
                var appointment = _context.Appointments.Find(id);
                if (appointment == null) return NotFound(new { message = "Appointment not found." });

                if (appointment.Status != "Pending")
                    return BadRequest(new { message = $"Cannot approve an appointment with status '{appointment.Status}'." });

                appointment.Status = "Confirmed";
                _context.SaveChanges();

                await _hubContext.Clients.Group("User_" + appointment.UserId).SendAsync("ReceiveNotification", new
                {
                    Type = "BookingApproved",
                    Message = "Your appointment has been approved.",
                    AppointmentId = appointment.AppointmentId
                });

                return Ok(new { message = "Appointment approved" });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"ApproveAppointment error: {ex.Message}");
                return StatusCode(500, new { message = "Failed to approve appointment." });
            }
        }

        [HttpPost("reject/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> RejectAppointment(int id)
        {
            try
            {
                var appointment = _context.Appointments.Find(id);
                if (appointment == null) return NotFound(new { message = "Appointment not found." });

                if (appointment.Status != "Pending")
                    return BadRequest(new { message = $"Cannot reject an appointment with status '{appointment.Status}'." });

                appointment.Status = "Rejected";
                _context.SaveChanges();

                await _hubContext.Clients.Group("User_" + appointment.UserId).SendAsync("ReceiveNotification", new
                {
                    Type = "BookingRejected",
                    Message = "Your appointment request was rejected by the admin.",
                    AppointmentId = appointment.AppointmentId
                });

                return Ok(new { message = "Appointment rejected" });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"RejectAppointment error: {ex.Message}");
                return StatusCode(500, new { message = "Failed to reject appointment." });
            }
        }

        [HttpDelete("cancel/{id}")]
        public IActionResult CancelAppointment(int id)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
                var userRoleClaim = User.FindFirst(ClaimTypes.Role);
                if (userIdClaim == null) return Unauthorized(new { message = "Invalid session." });

                int userId = int.Parse(userIdClaim.Value);
                string role = userRoleClaim?.Value ?? "User";

                var appointment = _context.Appointments.Find(id);
                if (appointment == null) return NotFound(new { message = "Appointment not found." });

                if (appointment.Status == "Cancelled")
                    return BadRequest(new { message = "Appointment is already cancelled." });

                // Users can only cancel their own. Admins can cancel any.
                if (role != "Admin" && appointment.UserId != userId)
                {
                    return Forbid();
                }

                appointment.Status = "Cancelled";
                _context.SaveChanges();

                return Ok(new { message = "Appointment cancelled" });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"CancelAppointment error: {ex.Message}");
                return StatusCode(500, new { message = "Failed to cancel appointment." });
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public IActionResult DeleteAppointment(int id)
        {
            try
            {
                var appointment = _context.Appointments.Find(id);
                if (appointment == null) return NotFound(new { message = "Appointment not found." });

                _context.Appointments.Remove(appointment);
                _context.SaveChanges();

                return Ok(new { message = "Appointment deleted" });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"DeleteAppointment error: {ex.Message}");
                return StatusCode(500, new { message = "Failed to delete appointment." });
            }
        }
    }
}