using System.ComponentModel.DataAnnotations;

namespace CampusCare.Models;

// one row for every status change, this is our audit trail
public class StatusHistory
{
    public int Id { get; set; }

    public int ComplaintId { get; set; }
    public Complaint? Complaint { get; set; }

    // null for the very first entry (when the complaint is raised)
    public ComplaintStatus? FromStatus { get; set; }
    public ComplaintStatus ToStatus { get; set; }

    public int ChangedById { get; set; }
    public AppUser? ChangedBy { get; set; }

    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

    [MaxLength(300)]
    public string? Remarks { get; set; }
}
