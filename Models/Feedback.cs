using System.ComponentModel.DataAnnotations;
namespace CampusCare.Models;
public class Feedback
{
 public int Id { get; set; }
 public int ComplaintId { get; set; }
 public Complaint? Complaint { get; set; }
 public int SubmittedById { get; set; }
 public AppUser? SubmittedBy { get; set; }
 [Range(1,5)] public int Rating { get; set; }
 [MaxLength(500)] public string? Comment { get; set; }
 public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
