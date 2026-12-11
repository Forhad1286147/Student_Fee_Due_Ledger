using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Application.DTOs.Payments;
using StudentFeeLedger.Application.DTOs.Students;
using StudentFeeLedger.Application.Interfaces.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("students")]
public sealed class StudentsController : ControllerBase
{
    private readonly IStudentService _studentService;
    private readonly IPaymentService _paymentService;

    public StudentsController(IStudentService studentService, IPaymentService paymentService)
    {
        _studentService = studentService;
        _paymentService = paymentService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(StudentLedgerDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentLedgerDto>> Enroll([FromBody] EnrollStudentRequest request, CancellationToken ct)
    {
        var created = await _studentService.EnrollAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { studentId = created.Id }, created);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<StudentSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentSummaryDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] Guid? branchId,
        CancellationToken ct)
    {
        var students = await _studentService.GetAllAsync(search, branchId, ct);
        return Ok(students);
    }

    [HttpGet("{studentId:guid}")]
    [ProducesResponseType(typeof(StudentLedgerDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentLedgerDto>> GetById(Guid studentId, CancellationToken ct)
    {
        var ledger = await _studentService.GetByIdAsync(studentId, ct);
        return Ok(ledger);
    }

    [HttpPost("{studentId:guid}/payments")]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<PaymentDto>> TakePayment(
        Guid studentId,
        [FromBody] TakePaymentRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
    {
        var payment = await _paymentService.TakePaymentAsync(studentId, request, idempotencyKey, ct);
        return Created($"/payments/{payment.Id}", payment);
    }
}
