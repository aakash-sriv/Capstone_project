using FractoServer.Controllers;
using FractoServer.Data;
using FractoServer.DTOs;
using FractoServer.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FractoServer.Tests;

public class DoctorControllerTests
{
    private AppDbContext GetInMemoryContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new AppDbContext(options);
    }

    private void SeedDoctors(AppDbContext context)
    {
        var spec = new Specialization { SpecializationId = 1, SpecializationName = "Cardiology" };
        context.Specializations.Add(spec);
        context.Doctors.AddRange(
            new Doctor { DoctorId = 1, Name = "Dr. A", City = "Mumbai", Rating = 4.5, SpecializationId = 1, Specialization = spec },
            new Doctor { DoctorId = 2, Name = "Dr. B", City = "Delhi", Rating = 3.8, SpecializationId = 1, Specialization = spec }
        );
        context.SaveChanges();
    }

    [Fact]
    public void GetAllDoctors_ReturnsList()
    {
        var context = GetInMemoryContext("GetAll_Doctors");
        SeedDoctors(context);

        var controller = new DoctorController(context);
        var result = controller.GetAllDoctors();

        var okResult = Assert.IsType<OkObjectResult>(result);
        var doctors = Assert.IsAssignableFrom<System.Collections.IEnumerable>(okResult.Value);
        Assert.Equal(2, doctors.Cast<object>().Count());
    }

    [Fact]
    public void GetDoctorById_ExistingId_ReturnsDoctor()
    {
        var context = GetInMemoryContext("GetById_Exists");
        SeedDoctors(context);

        var controller = new DoctorController(context);
        var result = controller.GetDoctorById(1);

        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }

    [Fact]
    public void GetDoctorById_NonExistingId_ReturnsNotFound()
    {
        var context = GetInMemoryContext("GetById_NotExists");
        SeedDoctors(context);

        var controller = new DoctorController(context);
        var result = controller.GetDoctorById(999);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public void SearchDoctors_ByCityFilter_ReturnsFiltered()
    {
        var context = GetInMemoryContext("Search_ByCity");
        SeedDoctors(context);

        var controller = new DoctorController(context);
        var result = controller.SearchDoctors("Mumbai", null, null);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var doctors = Assert.IsAssignableFrom<System.Collections.IEnumerable>(okResult.Value);
        Assert.Single(doctors.Cast<object>());
    }

    [Fact]
    public void SearchDoctors_ByMinRating_ReturnsFiltered()
    {
        var context = GetInMemoryContext("Search_ByRating");
        SeedDoctors(context);

        var controller = new DoctorController(context);
        var result = controller.SearchDoctors(null, null, 4.0);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var doctors = Assert.IsAssignableFrom<System.Collections.IEnumerable>(okResult.Value);
        Assert.Single(doctors.Cast<object>()); // Only Dr. A has 4.5
    }

    [Fact]
    public void AddDoctor_EmptyName_ReturnsBadRequest()
    {
        var context = GetInMemoryContext("Add_EmptyName");
        var controller = new DoctorController(context);

        var result = controller.AddDoctor(new DoctorDto { Name = "", City = "Mumbai", Rating = 4.0, Specialization = "Cardiology" });

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public void AddDoctor_EmptySpecialization_ReturnsBadRequest()
    {
        var context = GetInMemoryContext("Add_EmptySpec");
        var controller = new DoctorController(context);

        var result = controller.AddDoctor(new DoctorDto { Name = "Dr. New", City = "Mumbai", Rating = 4.0, Specialization = "" });

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public void AddDoctor_InvalidSpecialization_ReturnsBadRequest()
    {
        var context = GetInMemoryContext("Add_InvalidSpec");
        var controller = new DoctorController(context);

        var result = controller.AddDoctor(new DoctorDto { Name = "Dr. New", City = "Mumbai", Rating = 4.0, Specialization = "Magic" });

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public void AddDoctor_Valid_ReturnsOkAndSaves()
    {
        var context = GetInMemoryContext("Add_Valid");
        var spec = new Specialization { SpecializationId = 1, SpecializationName = "Neurology" };
        context.Specializations.Add(spec);
        context.SaveChanges();

        var controller = new DoctorController(context);

        var result = controller.AddDoctor(new DoctorDto { Name = "Dr. New", City = "Mumbai", Rating = 4.0, Specialization = "Neurology" });

        var okResult = Assert.IsType<OkObjectResult>(result);
        var doctor = context.Doctors.First();
        Assert.Equal(1, doctor.SpecializationId);
    }

    [Fact]
    public void DeleteDoctor_ExistingId_ReturnsOkAndRemoves()
    {
        var context = GetInMemoryContext("Delete_Exists");
        SeedDoctors(context);

        var controller = new DoctorController(context);
        var result = controller.DeleteDoctor(1);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var doctor = context.Doctors.Find(1);
        Assert.Null(doctor); // Should be gone
    }

    [Fact]
    public void DeleteDoctor_NonExistingId_ReturnsNotFound()
    {
        var context = GetInMemoryContext("Delete_NotExists");
        SeedDoctors(context);

        var controller = new DoctorController(context);
        var result = controller.DeleteDoctor(999);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public void UpdateDoctor_ValidData_ReturnsOkAndUpdatesDoctor()
    {
        var context = GetInMemoryContext("Update_Valid");
        SeedDoctors(context);

        var controller = new DoctorController(context);
        var dto = new DoctorDto
        {
            Name = "Dr. Updated",
            City = "New City",
            Rating = 4.9,
            Specialization = "Cardiology",
            ImageUrl = "http://example.com/updated.jpg"
        };

        var result = controller.UpdateDoctor(1, dto);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var doctor = context.Doctors.Find(1);
        Assert.NotNull(doctor);
        Assert.Equal("Dr. Updated", doctor.Name);
        Assert.Equal("New City", doctor.City);
        Assert.Equal(4.9, doctor.Rating);
        Assert.Equal(1, doctor.SpecializationId); // Cardiology ID
        Assert.Equal("http://example.com/updated.jpg", doctor.ImageUrl);
    }
}
