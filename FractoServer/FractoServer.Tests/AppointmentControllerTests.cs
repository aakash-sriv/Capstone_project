using FractoServer.Controllers;
using FractoServer.Data;
using FractoServer.DTOs;
using FractoServer.Hubs;
using FractoServer.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Moq;
using System.Security.Claims;

namespace FractoServer.Tests;

public class AppointmentControllerTests
{
    private AppDbContext GetInMemoryContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new AppDbContext(options);
    }

    private IHubContext<NotificationHub> GetMockHubContext()
    {
        var mockClients = new Mock<IHubClients>();
        var mockClientProxy = new Mock<IClientProxy>();
        mockClients.Setup(c => c.Group(It.IsAny<string>())).Returns(mockClientProxy.Object);
        var mockHub = new Mock<IHubContext<NotificationHub>>();
        mockHub.Setup(h => h.Clients).Returns(mockClients.Object);
        return mockHub.Object;
    }

    private ClaimsPrincipal GetUserPrincipal(int userId = 1, string username = "testuser", string role = "User")
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name, username),
            new Claim(ClaimTypes.Role, role)
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
    }

    private AppointmentController CreateController(AppDbContext context, ClaimsPrincipal? user = null)
    {
        var controller = new AppointmentController(context, GetMockHubContext());
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user ?? GetUserPrincipal() }
        };
        return controller;
    }

    private void SeedDoctor(AppDbContext context)
    {
        if (!context.Specializations.Any())
        {
            context.Specializations.Add(new Specialization { SpecializationId = 1, SpecializationName = "Cardiology" });
        }
        if (!context.Doctors.Any())
        {
            context.Doctors.Add(new Doctor { DoctorId = 1, Name = "Dr. Test", City = "Mumbai", Rating = 4.5, SpecializationId = 1 });
        }
        context.SaveChanges();
    }

    [Fact]
    public async Task CreateAppointment_ValidData_ReturnsOk()
    {
        var context = GetInMemoryContext("Create_Valid");
        SeedDoctor(context);

        var controller = CreateController(context);
        var dto = new CreateAppointmentDto
        {
            DoctorId = 1,
            AppointmentDate = DateTime.Now.AddDays(1)
        };

        var result = await controller.CreateAppointment(dto);

        Assert.IsType<OkObjectResult>(result);
        Assert.Single(context.Appointments);
    }

    [Fact]
    public async Task CreateAppointment_InvalidDoctor_ReturnsBadRequest()
    {
        var context = GetInMemoryContext("Create_InvalidDoc");
        SeedDoctor(context);

        var controller = CreateController(context);
        var dto = new CreateAppointmentDto
        {
            DoctorId = 999,
            AppointmentDate = DateTime.Now.AddDays(1)
        };

        var result = await controller.CreateAppointment(dto);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task CreateAppointment_DuplicateSlot_ReturnsConflict()
    {
        var context = GetInMemoryContext("Create_Duplicate");
        SeedDoctor(context);

        var apptDate = DateTime.Now.AddDays(1);
        context.Appointments.Add(new Appointment { UserId = 2, DoctorId = 1, AppointmentDate = apptDate, Status = "Pending" });
        context.SaveChanges();

        var controller = CreateController(context);
        var dto = new CreateAppointmentDto { DoctorId = 1, AppointmentDate = apptDate };

        var result = await controller.CreateAppointment(dto);

        Assert.IsType<ConflictObjectResult>(result);
    }

    [Fact]
    public void GetMyAppointments_ReturnsUserAppointments()
    {
        var context = GetInMemoryContext("GetMy_Appts");
        SeedDoctor(context);
        context.Users.Add(new User { UserId = 1, Username = "testuser", Password = "pass", Role = "User" });
        context.Appointments.Add(new Appointment { UserId = 1, DoctorId = 1, AppointmentDate = DateTime.Now.AddDays(1), Status = "Pending" });
        context.Appointments.Add(new Appointment { UserId = 2, DoctorId = 1, AppointmentDate = DateTime.Now.AddDays(2), Status = "Pending" });
        context.SaveChanges();

        var controller = CreateController(context);
        var result = controller.GetMyAppointments();

        var okResult = Assert.IsType<OkObjectResult>(result);
        var appointments = Assert.IsAssignableFrom<System.Collections.IEnumerable>(okResult.Value);
        Assert.Single(appointments.Cast<object>()); // Only user 1's appointments
    }

    [Fact]
    public void GetBookedSlots_ReturnsBookedDateTimes()
    {
        var context = GetInMemoryContext("Booked_Slots");
        SeedDoctor(context);
        var tomorrow = DateTime.Today.AddDays(1).AddHours(10);
        context.Appointments.Add(new Appointment { UserId = 1, DoctorId = 1, AppointmentDate = tomorrow, Status = "Confirmed" });
        context.SaveChanges();

        var controller = CreateController(context);
        var result = controller.GetBookedSlots(1, DateTime.Today.AddDays(1).ToString("yyyy-MM-dd"));

        var okResult = Assert.IsType<OkObjectResult>(result);
        var slots = Assert.IsAssignableFrom<System.Collections.Generic.List<DateTime>>(okResult.Value);
        Assert.Single(slots);
    }

    [Fact]
    public void GetBookedSlots_InvalidDate_ReturnsBadRequest()
    {
        var context = GetInMemoryContext("Booked_InvalidDate");
        SeedDoctor(context);

        var controller = CreateController(context);
        var result = controller.GetBookedSlots(1, "not-a-date");

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public void CancelAppointment_OwnAppointment_ReturnsOk()
    {
        var context = GetInMemoryContext("Cancel_Own");
        context.Appointments.Add(new Appointment { AppointmentId = 1, UserId = 1, DoctorId = 1, AppointmentDate = DateTime.Now, Status = "Confirmed" });
        context.SaveChanges();

        var controller = CreateController(context);
        var result = controller.CancelAppointment(1);

        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal("Cancelled", context.Appointments.First().Status);
    }

    [Fact]
    public void CancelAppointment_OtherUserAppointment_ReturnsForbid()
    {
        var context = GetInMemoryContext("Cancel_Other");
        context.Appointments.Add(new Appointment { AppointmentId = 1, UserId = 99, DoctorId = 1, AppointmentDate = DateTime.Now, Status = "Confirmed" });
        context.SaveChanges();

        var controller = CreateController(context);
        var result = controller.CancelAppointment(1);

        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public void CancelAppointment_NotFound_ReturnsNotFound()
    {
        var context = GetInMemoryContext("Cancel_NotFound");
        var controller = CreateController(context);

        var result = controller.CancelAppointment(999);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public void DeleteAppointment_AsAdmin_ReturnsOk()
    {
        var context = GetInMemoryContext("Delete_Admin");
        context.Appointments.Add(new Appointment { AppointmentId = 1, UserId = 1, DoctorId = 1, AppointmentDate = DateTime.Now, Status = "Pending" });
        context.SaveChanges();

        var controller = CreateController(context, GetUserPrincipal(role: "Admin"));
        var result = controller.DeleteAppointment(1);

        Assert.IsType<OkObjectResult>(result);
        Assert.Empty(context.Appointments);
    }
}
