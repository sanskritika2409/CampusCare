using System.ComponentModel.DataAnnotations;
namespace CampusCare.Models;
public class AppUser
{
 public int Id { get; set; }
 [Required, MaxLength(100)] public string FullName { get; set; } = string.Empty;
 [Required, MaxLength(150)] public string Email { get; set; } = string.Empty;
 [Required, MaxLength(200)] public string PasswordHash { get; set; } = string.Empty;
 public UserRole Role { get; set; }
 [MaxLength(50)] public string? RoomNumber { get; set; }
 [MaxLength(100)] public string? Department { get; set; }
 [MaxLength(100)] public string? Designation { get; set; }
 [MaxLength(50)] public string? EmployeeId { get; set; }
 public bool IsApproved { get; set; } = true;
 public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
 public ICollection<Complaint> AssignedComplaints { get; set; } = new List<Complaint>();
}
