using System.ComponentModel.DataAnnotations;

namespace CampusCare.Models;

public class Complaint
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public Priority Priority { get; set; } = Priority.Medium;
    public ComplaintStatus Status { get; set; } = ComplaintStatus.Raised;

    [MaxLength(100)]
    public string? Location { get; set; }

    // only the stored file name, the folder is added when we build the URL
    [MaxLength(100)]
    public string? PhotoPath { get; set; }

    public int CreatedById { get; set; }
    public AppUser? CreatedBy { get; set; }

    public int? AssignedToId { get; set; }
    public AppUser? AssignedTo { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? AssignedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime? ClosedAt { get; set; }

    public List<StatusHistory> History { get; set; } = new();
}
