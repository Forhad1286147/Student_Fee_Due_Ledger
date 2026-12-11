using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Application.DTOs.Programs;
using StudentFeeLedger.Application.Interfaces.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("programs")]
public sealed class ProgramsController : ControllerBase
{
    private readonly IProgramService _programService;

    public ProgramsController(IProgramService programService)
    {
        _programService = programService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ProgramDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<ProgramDto>> Create([FromBody] CreateProgramRequest request, CancellationToken ct)
    {
        var created = await _programService.CreateAsync(request, ct);
        return Created($"/programs/{created.Id}", created);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ProgramDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProgramDto>>> GetAll(CancellationToken ct)
    {
        var programs = await _programService.GetAllAsync(ct);
        return Ok(programs);
    }
}
