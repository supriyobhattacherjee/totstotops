namespace TotsToTops.WebApi.Controllers;

using System.Globalization;
using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualBasic.FileIO;
using TotsToTops.Application.Dtos;
using TotsToTops.Application.Services;
using TotsToTops.Domain.Enums;

[ApiController]
[Route("api")]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
public sealed class AdminCurriculumController : ControllerBase
{
    private readonly IAdminCurriculumService _service;

    public AdminCurriculumController(IAdminCurriculumService service) => _service = service;

    [HttpGet("boards")]
    [ProducesResponseType(typeof(IReadOnlyList<BoardDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BoardDto>>> GetBoards(CancellationToken ct) => Ok(await _service.GetBoardsAsync(ct));

    [HttpGet("boards/{id:guid}")]
    [ProducesResponseType(typeof(BoardDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<BoardDto>> GetBoard(Guid id, CancellationToken ct) => Ok(await _service.GetBoardAsync(id, ct));

    [HttpPost("boards")]
    [ProducesResponseType(typeof(BoardDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BoardDto>> CreateBoard(CreateBoardRequest request, CancellationToken ct)
    {
        var invalid = await ValidateAsync(request, ct);
        if (invalid is not null) return invalid;
        var created = await _service.CreateBoardAsync(request, ct);
        return CreatedAtAction(nameof(GetBoard), new { id = created.Id }, created);
    }

    [HttpPut("boards/{id:guid}")]
    [ProducesResponseType(typeof(BoardDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<BoardDto>> UpdateBoard(Guid id, UpdateBoardRequest request, CancellationToken ct)
    {
        var invalid = await ValidateAsync(request, ct);
        if (invalid is not null) return invalid;
        return Ok(await _service.UpdateBoardAsync(id, request, ct));
    }

    [HttpDelete("boards/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteBoard(Guid id, CancellationToken ct)
    {
        await _service.DeleteBoardAsync(id, ct);
        return NoContent();
    }

    [HttpGet("classes")]
    [ProducesResponseType(typeof(IReadOnlyList<ClassLevelDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ClassLevelDto>>> GetClasses(CancellationToken ct) => Ok(await _service.GetClassLevelsAsync(ct));

    [HttpGet("classes/{id:guid}")]
    [ProducesResponseType(typeof(ClassLevelDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ClassLevelDto>> GetClass(Guid id, CancellationToken ct) => Ok(await _service.GetClassLevelAsync(id, ct));

    [HttpPost("classes")]
    [ProducesResponseType(typeof(ClassLevelDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<ClassLevelDto>> CreateClass(CreateClassLevelRequest request, CancellationToken ct)
    {
        var invalid = await ValidateAsync(request, ct);
        if (invalid is not null) return invalid;
        var created = await _service.CreateClassLevelAsync(request, ct);
        return CreatedAtAction(nameof(GetClass), new { id = created.Id }, created);
    }

    [HttpPut("classes/{id:guid}")]
    [ProducesResponseType(typeof(ClassLevelDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ClassLevelDto>> UpdateClass(Guid id, UpdateClassLevelRequest request, CancellationToken ct)
    {
        var invalid = await ValidateAsync(request, ct);
        if (invalid is not null) return invalid;
        return Ok(await _service.UpdateClassLevelAsync(id, request, ct));
    }

    [HttpDelete("classes/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteClass(Guid id, CancellationToken ct)
    {
        await _service.DeleteClassLevelAsync(id, ct);
        return NoContent();
    }

    [HttpGet("subjects")]
    [ProducesResponseType(typeof(IReadOnlyList<SubjectDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SubjectDto>>> GetSubjects([FromQuery] Guid? boardId, [FromQuery] Guid? classLevelId, CancellationToken ct) =>
        Ok(await _service.GetSubjectsAsync(boardId, classLevelId, ct));

    [HttpGet("subjects/{id:guid}")]
    [ProducesResponseType(typeof(SubjectDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SubjectDto>> GetSubject(Guid id, CancellationToken ct) => Ok(await _service.GetSubjectAsync(id, ct));

    [HttpPost("subjects")]
    [ProducesResponseType(typeof(SubjectDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<SubjectDto>> CreateSubject(CreateSubjectRequest request, CancellationToken ct)
    {
        var invalid = await ValidateAsync(request, ct);
        if (invalid is not null) return invalid;
        var created = await _service.CreateSubjectAsync(request, ct);
        return CreatedAtAction(nameof(GetSubject), new { id = created.Id }, created);
    }

    [HttpPut("subjects/{id:guid}")]
    [ProducesResponseType(typeof(SubjectDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SubjectDto>> UpdateSubject(Guid id, UpdateSubjectRequest request, CancellationToken ct)
    {
        var invalid = await ValidateAsync(request, ct);
        if (invalid is not null) return invalid;
        return Ok(await _service.UpdateSubjectAsync(id, request, ct));
    }

    [HttpDelete("subjects/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteSubject(Guid id, CancellationToken ct)
    {
        await _service.DeleteSubjectAsync(id, ct);
        return NoContent();
    }

    [HttpGet("skill-tags")]
    [ProducesResponseType(typeof(IReadOnlyList<SkillTagDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SkillTagDto>>> GetSkillTags([FromQuery] Guid? subjectId, CancellationToken ct) =>
        Ok(await _service.GetSkillTagsAsync(subjectId, ct));

    [HttpGet("skill-tags/{id:guid}")]
    [ProducesResponseType(typeof(SkillTagDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SkillTagDto>> GetSkillTag(Guid id, CancellationToken ct) => Ok(await _service.GetSkillTagAsync(id, ct));

    [HttpPost("skill-tags")]
    [ProducesResponseType(typeof(SkillTagDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<SkillTagDto>> CreateSkillTag(CreateSkillTagRequest request, CancellationToken ct)
    {
        var invalid = await ValidateAsync(request, ct);
        if (invalid is not null) return invalid;
        var created = await _service.CreateSkillTagAsync(request, ct);
        return CreatedAtAction(nameof(GetSkillTag), new { id = created.Id }, created);
    }

    [HttpPut("skill-tags/{id:guid}")]
    [ProducesResponseType(typeof(SkillTagDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SkillTagDto>> UpdateSkillTag(Guid id, UpdateSkillTagRequest request, CancellationToken ct)
    {
        var invalid = await ValidateAsync(request, ct);
        if (invalid is not null) return invalid;
        return Ok(await _service.UpdateSkillTagAsync(id, request, ct));
    }

    [HttpDelete("skill-tags/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteSkillTag(Guid id, CancellationToken ct)
    {
        await _service.DeleteSkillTagAsync(id, ct);
        return NoContent();
    }

    [HttpGet("question-sets")]
    [ProducesResponseType(typeof(IReadOnlyList<QuestionSetDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<QuestionSetDto>>> GetQuestionSets([FromQuery] Guid? subjectId, [FromQuery] QuestionSetType? type, [FromQuery] EntityStatus? status, CancellationToken ct) =>
        Ok(await _service.GetQuestionSetsAsync(subjectId, type, status, ct));

    [HttpGet("question-sets/{id:guid}")]
    [ProducesResponseType(typeof(QuestionSetDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<QuestionSetDto>> GetQuestionSet(Guid id, CancellationToken ct) => Ok(await _service.GetQuestionSetAsync(id, ct));

    [HttpPost("question-sets")]
    [ProducesResponseType(typeof(QuestionSetDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<QuestionSetDto>> CreateQuestionSet(CreateQuestionSetRequest request, CancellationToken ct)
    {
        var invalid = await ValidateAsync(request, ct);
        if (invalid is not null) return invalid;
        var created = await _service.CreateQuestionSetAsync(request, ct);
        return CreatedAtAction(nameof(GetQuestionSet), new { id = created.Id }, created);
    }

    [HttpPut("question-sets/{id:guid}")]
    [ProducesResponseType(typeof(QuestionSetDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<QuestionSetDto>> UpdateQuestionSet(Guid id, UpdateQuestionSetRequest request, CancellationToken ct)
    {
        var invalid = await ValidateAsync(request, ct);
        if (invalid is not null) return invalid;
        return Ok(await _service.UpdateQuestionSetAsync(id, request, ct));
    }

    [HttpDelete("question-sets/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteQuestionSet(Guid id, CancellationToken ct)
    {
        await _service.DeleteQuestionSetAsync(id, ct);
        return NoContent();
    }

    [HttpPost("question-sets/{id:guid}/publish")]
    [ProducesResponseType(typeof(QuestionSetDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<QuestionSetDto>> PublishQuestionSet(Guid id, CancellationToken ct) =>
        Ok(await _service.PublishQuestionSetAsync(id, ct));

    [HttpGet("question-sets/{id:guid}/assignments")]
    [ProducesResponseType(typeof(IReadOnlyList<QuestionSetAssignmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<QuestionSetAssignmentDto>>> GetQuestionSetAssignments(Guid id, CancellationToken ct) =>
        Ok(await _service.GetQuestionSetAssignmentsAsync(id, ct));

    [HttpPut("question-sets/{id:guid}/assignments")]
    [ProducesResponseType(typeof(IReadOnlyList<QuestionSetAssignmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<QuestionSetAssignmentDto>>> AssignQuestionSetStudents(
        Guid id,
        AssignQuestionSetStudentsRequest request,
        CancellationToken ct) =>
        Ok(await _service.AssignQuestionSetStudentsAsync(id, request, ct));

    [HttpGet("questions")]
    [ProducesResponseType(typeof(IReadOnlyList<QuestionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<QuestionDto>>> GetQuestions([FromQuery] Guid? questionSetId, [FromQuery] Guid? skillTagId, CancellationToken ct) =>
        Ok(await _service.GetQuestionsAsync(questionSetId, skillTagId, ct));

    [HttpGet("questions/{id:guid}")]
    [ProducesResponseType(typeof(QuestionDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<QuestionDto>> GetQuestion(Guid id, CancellationToken ct) => Ok(await _service.GetQuestionAsync(id, ct));

    [HttpPost("questions")]
    [ProducesResponseType(typeof(QuestionDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<QuestionDto>> CreateQuestion(CreateQuestionRequest request, CancellationToken ct)
    {
        var invalid = await ValidateAsync(request, ct);
        if (invalid is not null) return invalid;
        var created = await _service.CreateQuestionAsync(request, ct);
        return CreatedAtAction(nameof(GetQuestion), new { id = created.Id }, created);
    }

    [HttpPut("questions/{id:guid}")]
    [ProducesResponseType(typeof(QuestionDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<QuestionDto>> UpdateQuestion(Guid id, UpdateQuestionRequest request, CancellationToken ct)
    {
        var invalid = await ValidateAsync(request, ct);
        if (invalid is not null) return invalid;
        return Ok(await _service.UpdateQuestionAsync(id, request, ct));
    }

    [HttpDelete("questions/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteQuestion(Guid id, CancellationToken ct)
    {
        await _service.DeleteQuestionAsync(id, ct);
        return NoContent();
    }

    /// <summary>Imports questions from a JSON BulkImportRequest or a CSV file with documented headers.</summary>
    [HttpPost("questions/bulk-import")]
    [Consumes("application/json", "text/csv")]
    [ProducesResponseType(typeof(BulkImportResult), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BulkImportResult>> BulkImport([FromQuery] Guid? questionSetId, CancellationToken ct)
    {
        BulkImportRequest request;
        if (Request.ContentType?.StartsWith("text/csv", StringComparison.OrdinalIgnoreCase) == true)
        {
            if (!questionSetId.HasValue)
                return BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]> { ["questionSetId"] = ["The questionSetId query parameter is required for CSV imports."] }) { Status = StatusCodes.Status400BadRequest });
            try { request = await ReadCsvImportAsync(questionSetId.Value, Request.Body, ct); }
            catch (Exception ex) when (ex is MalformedLineException or JsonException or FormatException or InvalidOperationException)
            {
                return BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]> { ["body"] = [ex.Message] }) { Status = StatusCodes.Status400BadRequest });
            }
        }
        else
        {
            try
            {
                request = await JsonSerializer.DeserializeAsync<BulkImportRequest>(Request.Body, new JsonSerializerOptions(JsonSerializerDefaults.Web), ct)
                    ?? throw new JsonException("A JSON bulk-import object is required.");
            }
            catch (JsonException ex)
            {
                return BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]> { ["body"] = [ex.Message] }) { Status = StatusCodes.Status400BadRequest });
            }
        }

        var invalid = await ValidateAsync(request, ct);
        if (invalid is not null) return invalid;
        var result = await _service.BulkImportAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpGet("workflows")]
    [ProducesResponseType(typeof(IReadOnlyList<WorkflowGraphDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WorkflowGraphDto>>> GetWorkflows([FromQuery] Guid? subjectId, CancellationToken ct) =>
        Ok(await _service.GetWorkflowsAsync(subjectId, ct));

    [HttpGet("workflows/{id:guid}")]
    [ProducesResponseType(typeof(WorkflowGraphDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<WorkflowGraphDto>> GetWorkflow(Guid id, CancellationToken ct) => Ok(await _service.GetWorkflowAsync(id, ct));

    [HttpPost("workflows")]
    [ProducesResponseType(typeof(WorkflowGraphDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<WorkflowGraphDto>> CreateWorkflow(CreateWorkflowRequest request, CancellationToken ct)
    {
        var invalid = await ValidateAsync(request, ct);
        if (invalid is not null) return invalid;
        var created = await _service.CreateWorkflowAsync(request, ct);
        return CreatedAtAction(nameof(GetWorkflow), new { id = created.Id }, created);
    }

    [HttpPut("workflows/{id:guid}")]
    [ProducesResponseType(typeof(WorkflowGraphDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<WorkflowGraphDto>> UpdateWorkflow(Guid id, UpdateWorkflowRequest request, CancellationToken ct)
    {
        var invalid = await ValidateAsync(request, ct);
        if (invalid is not null) return invalid;
        return Ok(await _service.UpdateWorkflowAsync(id, request, ct));
    }

    [HttpPost("workflows/{id:guid}/publish")]
    [ProducesResponseType(typeof(WorkflowGraphDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<WorkflowGraphDto>> PublishWorkflow(Guid id, CancellationToken ct) =>
        Ok(await _service.PublishWorkflowAsync(id, ct));

    private async Task<ObjectResult?> ValidateAsync<T>(T request, CancellationToken ct)
    {
        var validator = HttpContext.RequestServices.GetService<IValidator<T>>();
        if (validator is null) return null;
        var result = await validator.ValidateAsync(request, ct);
        if (result.IsValid) return null;
        var errors = result.Errors.GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
        return BadRequest(new ValidationProblemDetails(errors) { Status = StatusCodes.Status400BadRequest });
    }

    private static Task<BulkImportRequest> ReadCsvImportAsync(Guid questionSetId, Stream stream, CancellationToken ct)
    {
        using var parser = new TextFieldParser(stream);
        parser.TextFieldType = FieldType.Delimited;
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;
        if (parser.EndOfData) throw new FormatException("CSV file is empty.");
        var headers = parser.ReadFields()?.Select(h => h.Trim()).ToArray() ?? throw new FormatException("CSV header row is missing.");
        var required = new[] { "PromptText", "SkillTagCode", "Options", "CorrectAnswer" };
        var missing = required.Where(r => !headers.Contains(r, StringComparer.OrdinalIgnoreCase)).ToArray();
        if (missing.Length > 0) throw new FormatException($"CSV is missing required columns: {string.Join(", ", missing)}.");
        var items = new List<BulkImportQuestionItem>();
        while (!parser.EndOfData)
        {
            ct.ThrowIfCancellationRequested();
            var fields = parser.ReadFields() ?? [];
            if (fields.Length != headers.Length) throw new FormatException("CSV rows must have the same number of columns as the header.");
            var row = headers.Select((name, i) => new { name, value = fields[i] }).ToDictionary(x => x.name, x => x.value, StringComparer.OrdinalIgnoreCase);
            JsonElement ReadJson(string name, string fallback = "null") =>
                JsonDocument.Parse(string.IsNullOrWhiteSpace(row.GetValueOrDefault(name)) ? fallback : row[name]).RootElement.Clone();
            var difficulty = DifficultyLevel.Easy;
            if (row.TryGetValue("Difficulty", out var difficultyText) && !string.IsNullOrWhiteSpace(difficultyText) &&
                !Enum.TryParse(difficultyText, true, out difficulty))
                throw new FormatException($"Unknown Difficulty '{difficultyText}'.");
            var questionType = QuestionType.MultipleChoice;
            if (row.TryGetValue("Type", out var typeText) && !string.IsNullOrWhiteSpace(typeText) &&
                !Enum.TryParse(typeText, true, out questionType))
                throw new FormatException($"Unknown question Type '{typeText}'.");
            items.Add(new BulkImportQuestionItem(
                row["PromptText"], row["SkillTagCode"], row.GetValueOrDefault("SkillTagName"),
                JsonSerializer.Deserialize<List<QuestionOptionDto>>(ReadJson("Options", "[]").GetRawText()) ?? [],
                ReadJson("CorrectAnswer"), row.GetValueOrDefault("HintText"), row.GetValueOrDefault("ExplanationText"),
                row.GetValueOrDefault("ImageUrl"), row.GetValueOrDefault("AudioUrl"), difficulty,
                int.TryParse(row.GetValueOrDefault("DisplayOrder"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var order) ? order : items.Count + 1,
                int.TryParse(row.GetValueOrDefault("Points"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var points) ? points : 1,
                questionType));
        }
        return Task.FromResult(new BulkImportRequest(questionSetId, items));
    }
}
