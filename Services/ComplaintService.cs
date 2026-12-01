using CampusCare.Data;
using CampusCare.DTOs;
using CampusCare.Helpers;
using CampusCare.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusCare.Services;

public interface IComplaintService
{
    Task<PagedResult<ComplaintListItem>> GetAllAsync(ComplaintQuery query, int userId, UserRole role);
    Task<ComplaintDetail> GetByIdAsync(int id, int userId, UserRole role);
    Task<ComplaintDetail> CreateAsync(ComplaintRequest request, int userId);
    Task<ComplaintDetail> UpdateAsync(int id, ComplaintRequest request, int userId);
    Task<ComplaintDetail> AssignAsync(int id, AssignRequest request, int adminId);
    Task<ComplaintDetail> ChangeStatusAsync(int id, StatusChangeRequest request, int userId, UserRole role);
    Task<ComplaintDetail> SavePhotoAsync(int id, IFormFile file, int userId);
}

public class ComplaintService : IComplaintService
{
    // the whole workflow in one place: Raised -> Assigned -> In Progress -> Resolved -> Closed
    private static readonly Dictionary<ComplaintStatus, ComplaintStatus> NextStep = new()
    {
        [ComplaintStatus.Raised] = ComplaintStatus.Assigned,
        [ComplaintStatus.Assigned] = ComplaintStatus.InProgress,
        [ComplaintStatus.InProgress] = ComplaintStatus.Resolved,
        [ComplaintStatus.Resolved] = ComplaintStatus.Closed
    };

    private static readonly string[] AllowedPhotoTypes = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxPhotoBytes = 2 * 1024 * 1024;

    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<ComplaintService> _logger;

    public ComplaintService(AppDbContext db, IWebHostEnvironment env, ILogger<ComplaintService> logger)
    {
        _db = db;
        _env = env;
        _logger = logger;
    }

    // ---------- read ----------

    public async Task<PagedResult<ComplaintListItem>> GetAllAsync(ComplaintQuery query, int userId, UserRole role)
    {
        IQueryable<Complaint> q = _db.Complaints.AsNoTracking();

        // students see their own, staff see what is assigned to them, admin sees everything
        if (role == UserRole.Student)
            q = q.Where(c => c.CreatedById == userId);
        else if (role == UserRole.Staff)
            q = q.Where(c => c.AssignedToId == userId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = $"%{query.Search.Trim()}%";
            q = q.Where(c => EF.Functions.Like(c.Title, term) || EF.Functions.Like(c.Description, term));
        }
        if (query.Status.HasValue)
        {
            var status = query.Status.Value;
            q = q.Where(c => c.Status == status);
        }
        if (query.Priority.HasValue)
        {
            var priority = query.Priority.Value;
            q = q.Where(c => c.Priority == priority);
        }
        if (query.CategoryId.HasValue)
        {
            var categoryId = query.CategoryId.Value;
            q = q.Where(c => c.CategoryId == categoryId);
        }

        var page = Math.Max(query.Page, 1);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);
        var total = await q.CountAsync();

        var rows = await q
            .Include(c => c.Category)
            .Include(c => c.CreatedBy)
            .Include(c => c.AssignedTo)
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = rows.Select(c => new ComplaintListItem(
            c.Id,
            c.Title,
            c.Category?.Name ?? "",
            c.Priority.ToString(),
            c.Status.ToString(),
            c.CreatedBy?.FullName ?? "",
            c.AssignedTo?.FullName,
            c.CreatedAt,
            c.PhotoPath != null)).ToList();

