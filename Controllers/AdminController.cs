using CampusCare.Data; using CampusCare.Models; using CampusCare.Helpers; using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Mvc; using Microsoft.EntityFrameworkCore;
namespace CampusCare.Controllers;
[ApiController, Route("api/admin"), Authorize(Roles="Admin")]
public class AdminController(AppDbContext db) : ControllerBase
{
 [HttpGet("pending-staff")] public async Task<IActionResult> PendingStaff()=>Ok(await db.Users.AsNoTracking().Where(u=>u.Role==UserRole.Staff&&!u.IsApproved).OrderBy(u=>u.CreatedAt).Select(u=>new {u.Id,u.FullName,u.Email,u.Department,u.Designation,u.EmployeeId,u.CreatedAt}).ToListAsync());
 [HttpPut("staff/{id:int}/approve")] public async Task<IActionResult> ApproveStaff(int id){var u=await db.Users.FirstOrDefaultAsync(x=>x.Id==id&&x.Role==UserRole.Staff);if(u==null)throw new AppException(404,"Staff account not found.");u.IsApproved=true;await db.SaveChangesAsync();return Ok(new{message="Staff account approved."});}
 [HttpPut("staff/{id:int}/reject")] public async Task<IActionResult> RejectStaff(int id){var u=await db.Users.FirstOrDefaultAsync(x=>x.Id==id&&x.Role==UserRole.Staff&&!x.IsApproved);if(u==null)throw new AppException(404,"Pending staff account not found.");db.Users.Remove(u);await db.SaveChangesAsync();return Ok(new{message="Pending registration rejected and removed."});}
}
