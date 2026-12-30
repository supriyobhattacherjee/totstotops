namespace TotsToTops.WebApi.Controllers;

using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using TotsToTops.Application.Abstractions;
using TotsToTops.Application.Dtos;
using TotsToTops.Application.Services;

[ApiController]
[Route("api/student")]
[Produces("application/json")]
public sealed class StudentController : ControllerBase
{
    private readonly IStudentLearningService _service;
    private readonly IValidator<SubmitStudentAttemptRequest> _attemptValidator;
    private readonly ITokenService _tokenService;

    public StudentController(
        IStudentLearningService service,
        IValidator<SubmitStudentAttemptRequest> attemptValidator,
        ITokenService tokenService)
    {
        _service = service;
        _attemptValidator = attemptValidator;
        _tokenService = tokenService;
    }

    [HttpGet("catalog")]
    [ProducesResponseType(typeof(IReadOnlyList<StudentCatalogItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentCatalogItemDto>>> GetCatalog(
        [FromQuery] Guid? boardId,
        [FromQuery] Guid? classLevelId,
        [FromQuery] Guid? subjectId,
        [FromQuery] Guid? studentId,
        CancellationToken ct) =>
        Ok(await _service.GetCatalogAsync(boardId, classLevelId, subjectId, ResolveStudentId(studentId), ct));

    [HttpGet("sets/{id:guid}/survey")]
    [ProducesResponseType(typeof(StudentSurveyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudentSurveyDto>> GetSurvey(
        Guid id,
        [FromQuery] Guid? studentId,
        CancellationToken ct) =>
        Ok(await _service.GetSurveyAsync(id, ResolveStudentId(studentId), ct));

    [HttpPost("attempts")]
    [ProducesResponseType(typeof(AttemptResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AttemptResultDto>> SubmitAttempt(
        SubmitStudentAttemptRequest request,
        CancellationToken ct)
    {
        var validation = await _attemptValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            var errors = validation.Errors
                .GroupBy(x => x.PropertyName)
                .ToDictionary(x => x.Key, x => x.Select(error => error.ErrorMessage).Distinct().ToArray());
            return BadRequest(new ValidationProblemDetails(errors) { Status = StatusCodes.Status400BadRequest });
        }

        return Ok(await _service.SubmitAttemptAsync(request, ct));
    }

    [HttpGet("attempts/{attemptId:guid}")]
    [ProducesResponseType(typeof(AttemptResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AttemptResultDto>> GetAttempt(Guid attemptId, CancellationToken ct) =>
        Ok(await _service.GetAttemptAsync(attemptId, ct));

    [HttpGet("{studentId:guid}/attempts")]
    [ProducesResponseType(typeof(IReadOnlyList<StudentAttemptSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentAttemptSummaryDto>>> GetStudentAttempts(Guid studentId, CancellationToken ct) =>
        Ok(await _service.GetStudentAttemptsAsync(studentId, ct));

    [HttpPost("attempts/{attemptId:guid}/attachments")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(12_000_000)]
    [ProducesResponseType(typeof(AttemptAttachmentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AttemptAttachmentDto>> UploadAttachment(
        Guid attemptId,
        IFormFile file,
        [FromForm] Guid? questionId,
        CancellationToken ct)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["file"] = ["Please select a non-empty file to upload."]
            }) { Status = StatusCodes.Status400BadRequest });
        }

        await using var stream = file.OpenReadStream();
        var uploaded = await _service.UploadAttachmentAsync(
            attemptId,
            questionId,
            stream,
            file.FileName,
            file.ContentType,
            ct);

        return CreatedAtAction(nameof(GetAttachments), new { attemptId }, uploaded);
    }

    [HttpGet("attempts/{attemptId:guid}/attachments")]
    [ProducesResponseType(typeof(IReadOnlyList<AttemptAttachmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<AttemptAttachmentDto>>> GetAttachments(Guid attemptId, CancellationToken ct) =>
        Ok(await _service.GetAttachmentsAsync(attemptId, ct));

    [HttpGet("attempts/{attemptId:guid}/attachments/{attachmentId:guid}/download")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadAttachment(Guid attemptId, Guid attachmentId, CancellationToken ct)
    {
        var (stream, contentType, fileName) = await _service.DownloadAttachmentAsync(attemptId, attachmentId, ct);
        return File(stream, contentType, fileName);
    }

    [HttpDelete("attempts/{attemptId:guid}/attachments/{attachmentId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAttachment(Guid attemptId, Guid attachmentId, CancellationToken ct)
    {
        await _service.DeleteAttachmentAsync(attemptId, attachmentId, ct);
        return NoContent();
    }

    private Guid? ResolveStudentId(Guid? fallbackStudentId)
    {
        var authHeader = Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(authHeader) &&
            authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            var token = authHeader["Bearer ".Length..].Trim();
            var claims = _tokenService.ValidateStudentToken(token);
            if (claims is not null)
                return claims.StudentId;
        }
        return fallbackStudentId;
    }
}
