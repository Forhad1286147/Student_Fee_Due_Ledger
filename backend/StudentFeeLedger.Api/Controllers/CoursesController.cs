using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Application.DTOs.Programs;
using StudentFeeLedger.Application.Interfaces.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("courses")]
public sealed class CoursesController : ControllerBase
{
    private readonly IProgramService _programService;

    public CoursesController(IProgramService programService)
    {
        _programService = programService;
    }

    [HttpPatch("{courseId:guid}")]
    [ProducesResponseType(typeof(CourseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CourseDto>> UpdateFee(
        Guid courseId,
        [FromBody] UpdateCourseFeeRequest request,
        CancellationToken ct)
    {
        var updated = await _programService.UpdateCourseFeeAsync(courseId, request, ct);
        return Ok(updated);
    }
}
