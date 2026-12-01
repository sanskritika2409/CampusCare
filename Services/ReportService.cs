using CampusCare.Data;
using CampusCare.DTOs;
using CampusCare.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusCare.Services;

public interface IReportService
{
    Task<ReportSummary> GetSummaryAsync();
}

public class ReportService : IReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ReportSummary> GetSummaryAsync()
    {
        var complaints = _db.Complaints.AsNoTracking();

        var total = await complaints.CountAsync();
        var open = await complaints.CountAsync(c =>
            c.Status != ComplaintStatus.Resolved && c.Status != ComplaintStatus.Closed);

        // "overdue" = still open after 48 hours
        var cutoff = DateTime.UtcNow.AddHours(-48);
        var overdue = await complaints.CountAsync(c =>
            c.Status != ComplaintStatus.Resolved && c.Status != ComplaintStatus.Closed && c.CreatedAt < cutoff);

        // by status (keep zero counts so the chart always shows all 5 steps)
        var statusCounts = await complaints
            .GroupBy(c => c.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync();
        var byStatus = Enum.GetValues<ComplaintStatus>()
            .Select(s => new CountItem(s.ToString(), statusCounts.FirstOrDefault(x => x.Key == s)?.Count ?? 0))
            .ToList();

        // by priority
        var priorityCounts = await complaints
            .GroupBy(c => c.Priority)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync();
        var byPriority = Enum.GetValues<Priority>()
            .Select(p => new CountItem(p.ToString(), priorityCounts.FirstOrDefault(x => x.Key == p)?.Count ?? 0))
            .ToList();

        // by category
        var categoryRows = await _db.Categories.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new { c.Name, Count = c.Complaints.Count() })
            .ToListAsync();
        var byCategory = categoryRows.Select(x => new CountItem(x.Name, x.Count)).ToList();

        // resolution time: pull the resolved ones and do the maths in memory
        var resolved = await complaints
            .Where(c => c.ResolvedAt != null)
            .Select(c => new { Category = c.Category!.Name, c.CreatedAt, ResolvedAt = c.ResolvedAt!.Value })
            .ToListAsync();

        var avgHours = resolved.Count == 0
            ? 0
            : Math.Round(resolved.Average(r => (r.ResolvedAt - r.CreatedAt).TotalHours), 1);

        var resolutionByCategory = resolved
            .GroupBy(r => r.Category)
            .Select(g => new AvgItem(
                g.Key,
                Math.Round(g.Average(r => (r.ResolvedAt - r.CreatedAt).TotalHours), 1),
                g.Count()))
            .OrderBy(x => x.Label)
            .ToList();

        // staff workload
        var staffRows = await _db.Users.AsNoTracking()
            .Where(u => u.Role == UserRole.Staff)
            .OrderBy(u => u.FullName)
            .Select(u => new
            {
                u.FullName,
                Total = u.AssignedComplaints.Count(),
                Active = u.AssignedComplaints.Count(c =>
                    c.Status != ComplaintStatus.Resolved && c.Status != ComplaintStatus.Closed)
            })
            .ToListAsync();
        var staffWorkload = staffRows.Select(x => new StaffLoad(x.FullName, x.Total, x.Active)).ToList();

        // complaints raised per day for the last 14 days
        var since = DateTime.UtcNow.Date.AddDays(-13);
        var recent = await complaints
            .Where(c => c.CreatedAt >= since)
            .Select(c => c.CreatedAt)
            .ToListAsync();
        var trend = Enumerable.Range(0, 14)
            .Select(i => since.AddDays(i))
            .Select(day => new TrendPoint(day.ToString("dd MMM"), recent.Count(r => r.Date == day)))
            .ToList();

        return new ReportSummary(total, open, overdue, avgHours, byStatus, byCategory,
                                 byPriority, resolutionByCategory, staffWorkload, trend);
    }
}
