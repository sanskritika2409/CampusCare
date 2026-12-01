using CampusCare.Data;
using CampusCare.DTOs;
using CampusCare.Helpers;
using CampusCare.Models;
using CampusCare.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusCare.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITokenService _tokens;
    private readonly ILogger<AuthController> _logger;

    public AuthController(AppDbContext db, ITokenService tokens, ILogger<AuthController> logger)
    {
        _db = db;
        _tokens = tokens;
        _logger = logger;
    }

    /// <summary>Student self-registration. Staff and admin accounts are created by the college.</summary>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _db.Users.AnyAsync(u => u.Email == email))
            throw new AppException(409, "An account with this email already exists.");

        var user = new AppUser
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = UserRole.Student, IsApproved = true,
            RoomNumber = request.RoomNumber?.Trim()
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        _logger.LogInformation("New student registered with id {UserId}", user.Id);
        return Ok(BuildResponse(user));
    }

    [HttpPost("register-staff")]
    public async Task<IActionResult> RegisterStaff(StaffRegisterRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email)) throw new AppException(409, "An account with this email already exists.");
        var user = new AppUser { FullName=request.FullName.Trim(), Email=email, PasswordHash=BCrypt.Net.BCrypt.HashPassword(request.Password), Role=UserRole.Staff, IsApproved=false, Department=request.Department.Trim(), Designation=request.Designation.Trim(), EmployeeId=request.EmployeeId?.Trim() };
        _db.Users.Add(user); await _db.SaveChangesAsync();
        return Ok(new { message = "Registration submitted. Your account is pending Admin approval." });
    }

    /// <summary>Log in and get a JWT. Paste it into the Authorize button in Swagger.</summary>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

        // same message for "no such user" and "wrong password" so we don't leak which emails exist
        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            _logger.LogWarning("Failed login attempt");
            throw new AppException(401, "Invalid email or password.");
        }

        if (!user.IsApproved) throw new AppException(403, "Your account is awaiting Admin approval.");
        return Ok(BuildResponse(user));
    }

    private AuthResponse BuildResponse(AppUser user)
    {
        var (token, expires) = _tokens.Create(user);
        return new AuthResponse(token, expires, new UserDto(user.Id, user.FullName, user.Email, user.Role.ToString()));
    }
}
