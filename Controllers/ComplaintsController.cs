using CampusCare.DTOs;
using CampusCare.Helpers;
using CampusCare.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusCare.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ComplaintsController : ControllerBase
{
    private readonly IComplaintService _service;

    public ComplaintsController(IComplaintService service)
    {
        _service = service;
    }

    /// <summary>List complaints with search, filters and paging. You only get the ones your role is allowed to see.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<ComplaintListItem>>> GetAll([FromQuery] ComplaintQuery query)
    {
        return Ok(await _service.GetAllAsync(query, User.GetUserId(), User.GetRole()));
    }

    /// <summary>One complaint with its full status history.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ComplaintDetail>> GetById(int id)
    {
        return Ok(await _service.GetByIdAsync(id, User.GetUserId(), User.GetRole()));
    }

    /// <summary>Student raises a new complaint.</summary>
    [HttpPost]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<ComplaintDetail>> Create(ComplaintRequest request)
    {
        var created = await _service.CreateAsync(request, User.GetUserId());
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Student edits their own complaint (only while it is still Raised).</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<ComplaintDetail>> Update(int id, ComplaintRequest request)
    {
        return Ok(await _service.UpdateAsync(id, request, User.GetUserId()));
    }

    /// <summary>Admin assigns (or reassigns) a staff member.</summary>
    [HttpPut("{id:int}/assign")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ComplaintDetail>> Assign(int id, AssignRequest request)
    {
        return Ok(await _service.AssignAsync(id, request, User.GetUserId()));
    }

    /// <summary>
    /// Move to the next status. Allowed: Assigned to In Progress to Resolved to Closed.
    /// Skipping or going backwards returns 400.
    /// </summary>
    [HttpPut("{id:int}/status")]
    public async Task<ActionResult<ComplaintDetail>> ChangeStatus(int id, StatusChangeRequest request)
    {
        return Ok(await _service.ChangeStatusAsync(id, request, User.GetUserId(), User.GetRole()));
    }

    /// <summary>Upload a photo (JPG, PNG or WEBP, max 2 MB).</summary>
    [HttpPost("{id:int}/photo")]
    [Authorize(Roles = "Student")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<ActionResult<ComplaintDetail>> UploadPhoto(int id, [FromForm] IFormFile file)
    {
        return Ok(await _service.SavePhotoAsync(id, file, User.GetUserId()));
    }
}
