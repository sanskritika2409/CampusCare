using CampusCare.Data;
using CampusCare.DTOs;
using CampusCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusCare.Controllers;

// small read-only lists the UI needs for dropdowns
[ApiController]
[Route("api")]
[Authorize]
public class LookupController : ControllerBase
{
    private readonly AppDbContext _db;

    public LookupController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("categories")]
    public async Task<ActionResult<List<CategoryDto>>> Categories()
    {
        var rows = await _db.Categories.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new { c.Id, c.Name })
            .ToListAsync();
        return Ok(rows.Select(c => new CategoryDto(c.Id, c.Name)).ToList());
    }

    /// <summary>Staff list with how many open complaints each one is carrying (for the assign dropdown).</summary>
    [HttpGet("users/staff")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<StaffDto>>> Staff()
    {
        var rows = await _db.Users.AsNoTracking()
            .Where(u => u.Role == UserRole.Staff)
            .OrderBy(u => u.FullName)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.Email,
                Active = u.AssignedComplaints.Count(c =>
                    c.Status != ComplaintStatus.Resolved && c.Status != ComplaintStatus.Closed)
            })
            .ToListAsync();

        return Ok(rows.Select(r => new StaffDto(r.Id, r.FullName, r.Email, r.Active)).ToList());
    }
}
