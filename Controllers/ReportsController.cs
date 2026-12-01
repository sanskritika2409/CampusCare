using CampusCare.DTOs;
using CampusCare.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using CampusCare.Data;
using CampusCare.Models;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace CampusCare.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reports;
    private readonly AppDbContext _db;

    public ReportsController(IReportService reports, AppDbContext db)
    {
        _reports = reports; _db = db;
    }

    /// <summary>Totals, status/category/priority breakdown, average resolution time, staff workload and 14-day trend.</summary>
    [HttpGet("summary")]
    public async Task<ActionResult<ReportSummary>> Summary()
    {
        return Ok(await _reports.GetSummaryAsync());
    }

    [HttpGet("export.csv")]
    public async Task<IActionResult> ExportCsv()
    {
        var rows = await _db.Complaints.AsNoTracking().Include(c=>c.Category).Include(c=>c.CreatedBy).Include(c=>c.AssignedTo).OrderByDescending(c=>c.CreatedAt).ToListAsync();
        var sb = new StringBuilder("Id,Title,Category,Priority,Status,CreatedBy,AssignedTo,Location,CreatedAt,ResolvedAt,ClosedAt\n");
        foreach(var c in rows) sb.AppendLine(string.Join(",", new[]{c.Id.ToString(),Csv(c.Title),Csv(c.Category?.Name),Csv(c.Priority.ToString()),Csv(c.Status.ToString()),Csv(c.CreatedBy?.FullName),Csv(c.AssignedTo?.FullName),Csv(c.Location),Csv(c.CreatedAt.ToString("o")),Csv(c.ResolvedAt?.ToString("o")),Csv(c.ClosedAt?.ToString("o"))}));
        return File(Encoding.UTF8.GetBytes(sb.ToString()),"text/csv","CampusCare-complaints.csv");
    }
    [HttpGet("sla-overdue")]
    public async Task<IActionResult> SlaOverdue()
    {
        var now=DateTime.UtcNow;
        var rows=await _db.Complaints.AsNoTracking().Include(c=>c.Category).Include(c=>c.AssignedTo).Where(c=>c.Status!=ComplaintStatus.Resolved&&c.Status!=ComplaintStatus.Closed).ToListAsync();
        var overdue=rows.Where(c=>now-c.CreatedAt>TimeSpan.FromHours(c.Priority switch {Priority.Low=>72,Priority.Medium=>48,Priority.High=>24,Priority.Urgent=>4,_=>48})).Select(c=>new {c.Id,c.Title,Category=c.Category!.Name,Priority=c.Priority.ToString(),Status=c.Status.ToString(),AssignedStaff=c.AssignedTo?.FullName,DeadlineHours=c.Priority switch {Priority.Low=>72,Priority.Medium=>48,Priority.High=>24,Priority.Urgent=>4,_=>48},HoursOpen=Math.Round((now-c.CreatedAt).TotalHours,1)}).ToList();
        return Ok(overdue);
    }
    private static string Csv(string? s)=>"\""+(s??"").Replace("\"","\"\"")+"\"";
}
