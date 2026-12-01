using System.ComponentModel.DataAnnotations;

namespace CampusCare.DTOs;

public class RegisterRequest
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be 2 to 100 characters.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).{6,50}$",
        ErrorMessage = "Password must be 6 to 50 characters with at least one letter and one number.")]
    public string Password { get; set; } = string.Empty;

    [StringLength(50)]
    public string? RoomNumber { get; set; }
}

public class LoginRequest
{
    [Required(ErrorMessage = "Email is required.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    public string Password { get; set; } = string.Empty;
}

public record UserDto(int Id, string FullName, string Email, string Role);

public record AuthResponse(string Token, DateTime ExpiresAt, UserDto User);

public record StaffDto(int Id, string FullName, string Email, int ActiveComplaints);

public class StaffRegisterRequest
{
 [Required, StringLength(100, MinimumLength=2)] public string FullName {get;set;} = string.Empty;
 [Required, EmailAddress, StringLength(150)] public string Email {get;set;} = string.Empty;
 [Required, RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).{6,50}$", ErrorMessage="Password must be 6-50 characters with a letter and number.")] public string Password {get;set;} = string.Empty;
 [Required, StringLength(100)] public string Department {get;set;} = string.Empty;
 [Required, StringLength(100)] public string Designation {get;set;} = string.Empty;
 [StringLength(50)] public string? EmployeeId {get;set;}
}
