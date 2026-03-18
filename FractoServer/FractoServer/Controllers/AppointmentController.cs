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
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            var userNameClaim = User.FindFirst(ClaimTypes.Name);
            if (userIdClaim == null) return Unauthorized();

            int userId = int.Parse(userIdClaim.Value);
            string username = userNameClaim?.Value ?? "A user";

            var appointment = new Appointment
            {
                UserId = userId,
                DoctorId = dto.DoctorId,
                AppointmentDate = dto.AppointmentDate,
                Status = "Pending" // Regular users book as Pending
            };

            _context.Appointments.Add(appointment);
            _context.SaveChanges();

            // Notify Admins
            await _hubContext.Clients.Group("Admins").SendAsync("ReceiveNotification", new
            {
                Type = "NewBooking",
                Message = $"{username} has requested a new appointment.",
                AppointmentId = appointment.AppointmentId
            });

            return Ok(new { message = "Appointment requested successfully. Waiting for admin approval.", appointmentId = appointment.AppointmentId });
        }

        [HttpGet("my")]
        public IActionResult GetMyAppointments()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null) return Unauthorized();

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

        [HttpGet("all")]
        [Authorize(Roles = "Admin")]
        public IActionResult GetAllAppointments()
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

        [HttpPost("approve/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ApproveAppointment(int id)
        {
            var appointment = _context.Appointments.Find(id);
            if (appointment == null) return NotFound();

            appointment.Status = "Confirmed";
            _context.SaveChanges();

            // Notify User
            await _hubContext.Clients.Group("User_" + appointment.UserId).SendAsync("ReceiveNotification", new
            {
                Type = "BookingApproved",
                Message = "Your appointment with Dr. has been approved.",
                AppointmentId = appointment.AppointmentId
            });

            return Ok(new { message = "Appointment approved" });
        }

        [HttpPost("reject/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> RejectAppointment(int id)
        {
            var appointment = _context.Appointments.Find(id);
            if (appointment == null) return NotFound();

            appointment.Status = "Rejected";
            _context.SaveChanges();

            // Notify User
            await _hubContext.Clients.Group("User_" + appointment.UserId).SendAsync("ReceiveNotification", new
            {
                Type = "BookingRejected",
                Message = "Your appointment request was rejected by the admin.",
                AppointmentId = appointment.AppointmentId
            });

            return Ok(new { message = "Appointment rejected" });
        }

        [HttpDelete("cancel/{id}")]
        public IActionResult CancelAppointment(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            var userRoleClaim = User.FindFirst(ClaimTypes.Role);
            if (userIdClaim == null) return Unauthorized();

            int userId = int.Parse(userIdClaim.Value);
            string role = userRoleClaim?.Value ?? "User";

            var appointment = _context.Appointments.Find(id);
            if (appointment == null) return NotFound();

            // Users can only cancel their own. Admins can cancel any.
            if (role != "Admin" && appointment.UserId != userId)
            {
                return Forbid();
            }

            appointment.Status = "Cancelled";
            _context.SaveChanges();

            return Ok(new { message = "Appointment cancelled" });
        }

        // Hard delete for admins to clean up old logs
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public IActionResult DeleteAppointment(int id)
        {
            var appointment = _context.Appointments.Find(id);
            if (appointment == null) return NotFound();

            _context.Appointments.Remove(appointment);
            _context.SaveChanges();

            return Ok(new { message = "Appointment deleted" });
        }
    }
}