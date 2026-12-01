using System.ComponentModel.DataAnnotations;
using CampusCare.Models;

namespace CampusCare.DTOs;

// used for both create and update
public class ComplaintRequest
{
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(120, MinimumLength = 5, ErrorMessage = "Title must be 5 to 120 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(1000, MinimumLength = 10, ErrorMessage = "Description must be 10 to 1000 characters.")]
    public string Description { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Pick a category.")]
    public int CategoryId { get; set; }

    [EnumDataType(typeof(Priority), ErrorMessage = "Priority must be Low, Medium, High or Urgent.")]
    public Priority Priority { get; set; } = Priority.Medium;

    [StringLength(100, ErrorMessage = "Location can be at most 100 characters.")]
    public string? Location { get; set; }
}

public class AssignRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Pick a staff member.")]
    public int StaffId { get; set; }

    [StringLength(300)]
    public string? Remarks { get; set; }
}

public class StatusChangeRequest
{
    [EnumDataType(typeof(ComplaintStatus), ErrorMessage = "Unknown status.")]
    public ComplaintStatus NewStatus { get; set; }

    [StringLength(300, ErrorMessage = "Remarks can be at most 300 characters.")]
    public string? Remarks { get; set; }
}

public class ComplaintQuery
{
    public string? Search { get; set; }
    public ComplaintStatus? Status { get; set; }
    public Priority? Priority { get; set; }
    public int? CategoryId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public record ComplaintListItem(
    int Id,
    string Title,
    string Category,
    string Priority,
    string Status,
    string CreatedBy,
    string? AssignedTo,
    DateTime CreatedAt,
    bool HasPhoto);

public record HistoryDto(
    string? FromStatus,
    string ToStatus,
    string ChangedBy,
    DateTime ChangedAt,
    string? Remarks);

public record ComplaintDetail(
    int Id,
    string Title,
    string Description,
    int CategoryId,
    string Category,
    string Priority,
    string Status,
    string? Location,
    string? PhotoUrl,
    int CreatedById,
    string CreatedBy,
    int? AssignedToId,
    string? AssignedTo,
    DateTime CreatedAt,
    DateTime? AssignedAt,
    DateTime? ResolvedAt,
    DateTime? ClosedAt,
    double? ResolutionHours,
    List<HistoryDto> History);

public record PagedResult<T>(List<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}
