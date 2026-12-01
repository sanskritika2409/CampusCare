using CampusCare.Data; using CampusCare.Models; using CampusCare.Helpers; using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Mvc; using Microsoft.EntityFrameworkCore; using System.Security.Claims;
namespace CampusCare.Controllers;
[ApiController,Route("api/feedback"),Authorize]
public class FeedbackController(AppDbContext db):ControllerBase
{
 [HttpPost("{complaintId:int}")] public async Task<IActionResult> Submit(int complaintId, FeedbackRequest request){var uid=int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);var c=await db.Complaints.FirstOrDefaultAsync(x=>x.Id==complaintId);if(c==null)throw new AppException(404,"Complaint not found.");if(c.CreatedById!=uid)throw new AppException(403,"Only the complaint owner can submit feedback.");if(c.Status!=ComplaintStatus.Resolved&&c.Status!=ComplaintStatus.Closed)throw new AppException(400,"Feedback is available after resolution.");if(await db.Feedback.AnyAsync(f=>f.ComplaintId==complaintId))throw new AppException(409,"Feedback has already been submitted.");db.Feedback.Add(new Feedback{ComplaintId=complaintId,SubmittedById=uid,Rating=request.Rating,Comment=request.Comment?.Trim()});await db.SaveChangesAsync();return Ok(new{message="Thank you for your feedback."});}
 [HttpGet("summary"),Authorize(Roles="Admin")] public async Task<IActionResult> Summary()=>Ok(new{averageRating=await db.Feedback.AverageAsync(f=>(double?)f.Rating)??0,total=await db.Feedback.CountAsync(),ratings=await db.Feedback.GroupBy(f=>f.Rating).Select(g=>new{rating=g.Key,count=g.Count()}).OrderBy(g=>g.rating).ToListAsync()});
}
public class FeedbackRequest{[System.ComponentModel.DataAnnotations.Range(1,5)]public int Rating{get;set;}[System.ComponentModel.DataAnnotations.StringLength(500)]public string? Comment{get;set;}}