        return new PagedResult<ComplaintListItem>(items, page, pageSize, total);
    }

    public async Task<ComplaintDetail> GetByIdAsync(int id, int userId, UserRole role)
    {
        var complaint = await LoadAsync(id);

        var allowed = role == UserRole.Admin
                      || (role == UserRole.Student && complaint.CreatedById == userId)
                      || (role == UserRole.Staff && complaint.AssignedToId == userId);
        if (!allowed)
            throw new AppException(403, "You don't have access to this complaint.");

        return ToDetail(complaint);
    }

    // ---------- write ----------

    public async Task<ComplaintDetail> CreateAsync(ComplaintRequest request, int userId)
    {
        await EnsureCategoryExists(request.CategoryId);

        var now = DateTime.UtcNow;
        var complaint = new Complaint
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            CategoryId = request.CategoryId,
            Priority = request.Priority,
            Location = request.Location?.Trim(),
            CreatedById = userId,
            CreatedAt = now,
            Status = ComplaintStatus.Raised
        };
        AddHistory(complaint, null, ComplaintStatus.Raised, userId, now, "Complaint raised");

        _db.Complaints.Add(complaint);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Complaint {ComplaintId} raised by user {UserId}", complaint.Id, userId);
        return ToDetail(await LoadAsync(complaint.Id));
    }

    public async Task<ComplaintDetail> UpdateAsync(int id, ComplaintRequest request, int userId)
    {
        var complaint = await _db.Complaints.FirstOrDefaultAsync(c => c.Id == id)
                        ?? throw new AppException(404, "Complaint not found.");

        if (complaint.CreatedById != userId)
            throw new AppException(403, "You can only edit your own complaints.");
        if (complaint.Status != ComplaintStatus.Raised)
            throw new AppException(400, "A complaint can only be edited while it is still Raised.");

        await EnsureCategoryExists(request.CategoryId);

        complaint.Title = request.Title.Trim();
        complaint.Description = request.Description.Trim();
        complaint.CategoryId = request.CategoryId;
        complaint.Priority = request.Priority;
        complaint.Location = request.Location?.Trim();
        await _db.SaveChangesAsync();

        return ToDetail(await LoadAsync(id));
    }

    public async Task<ComplaintDetail> AssignAsync(int id, AssignRequest request, int adminId)
    {
        var complaint = await _db.Complaints.Include(c => c.History).FirstOrDefaultAsync(c => c.Id == id)
                        ?? throw new AppException(404, "Complaint not found.");

        if (complaint.Status != ComplaintStatus.Raised && complaint.Status != ComplaintStatus.Assigned)
            throw new AppException(400, "Only Raised or Assigned complaints can be (re)assigned.");

        var staff = await _db.Users.FirstOrDefaultAsync(u => u.Id == request.StaffId && u.Role == UserRole.Staff)
                    ?? throw new AppException(400, "That staff member does not exist.");

        var now = DateTime.UtcNow;
        var remarks = $"Assigned to {staff.FullName}";
        if (!string.IsNullOrWhiteSpace(request.Remarks))
            remarks += $". {request.Remarks.Trim()}";

        AddHistory(complaint, complaint.Status, ComplaintStatus.Assigned, adminId, now, remarks);
        complaint.Status = ComplaintStatus.Assigned;
        complaint.AssignedToId = staff.Id;
        complaint.AssignedAt = now;
        await _db.SaveChangesAsync();

        _logger.LogInformation("Complaint {ComplaintId} assigned to staff {StaffId}", id, staff.Id);
        return ToDetail(await LoadAsync(id));
    }

    public async Task<ComplaintDetail> ChangeStatusAsync(int id, StatusChangeRequest request, int userId, UserRole role)
    {
        var complaint = await _db.Complaints.Include(c => c.History).FirstOrDefaultAsync(c => c.Id == id)
                        ?? throw new AppException(404, "Complaint not found.");

        if (!NextStep.TryGetValue(complaint.Status, out var next))
            throw new AppException(400, "This complaint is already closed.");

        if (request.NewStatus != next)
            throw new AppException(400, $"A complaint that is {complaint.Status} can only move to {next}.");

        if (next == ComplaintStatus.Assigned)
            throw new AppException(400, "Use the assign option to pick a staff member first.");

        var isAssignedStaff = role == UserRole.Staff && complaint.AssignedToId == userId;
        var isOwner = role == UserRole.Student && complaint.CreatedById == userId;

        if ((next == ComplaintStatus.InProgress || next == ComplaintStatus.Resolved)
            && !isAssignedStaff && role != UserRole.Admin)
            throw new AppException(403, "Only the assigned staff member or an admin can do this.");

        if (next == ComplaintStatus.Closed && !isOwner && role != UserRole.Admin)
            throw new AppException(403, "Only the student who raised it (or an admin) can close this complaint.");

        if (next == ComplaintStatus.Resolved && string.IsNullOrWhiteSpace(request.Remarks))
            throw new AppException(400, "Please add a short note about how it was resolved.");

        var now = DateTime.UtcNow;
        AddHistory(complaint, complaint.Status, next, userId, now, request.Remarks);
        complaint.Status = next;
        if (next == ComplaintStatus.Resolved) complaint.ResolvedAt = now;
        if (next == ComplaintStatus.Closed) complaint.ClosedAt = now;
        await _db.SaveChangesAsync();

        _logger.LogInformation("Complaint {ComplaintId} moved to {Status} by user {UserId}", id, next, userId);
        return ToDetail(await LoadAsync(id));
    }

    public async Task<ComplaintDetail> SavePhotoAsync(int id, IFormFile file, int userId)
    {
        var complaint = await _db.Complaints.FirstOrDefaultAsync(c => c.Id == id)
                        ?? throw new AppException(404, "Complaint not found.");

        if (complaint.CreatedById != userId)
            throw new AppException(403, "You can only add photos to your own complaints.");
        if (file == null || file.Length == 0)
            throw new AppException(400, "Please choose a photo.");
        if (file.Length > MaxPhotoBytes)
            throw new AppException(400, "Photo must be 2 MB or smaller.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedPhotoTypes.Contains(extension))
            throw new AppException(400, "Only JPG, PNG or WEBP photos are allowed.");

        var folder = Path.Combine(_env.ContentRootPath, "uploads");
        Directory.CreateDirectory(folder);

        // random name so nobody can guess or overwrite another file
        var storedName = $"{Guid.NewGuid():N}{extension}";
        await using (var stream = System.IO.File.Create(Path.Combine(folder, storedName)))
        {
            await file.CopyToAsync(stream);
        }

        // replace the old photo if there was one
        if (!string.IsNullOrEmpty(complaint.PhotoPath))
        {
            var oldFile = Path.Combine(folder, complaint.PhotoPath);
            if (System.IO.File.Exists(oldFile)) System.IO.File.Delete(oldFile);
        }

        complaint.PhotoPath = storedName;
        await _db.SaveChangesAsync();

        return ToDetail(await LoadAsync(id));
    }

    // ---------- helpers ----------

    private async Task EnsureCategoryExists(int categoryId)
    {
        if (!await _db.Categories.AnyAsync(c => c.Id == categoryId))
            throw new AppException(400, "The selected category does not exist.");
    }

    private static void AddHistory(Complaint complaint, ComplaintStatus? from, ComplaintStatus to,
                                   int changedById, DateTime at, string? remarks)
    {
        complaint.History.Add(new StatusHistory
        {
            FromStatus = from,
            ToStatus = to,
            ChangedById = changedById,
            ChangedAt = at,
            Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim()
        });
    }

    private async Task<Complaint> LoadAsync(int id)
    {
        var complaint = await _db.Complaints
            .AsNoTracking()
            .Include(c => c.Category)
            .Include(c => c.CreatedBy)
            .Include(c => c.AssignedTo)
            .Include(c => c.History).ThenInclude(h => h.ChangedBy)
            .FirstOrDefaultAsync(c => c.Id == id);

        return complaint ?? throw new AppException(404, "Complaint not found.");
    }

    private static ComplaintDetail ToDetail(Complaint c)
    {
        var history = c.History
            .OrderBy(h => h.ChangedAt).ThenBy(h => h.Id)
            .Select(h => new HistoryDto(
                h.FromStatus?.ToString(),
                h.ToStatus.ToString(),
                h.ChangedBy?.FullName ?? "",
                h.ChangedAt,
                h.Remarks))
            .ToList();

        double? hours = c.ResolvedAt.HasValue
            ? Math.Round((c.ResolvedAt.Value - c.CreatedAt).TotalHours, 1)
            : null;

        return new ComplaintDetail(
            c.Id,
            c.Title,
            c.Description,
            c.CategoryId,
            c.Category?.Name ?? "",
            c.Priority.ToString(),
            c.Status.ToString(),
            c.Location,
            c.PhotoPath == null ? null : "/uploads/" + c.PhotoPath,
            c.CreatedById,
            c.CreatedBy?.FullName ?? "",
            c.AssignedToId,
            c.AssignedTo?.FullName,
            c.CreatedAt,
            c.AssignedAt,
            c.ResolvedAt,
            c.ClosedAt,
            hours,
            history);
    }
}
