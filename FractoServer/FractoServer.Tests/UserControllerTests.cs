using FractoServer.Controllers;
using FractoServer.Data;
using FractoServer.DTOs;
using FractoServer.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;

namespace FractoServer.Tests;

public class UserControllerTests
{
    private AppDbContext GetInMemoryContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new AppDbContext(options);
    }

    private IConfiguration GetMockConfig()
    {
        var config = new Dictionary<string, string?>
        {
            { "Jwt:Key", "ThisIsAVeryLongSecretKeyForTestingPurposes12345" },
            { "Jwt:Issuer", "TestIssuer" },
            { "Jwt:Audience", "TestAudience" },
            { "Jwt:DurationInMinutes", "60" }
        };
        return new ConfigurationBuilder().AddInMemoryCollection(config).Build();
    }

    [Fact]
    public void Register_ValidUser_ReturnsOk()
    {
        var context = GetInMemoryContext("Register_Valid");
        var controller = new UserController(context, GetMockConfig());

        var result = controller.Register(new RegisterDto { Username = "testuser", Password = "pass123" });

        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(200, okResult.StatusCode);
        Assert.Single(context.Users);
    }

    [Fact]
    public void Register_DuplicateUsername_ReturnsConflict()
    {
        var context = GetInMemoryContext("Register_Duplicate");
        context.Users.Add(new User { Username = "existing", Password = "pass", Role = "User" });
        context.SaveChanges();

        var controller = new UserController(context, GetMockConfig());
        var result = controller.Register(new RegisterDto { Username = "existing", Password = "pass123" });

        Assert.IsType<ConflictObjectResult>(result);
    }

    [Fact]
    public void Register_EmptyUsername_ReturnsBadRequest()
    {
        var context = GetInMemoryContext("Register_Empty");
        var controller = new UserController(context, GetMockConfig());

        var result = controller.Register(new RegisterDto { Username = "", Password = "pass123" });

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public void Register_ShortPassword_ReturnsBadRequest()
    {
        var context = GetInMemoryContext("Register_ShortPwd");
        var controller = new UserController(context, GetMockConfig());

        var result = controller.Register(new RegisterDto { Username = "testuser", Password = "ab" });

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public void Login_ValidCredentials_ReturnsOkWithToken()
    {
        var context = GetInMemoryContext("Login_Valid");
        context.Users.Add(new User { Username = "loginuser", Password = "pass123", Role = "User" });
        context.SaveChanges();

        var controller = new UserController(context, GetMockConfig());
        var result = controller.Login(new LoginDto { Username = "loginuser", Password = "pass123" });

        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }

    [Fact]
    public void Login_InvalidCredentials_ReturnsUnauthorized()
    {
        var context = GetInMemoryContext("Login_Invalid");
        context.Users.Add(new User { Username = "loginuser", Password = "pass123", Role = "User" });
        context.SaveChanges();

        var controller = new UserController(context, GetMockConfig());
        var result = controller.Login(new LoginDto { Username = "loginuser", Password = "wrongpass" });

        Assert.IsType<UnauthorizedObjectResult>(result);
    }

    [Fact]
    public void Login_EmptyFields_ReturnsBadRequest()
    {
        var context = GetInMemoryContext("Login_Empty");
        var controller = new UserController(context, GetMockConfig());

        var result = controller.Login(new LoginDto { Username = "", Password = "" });

        Assert.IsType<BadRequestObjectResult>(result);
    }
}
