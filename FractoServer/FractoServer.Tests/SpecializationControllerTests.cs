using FractoServer.Controllers;
using FractoServer.Data;
using FractoServer.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FractoServer.Tests;

public class SpecializationControllerTests
{
    private AppDbContext GetInMemoryContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public void GetAll_ReturnsAllSpecializations()
    {
        var context = GetInMemoryContext("GetAll_Specs");
        context.Specializations.AddRange(
            new Specialization { SpecializationName = "Cardiology" },
            new Specialization { SpecializationName = "Neurology" }
        );
        context.SaveChanges();

        var controller = new SpecializationController(context);
        var result = controller.GetAll();

        var okResult = Assert.IsType<OkObjectResult>(result);
        var specs = Assert.IsAssignableFrom<System.Collections.Generic.List<Specialization>>(okResult.Value);
        Assert.Equal(2, specs.Count);
    }

    [Fact]
    public void GetAll_EmptyDatabase_ReturnsEmptyList()
    {
        var context = GetInMemoryContext("GetAll_Empty");
        var controller = new SpecializationController(context);

        var result = controller.GetAll();

        var okResult = Assert.IsType<OkObjectResult>(result);
        var specs = Assert.IsAssignableFrom<System.Collections.Generic.List<Specialization>>(okResult.Value);
        Assert.Empty(specs);
    }

    [Fact]
    public void AddSpecialization_ValidName_ReturnsOk()
    {
        var context = GetInMemoryContext("Add_Valid_Spec");
        var controller = new SpecializationController(context);

        var result = controller.AddSpecialization(new Specialization { SpecializationName = "Orthopedics" });

        Assert.IsType<OkObjectResult>(result);
        Assert.Single(context.Specializations);
    }

    [Fact]
    public void AddSpecialization_EmptyName_ReturnsBadRequest()
    {
        var context = GetInMemoryContext("Add_Empty_Spec");
        var controller = new SpecializationController(context);

        var result = controller.AddSpecialization(new Specialization { SpecializationName = "" });

        Assert.IsType<BadRequestObjectResult>(result);
    }
}
