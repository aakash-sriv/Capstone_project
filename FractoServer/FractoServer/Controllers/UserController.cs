using Microsoft.AspNetCore.Mvc;
using FractoServer.Data;
using FractoServer.Models;
using FractoServer.DTOs;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;

namespace FractoServer.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;

        public UserController(AppDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpPost("register")]
        public IActionResult Register(RegisterDto dto)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Password))
                    return BadRequest(new { message = "Username and password are required." });

                if (dto.Username.Length < 3)
                    return BadRequest(new { message = "Username must be at least 3 characters." });

                if (dto.Password.Length < 4)
                    return BadRequest(new { message = "Password must be at least 4 characters." });

                // Check for duplicate username
                bool exists = _context.Users.Any(u => u.Username == dto.Username);
                if (exists)
                    return Conflict(new { message = "Username already taken. Please choose a different one." });

                var user = new User
                {
                    Username = dto.Username,
                    Password = dto.Password,
                    Role = "User"
                };

                _context.Users.Add(user);
                _context.SaveChanges();

                return Ok(new { message = "User registered successfully" });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Register error: {ex.Message}");
                return StatusCode(500, new { message = "Registration failed. Please try again." });
            }
        }

        [HttpPost("login")]
        public IActionResult Login(LoginDto dto)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Password))
                    return BadRequest(new { message = "Username and password are required." });

                var user = _context.Users
                    .FirstOrDefault(u => u.Username == dto.Username && u.Password == dto.Password);

                if (user == null)
                {
                    return Unauthorized(new { message = "Invalid username or password." });
                }

                var claims = new[]
                {
                    new Claim(ClaimTypes.Name, user.Username),
                    new Claim(ClaimTypes.Role, user.Role),
                    new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString())
                };

                var key = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!)
                );

                var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

                var token = new JwtSecurityToken(
                    issuer: _configuration["Jwt:Issuer"],
                    audience: _configuration["Jwt:Audience"],
                    claims: claims,
                    expires: DateTime.Now.AddMinutes(
                        Convert.ToDouble(_configuration["Jwt:DurationInMinutes"])
                    ),
                    signingCredentials: creds
                );

                var jwtToken = new JwtSecurityTokenHandler().WriteToken(token);

                return Ok(new
                {
                    token = jwtToken,
                    userId = user.UserId,
                    role = user.Role
                });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Login error: {ex.Message}");
                return StatusCode(500, new { message = "Login failed. Please try again." });
            }
        }

        [Authorize]
        [HttpGet("profile")]
        public IActionResult GetProfile()
        {
            try
            {
                var username = User.Identity?.Name;
                if (string.IsNullOrEmpty(username))
                    return Unauthorized(new { message = "Invalid session." });

                var user = _context.Users.FirstOrDefault(u => u.Username == username);

                if (user == null)
                    return NotFound(new { message = "User not found." });

                return Ok(new
                {
                    user.UserId,
                    user.Username,
                    user.Role
                });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"GetProfile error: {ex.Message}");
                return StatusCode(500, new { message = "Failed to load profile." });
            }
        }
    }
}