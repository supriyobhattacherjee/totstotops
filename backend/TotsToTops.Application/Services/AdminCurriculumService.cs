namespace TotsToTops.Application.Services;

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TotsToTops.Application.Abstractions;
using TotsToTops.Application.Common;
using TotsToTops.Application.Dtos;
using TotsToTops.Domain.Entities;
using TotsToTops.Domain.Enums;

public sealed class AdminCurriculumService : IAdminCurriculumService
{
    private readonly ITotsToTopsDbContext _db;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public AdminCurriculumService(ITotsToTopsDbContext db) => _db = db;

    // ---------------- Boards ----------------
    public async Task<IReadOnlyList<BoardDto>> GetBoardsAsync(CancellationToken ct) =>
        await _db.Boards.AsNoTracking().OrderBy(x => x.Code).Select(x => Map(x)).ToListAsync(ct);

    public async Task<BoardDto> GetBoardAsync(Guid id, CancellationToken ct) => Map(await FindBoardAsync(id, ct));

    public async Task<BoardDto> CreateBoardAsync(CreateBoardRequest r, CancellationToken ct)
    {
        var code = r.Code.Trim();
        if (await _db.Boards.AnyAsync(x => x.Code == code, ct))
            throw new ConflictException($"Board code '{r.Code}' already exists.");
        var e = new Board { Code = code, Name = r.Name.Trim(), Description = r.Description, Status = EntityStatus.Draft };
        _db.Boards.Add(e);
        await SaveAsync(ct);
        return Map(e);
    }

    public async Task<BoardDto> UpdateBoardAsync(Guid id, UpdateBoardRequest r, CancellationToken ct)
    {
        var e = await FindBoardAsync(id, ct);
        var code = r.Code.Trim();
        if (await _db.Boards.AnyAsync(x => x.Id != id && x.Code == code, ct))
            throw new ConflictException($"Board code '{r.Code}' already exists.");
        e.Code = code; e.Name = r.Name.Trim(); e.Description = r.Description; e.Status = r.Status;
        await SaveAsync(ct);
        return Map(e);
    }

    public async Task DeleteBoardAsync(Guid id, CancellationToken ct)
    {
        var e = await FindBoardAsync(id, ct);
        _db.Boards.Remove(e);
        await SaveAsync(ct);
    }

    // ---------------- Class levels ----------------
    public async Task<IReadOnlyList<ClassLevelDto>> GetClassLevelsAsync(CancellationToken ct) =>
        await _db.ClassLevels.AsNoTracking().OrderBy(x => x.Grade).Select(x => Map(x)).ToListAsync(ct);

    public async Task<ClassLevelDto> GetClassLevelAsync(Guid id, CancellationToken ct) => Map(await FindClassAsync(id, ct));

    public async Task<ClassLevelDto> CreateClassLevelAsync(CreateClassLevelRequest r, CancellationToken ct)
    {
        if (await _db.ClassLevels.AnyAsync(x => x.Grade == r.Grade, ct))
            throw new ConflictException($"Class with grade {r.Grade} already exists.");
        var e = new ClassLevel { Name = r.Name.Trim(), Grade = r.Grade, Status = EntityStatus.Draft };
        _db.ClassLevels.Add(e);
        await SaveAsync(ct);
        return Map(e);
    }

    public async Task<ClassLevelDto> UpdateClassLevelAsync(Guid id, UpdateClassLevelRequest r, CancellationToken ct)
    {
        var e = await FindClassAsync(id, ct);
        if (await _db.ClassLevels.AnyAsync(x => x.Id != id && x.Grade == r.Grade, ct))
            throw new ConflictException($"Class with grade {r.Grade} already exists.");
        e.Name = r.Name.Trim(); e.Grade = r.Grade; e.Status = r.Status;
        await SaveAsync(ct);
        return Map(e);
    }

    public async Task DeleteClassLevelAsync(Guid id, CancellationToken ct)
    {
        var e = await FindClassAsync(id, ct);
        _db.ClassLevels.Remove(e);
        await SaveAsync(ct);
    }

    // ---------------- Subjects ----------------
    public async Task<IReadOnlyList<SubjectDto>> GetSubjectsAsync(Guid? boardId, Guid? classLevelId, CancellationToken ct)
    {
        var q = _db.Subjects.AsNoTracking().AsQueryable();
        if (boardId.HasValue) q = q.Where(x => x.BoardId == boardId.Value);
        if (classLevelId.HasValue) q = q.Where(x => x.ClassLevelId == classLevelId.Value);
        return await q.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name).Select(x => Map(x)).ToListAsync(ct);
    }

    public async Task<SubjectDto> GetSubjectAsync(Guid id, CancellationToken ct) => Map(await FindSubjectAsync(id, ct));

    public async Task<SubjectDto> CreateSubjectAsync(CreateSubjectRequest r, CancellationToken ct)
    {
        await FindBoardAsync(r.BoardId, ct);
        await FindClassAsync(r.ClassLevelId, ct);
        var code = r.Code.Trim();
        if (await _db.Subjects.AnyAsync(x => x.BoardId == r.BoardId && x.ClassLevelId == r.ClassLevelId && x.Code == code, ct))
            throw new ConflictException($"Subject code '{r.Code}' already exists for this board/class.");
        var e = new Subject { BoardId = r.BoardId, ClassLevelId = r.ClassLevelId, Code = code, Name = r.Name.Trim(), Description = r.Description, DisplayOrder = r.DisplayOrder, Status = EntityStatus.Draft };
        _db.Subjects.Add(e);
        await SaveAsync(ct);
        return Map(e);
    }

    public async Task<SubjectDto> UpdateSubjectAsync(Guid id, UpdateSubjectRequest r, CancellationToken ct)
    {
        var e = await FindSubjectAsync(id, ct);
        await FindBoardAsync(r.BoardId, ct);
        await FindClassAsync(r.ClassLevelId, ct);
        var code = r.Code.Trim();
        if (await _db.Subjects.AnyAsync(x => x.Id != id && x.BoardId == r.BoardId && x.ClassLevelId == r.ClassLevelId && x.Code == code, ct))
            throw new ConflictException($"Subject code '{r.Code}' already exists for this board/class.");
        e.BoardId = r.BoardId; e.ClassLevelId = r.ClassLevelId; e.Code = code; e.Name = r.Name.Trim();
        e.Description = r.Description; e.DisplayOrder = r.DisplayOrder; e.Status = r.Status;
        await SaveAsync(ct);
        return Map(e);
    }

    public async Task DeleteSubjectAsync(Guid id, CancellationToken ct)
    {
        var e = await FindSubjectAsync(id, ct);
        _db.Subjects.Remove(e);
        await SaveAsync(ct);
    }

    // ---------------- Skill tags ----------------
    public async Task<IReadOnlyList<SkillTagDto>> GetSkillTagsAsync(Guid? subjectId, CancellationToken ct)
    {
        var q = _db.SkillTags.AsNoTracking().AsQueryable();
        if (subjectId.HasValue) q = q.Where(x => x.SubjectId == subjectId.Value);
        return await q.OrderBy(x => x.Code).Select(x => Map(x)).ToListAsync(ct);
    }

    public async Task<SkillTagDto> GetSkillTagAsync(Guid id, CancellationToken ct) => Map(await FindSkillTagAsync(id, ct));

    public async Task<SkillTagDto> CreateSkillTagAsync(CreateSkillTagRequest r, CancellationToken ct)
    {
        await FindSubjectAsync(r.SubjectId, ct);
        var code = r.Code.Trim();
        if (await _db.SkillTags.AnyAsync(x => x.SubjectId == r.SubjectId && x.Code == code, ct))
            throw new ConflictException($"Skill tag '{r.Code}' already exists for this subject.");
        var e = new SkillTag { SubjectId = r.SubjectId, Code = code, Name = r.Name.Trim(), Description = r.Description, Status = EntityStatus.Draft };
        _db.SkillTags.Add(e);
        await SaveAsync(ct);
        return Map(e);
    }

    public async Task<SkillTagDto> UpdateSkillTagAsync(Guid id, UpdateSkillTagRequest r, CancellationToken ct)
    {
        var e = await FindSkillTagAsync(id, ct);
        await FindSubjectAsync(r.SubjectId, ct);
        var code = r.Code.Trim();
        if (await _db.SkillTags.AnyAsync(x => x.Id != id && x.SubjectId == r.SubjectId && x.Code == code, ct))
            throw new ConflictException($"Skill tag '{r.Code}' already exists for this subject.");
        e.SubjectId = r.SubjectId; e.Code = code; e.Name = r.Name.Trim(); e.Description = r.Description; e.Status = r.Status;
        await SaveAsync(ct);
        return Map(e);
    }

    public async Task DeleteSkillTagAsync(Guid id, CancellationToken ct)
    {
        var e = await FindSkillTagAsync(id, ct);
        _db.SkillTags.Remove(e);
        await SaveAsync(ct);
    }

    // ---------------- Question sets ----------------
    public async Task<IReadOnlyList<QuestionSetDto>> GetQuestionSetsAsync(Guid? subjectId, QuestionSetType? type, EntityStatus? status, CancellationToken ct)
    {
        var q = _db.QuestionSets.AsNoTracking().AsQueryable();
        if (subjectId.HasValue) q = q.Where(x => x.SubjectId == subjectId.Value);
        if (type.HasValue) q = q.Where(x => x.Type == type.Value);
        if (status.HasValue) q = q.Where(x => x.Status == status.Value);
        var list = await q.OrderBy(x => x.Title).ToListAsync(ct);
        var setIds = list.Select(s => s.Id).ToList();
        var counts = await _db.Questions.AsNoTracking()
            .Where(x => setIds.Contains(x.QuestionSetId))
            .GroupBy(x => x.QuestionSetId).Select(g => new { SetId = g.Key, Count = g.Count() }).ToListAsync(ct);
        var assignedCounts = await _db.QuestionSetAssignments.AsNoTracking()
            .Where(x => setIds.Contains(x.QuestionSetId))
            .GroupBy(x => x.QuestionSetId).Select(g => new { SetId = g.Key, Count = g.Count() }).ToListAsync(ct);
        return list.Select(s => Map(
            s,
            counts.FirstOrDefault(c => c.SetId == s.Id)?.Count ?? 0,
            assignedCounts.FirstOrDefault(c => c.SetId == s.Id)?.Count ?? 0)).ToList();
    }

    public async Task<QuestionSetDto> GetQuestionSetAsync(Guid id, CancellationToken ct)
    {
        var e = await FindQuestionSetAsync(id, ct);
        var count = await _db.Questions.CountAsync(x => x.QuestionSetId == id, ct);
        var assignedCount = await _db.QuestionSetAssignments.CountAsync(x => x.QuestionSetId == id, ct);
        return Map(e, count, assignedCount);
    }

    public async Task<QuestionSetDto> CreateQuestionSetAsync(CreateQuestionSetRequest r, CancellationToken ct)
    {
        await FindSubjectAsync(r.SubjectId, ct);
        var e = new QuestionSet
        {
            SubjectId = r.SubjectId, Title = r.Title.Trim(), Description = r.Description, Difficulty = r.Difficulty,
            Type = r.Type, SurveyJsSchemaJson = r.SurveyJsSchema?.GetRawText(), TimeLimitMinutes = r.TimeLimitMinutes,
            PassingThresholdPercent = r.PassingThresholdPercent, AllowsFileUpload = r.AllowsFileUpload, Status = EntityStatus.Draft
        };
        _db.QuestionSets.Add(e);
        await SaveAsync(ct);
        return Map(e, 0, 0);
    }

    public async Task<QuestionSetDto> UpdateQuestionSetAsync(Guid id, UpdateQuestionSetRequest r, CancellationToken ct)
    {
        var e = await FindQuestionSetAsync(id, ct);
        if (e.Status != r.Status && r.Status == EntityStatus.Published)
            throw new InvalidStateTransitionException("Use the publish endpoint to move a Draft question set to Published.");
        await FindSubjectAsync(r.SubjectId, ct);
        e.SubjectId = r.SubjectId; e.Title = r.Title.Trim(); e.Description = r.Description; e.Difficulty = r.Difficulty;
        e.Type = r.Type; e.SurveyJsSchemaJson = r.SurveyJsSchema?.GetRawText(); e.TimeLimitMinutes = r.TimeLimitMinutes;
        e.PassingThresholdPercent = r.PassingThresholdPercent; e.AllowsFileUpload = r.AllowsFileUpload; e.Status = r.Status;
        await SaveAsync(ct);
        var count = await _db.Questions.CountAsync(x => x.QuestionSetId == id, ct);
        var assignedCount = await _db.QuestionSetAssignments.CountAsync(x => x.QuestionSetId == id, ct);
        return Map(e, count, assignedCount);
    }

    public async Task DeleteQuestionSetAsync(Guid id, CancellationToken ct)
    {
        var e = await FindQuestionSetAsync(id, ct);
        _db.QuestionSets.Remove(e);
        await SaveAsync(ct);
    }

    public async Task<QuestionSetDto> PublishQuestionSetAsync(Guid id, CancellationToken ct)
    {
        var e = await FindQuestionSetAsync(id, ct);
        if (e.Status == EntityStatus.Published)
            throw new InvalidStateTransitionException($"Question set '{id}' is already Published.");
        if (e.Status == EntityStatus.Archived)
            throw new InvalidStateTransitionException($"Question set '{id}' is Archived and cannot be published.");
        var count = await _db.Questions.CountAsync(x => x.QuestionSetId == id, ct);
        if (count == 0)
            throw new InvalidStateTransitionException($"Question set '{id}' has no questions and cannot be published.");
        e.Status = EntityStatus.Published;
        await SaveAsync(ct);
        var assignedCount = await _db.QuestionSetAssignments.CountAsync(x => x.QuestionSetId == id, ct);
        return Map(e, count, assignedCount);
    }

    public async Task<IReadOnlyList<QuestionSetAssignmentDto>> GetQuestionSetAssignmentsAsync(Guid questionSetId, CancellationToken ct)
    {
        await FindQuestionSetAsync(questionSetId, ct);
        return await _db.QuestionSetAssignments.AsNoTracking()
            .Where(x => x.QuestionSetId == questionSetId)
            .Include(x => x.QuestionSet)
            .Include(x => x.Student).ThenInclude(s => s.Board)
            .Include(x => x.Student).ThenInclude(s => s.ClassLevel)
            .OrderBy(x => x.Student.FullName)
            .Select(x => new QuestionSetAssignmentDto(
                x.Id,
                x.QuestionSetId,
                x.QuestionSet.Title,
                x.StudentId,
                x.Student.FullName,
                x.Student.Username,
                x.Student.Email,
                x.Student.Board != null ? x.Student.Board.Name : null,
                x.Student.ClassLevel != null ? x.Student.ClassLevel.Name : null,
                x.AssignedAt))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<QuestionSetAssignmentDto>> AssignQuestionSetStudentsAsync(
        Guid questionSetId,
        AssignQuestionSetStudentsRequest request,
        CancellationToken ct)
    {
        var set = await FindQuestionSetAsync(questionSetId, ct);
        var requestedIds = (request.StudentIds ?? [])
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToHashSet();

        if (requestedIds.Count > 0)
        {
            var existingStudentIds = await _db.Students.AsNoTracking()
                .Where(s => requestedIds.Contains(s.Id))
                .Select(s => s.Id)
                .ToListAsync(ct);
            var missing = requestedIds.Except(existingStudentIds).ToList();
            if (missing.Count > 0)
                throw new NotFoundException("Student", missing[0]);
        }

        var current = await _db.QuestionSetAssignments
            .Where(x => x.QuestionSetId == questionSetId)
            .ToListAsync(ct);

        var toRemove = current.Where(x => !requestedIds.Contains(x.StudentId)).ToList();
        if (toRemove.Count > 0)
            _db.QuestionSetAssignments.RemoveRange(toRemove);

        var currentIds = current.Select(x => x.StudentId).ToHashSet();
        var now = DateTimeOffset.UtcNow;
        foreach (var studentId in requestedIds.Where(id => !currentIds.Contains(id)))
        {
            _db.QuestionSetAssignments.Add(new QuestionSetAssignment
            {
                QuestionSetId = set.Id,
                StudentId = studentId,
                AssignedAt = now,
                Status = EntityStatus.Published
            });
        }

        await SaveAsync(ct);
        return await GetQuestionSetAssignmentsAsync(questionSetId, ct);
    }

    // ---------------- Questions ----------------
    public async Task<IReadOnlyList<QuestionDto>> GetQuestionsAsync(Guid? questionSetId, Guid? skillTagId, CancellationToken ct)
    {
        var q = _db.Questions.AsNoTracking().AsQueryable();
        if (questionSetId.HasValue) q = q.Where(x => x.QuestionSetId == questionSetId.Value);
        if (skillTagId.HasValue) q = q.Where(x => x.SkillTagId == skillTagId.Value);
        var list = await q.OrderBy(x => x.QuestionSetId).ThenBy(x => x.DisplayOrder).ToListAsync(ct);
        return list.Select(Map).ToList();
    }

    public async Task<QuestionDto> GetQuestionAsync(Guid id, CancellationToken ct) => Map(await FindQuestionAsync(id, ct));

    public async Task<QuestionDto> CreateQuestionAsync(CreateQuestionRequest r, CancellationToken ct)
    {
        await ValidateQuestionRefsAsync(r.QuestionSetId, r.SkillTagId, ct);
        var e = ToEntity(r);
        _db.Questions.Add(e);
        await SaveAsync(ct);
        return Map(e);
    }

    public async Task<QuestionDto> UpdateQuestionAsync(Guid id, UpdateQuestionRequest r, CancellationToken ct)
    {
        var e = await FindQuestionAsync(id, ct);
        await ValidateQuestionRefsAsync(r.QuestionSetId, r.SkillTagId, ct);
        e.QuestionSetId = r.QuestionSetId; e.SkillTagId = r.SkillTagId; e.PromptText = r.PromptText.Trim();
        e.ImageUrl = r.ImageUrl; e.AudioUrl = r.AudioUrl;
        e.Type = r.Type;
        e.SurveyJsQuestionJson = BuildSurveyJson(r.SurveyJsQuestion, r.PromptText, r.Options, r.Type);
        e.HintText = r.HintText; e.ExplanationText = r.ExplanationText;
        e.OptionsJson = JsonSerializer.Serialize(r.Options ?? [], JsonOptions);
        e.CorrectAnswerJson = NormalizeCorrectAnswerJson(r.CorrectAnswer, r.Type);
        e.Difficulty = r.Difficulty; e.DisplayOrder = r.DisplayOrder; e.Points = r.Points; e.Status = r.Status;
        await SaveAsync(ct);
        return Map(e);
    }

    public async Task DeleteQuestionAsync(Guid id, CancellationToken ct)
    {
        var e = await FindQuestionAsync(id, ct);
        _db.Questions.Remove(e);
        await SaveAsync(ct);
    }

    public async Task<BulkImportResult> BulkImportAsync(BulkImportRequest r, CancellationToken ct)
    {
        var set = await FindQuestionSetAsync(r.QuestionSetId, ct);
        if (set.Status != EntityStatus.Draft)
            throw new InvalidStateTransitionException("Questions can only be bulk-imported into a Draft question set.");
        var createdSkillTags = 0;
        var tagCache = new Dictionary<string, SkillTag>(StringComparer.OrdinalIgnoreCase);
        var ids = new List<Guid>();

        foreach (var item in r.Items.OrderBy(i => i.DisplayOrder))
        {
            var tagCode = item.SkillTagCode.Trim();
            if (!tagCache.TryGetValue(tagCode, out var tag))
            {
                tag = await _db.SkillTags.FirstOrDefaultAsync(x => x.SubjectId == set.SubjectId && x.Code == tagCode, ct);
                if (tag is null)
                {
                    tag = new SkillTag
                    {
                        SubjectId = set.SubjectId, Code = tagCode,
                        Name = string.IsNullOrWhiteSpace(item.SkillTagName) ? tagCode : item.SkillTagName.Trim(),
                        Status = EntityStatus.Published
                    };
                    _db.SkillTags.Add(tag);
                    createdSkillTags++;
                }
                tagCache[tagCode] = tag;
            }

            var options = (item.Options ?? []).Select(o => new QuestionOptionDto(o.Value, o.Text)).ToList();
            var q = new Question
            {
                QuestionSetId = set.Id, SkillTag = tag, PromptText = item.PromptText.Trim(),
                ImageUrl = item.ImageUrl, AudioUrl = item.AudioUrl, Type = item.Type,
                SurveyJsQuestionJson = BuildSurveyJson(null, item.PromptText, options, item.Type),
                HintText = item.HintText, ExplanationText = item.ExplanationText,
                OptionsJson = JsonSerializer.Serialize(options, JsonOptions),
                CorrectAnswerJson = NormalizeCorrectAnswerJson(item.CorrectAnswer, item.Type),
                Difficulty = item.Difficulty, DisplayOrder = item.DisplayOrder, Points = item.Points,
                Status = EntityStatus.Published
            };
            _db.Questions.Add(q);
            ids.Add(q.Id);
        }

        await SaveAsync(ct);
        return new BulkImportResult(set.Id, ids.Count, createdSkillTags, ids);
    }

    // ---------------- Workflows ----------------
    public async Task<IReadOnlyList<WorkflowGraphDto>> GetWorkflowsAsync(Guid? subjectId, CancellationToken ct)
    {
        var q = _db.WorkflowGraphs.AsNoTracking().AsQueryable();
        if (subjectId.HasValue) q = q.Where(x => x.SubjectId == subjectId.Value);
        var list = await q.OrderBy(x => x.Title).ToListAsync(ct);
        return list.Select(Map).ToList();
    }

    public async Task<WorkflowGraphDto> GetWorkflowAsync(Guid id, CancellationToken ct) => Map(await FindWorkflowAsync(id, ct));

    public async Task<WorkflowGraphDto> CreateWorkflowAsync(CreateWorkflowRequest r, CancellationToken ct)
    {
        await ValidateWorkflowRefsAsync(r.BoardId, r.ClassLevelId, r.SubjectId, ct);
        var e = new WorkflowGraph
        {
            BoardId = r.BoardId, ClassLevelId = r.ClassLevelId, SubjectId = r.SubjectId, Title = r.Title.Trim(),
            Description = r.Description, NodesJson = r.Nodes.GetRawText(), EdgesJson = r.Edges.GetRawText(),
            Version = 1, Status = EntityStatus.Draft
        };
        _db.WorkflowGraphs.Add(e);
        await SaveAsync(ct);
        return Map(e);
    }

    public async Task<WorkflowGraphDto> UpdateWorkflowAsync(Guid id, UpdateWorkflowRequest r, CancellationToken ct)
    {
        var e = await FindWorkflowAsync(id, ct);
        if (e.Status != r.Status && r.Status == EntityStatus.Published)
            throw new InvalidStateTransitionException("Use the publish endpoint to move a Draft workflow to Published.");
        await ValidateWorkflowRefsAsync(r.BoardId, r.ClassLevelId, r.SubjectId, ct);
        e.BoardId = r.BoardId; e.ClassLevelId = r.ClassLevelId; e.SubjectId = r.SubjectId; e.Title = r.Title.Trim();
        e.Description = r.Description; e.NodesJson = r.Nodes.GetRawText(); e.EdgesJson = r.Edges.GetRawText();
        e.Status = r.Status; e.Version += 1;
        await SaveAsync(ct);
        return Map(e);
    }

    public async Task<WorkflowGraphDto> PublishWorkflowAsync(Guid id, CancellationToken ct)
    {
        var e = await FindWorkflowAsync(id, ct);
        if (e.Status != EntityStatus.Draft)
            throw new InvalidStateTransitionException($"Workflow '{id}' can only be published from Draft status.");
        e.Status = EntityStatus.Published;
        e.Version += 1;
        await SaveAsync(ct);
        return Map(e);
    }

    // ---------------- Helpers ----------------
    private async Task ValidateWorkflowRefsAsync(Guid boardId, Guid classLevelId, Guid subjectId, CancellationToken ct)
    {
        await FindBoardAsync(boardId, ct);
        await FindClassAsync(classLevelId, ct);
        var subject = await FindSubjectAsync(subjectId, ct);
        if (subject.BoardId != boardId || subject.ClassLevelId != classLevelId)
            throw new ConflictException("Subject does not belong to the given board/class.");
    }

    private async Task ValidateQuestionRefsAsync(Guid questionSetId, Guid skillTagId, CancellationToken ct)
    {
        var set = await FindQuestionSetAsync(questionSetId, ct);
        var tag = await FindSkillTagAsync(skillTagId, ct);
        if (tag.SubjectId != set.SubjectId)
            throw new ConflictException("Skill tag must belong to the same subject as the question set.");
        if (set.Status != EntityStatus.Draft)
            throw new InvalidStateTransitionException("Questions can only be added to a Draft question set.");
    }

    private async Task<Board> FindBoardAsync(Guid id, CancellationToken ct) =>
        await _db.Boards.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Board", id);
    private async Task<ClassLevel> FindClassAsync(Guid id, CancellationToken ct) =>
        await _db.ClassLevels.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("ClassLevel", id);
    private async Task<Subject> FindSubjectAsync(Guid id, CancellationToken ct) =>
        await _db.Subjects.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Subject", id);
    private async Task<SkillTag> FindSkillTagAsync(Guid id, CancellationToken ct) =>
        await _db.SkillTags.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("SkillTag", id);
    private async Task<QuestionSet> FindQuestionSetAsync(Guid id, CancellationToken ct) =>
        await _db.QuestionSets.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("QuestionSet", id);
    private async Task<Question> FindQuestionAsync(Guid id, CancellationToken ct) =>
        await _db.Questions.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Question", id);
    private async Task<WorkflowGraph> FindWorkflowAsync(Guid id, CancellationToken ct) =>
        await _db.WorkflowGraphs.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("WorkflowGraph", id);

    private async Task SaveAsync(CancellationToken ct)
    {
        try { await _db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) { throw new ConflictException($"Database constraint violated: {ex.InnerException?.Message ?? ex.Message}"); }
    }

    private static Question ToEntity(CreateQuestionRequest r) => new()
    {
        QuestionSetId = r.QuestionSetId, SkillTagId = r.SkillTagId, PromptText = r.PromptText.Trim(),
        ImageUrl = r.ImageUrl, AudioUrl = r.AudioUrl, Type = r.Type,
        SurveyJsQuestionJson = BuildSurveyJson(r.SurveyJsQuestion, r.PromptText, r.Options ?? [], r.Type),
        HintText = r.HintText, ExplanationText = r.ExplanationText,
        OptionsJson = JsonSerializer.Serialize(r.Options ?? [], JsonOptions),
        CorrectAnswerJson = NormalizeCorrectAnswerJson(r.CorrectAnswer, r.Type),
        Difficulty = r.Difficulty, DisplayOrder = r.DisplayOrder, Points = r.Points, Status = EntityStatus.Draft
    };

    private static string NormalizeCorrectAnswerJson(JsonElement value, QuestionType type)
    {
        if (value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            return type == QuestionType.Theoretical ? "null" : "\"\"";
        return value.GetRawText();
    }

    internal static string BuildSurveyJson(JsonElement? explicitJson, string prompt, IReadOnlyList<QuestionOptionDto> options, QuestionType type = QuestionType.MultipleChoice)
    {
        if (explicitJson.HasValue && explicitJson.Value.ValueKind != JsonValueKind.Undefined && explicitJson.Value.ValueKind != JsonValueKind.Null)
            return explicitJson.Value.GetRawText();
        if (type == QuestionType.Theoretical)
        {
            var theoreticalPayload = new
            {
                type = "comment",
                name = $"q_{Guid.NewGuid():N}",
                title = prompt,
                rows = 4,
                placeholder = "Type your answer here, or upload a photo/PDF of your written answer below.",
                isRequired = false
            };
            return JsonSerializer.Serialize(theoreticalPayload, JsonOptions);
        }
        var payload = new
        {
            type = "radiogroup",
            name = $"q_{Guid.NewGuid():N}",
            title = prompt,
            choices = options.Select(o => new { value = o.Value, text = o.Text }).ToArray(),
            isRequired = true
        };
        return JsonSerializer.Serialize(payload, JsonOptions);
    }

    private static JsonElement ParseJson(string? json, string fallback)
    {
        using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(json) ? fallback : json);
        return doc.RootElement.Clone();
    }

    private static BoardDto Map(Board e) => new(e.Id, e.Code, e.Name, e.Description, e.Status, e.CreatedAt, e.UpdatedAt);
    private static ClassLevelDto Map(ClassLevel e) => new(e.Id, e.Name, e.Grade, e.Status, e.CreatedAt, e.UpdatedAt);
    private static SubjectDto Map(Subject e) => new(e.Id, e.BoardId, e.ClassLevelId, e.Code, e.Name, e.Description, e.DisplayOrder, e.Status, e.CreatedAt, e.UpdatedAt);
    private static SkillTagDto Map(SkillTag e) => new(e.Id, e.SubjectId, e.Code, e.Name, e.Description, e.Status, e.CreatedAt, e.UpdatedAt);
    private static QuestionSetDto Map(QuestionSet e, int count, int assignedStudentCount) => new(
        e.Id, e.SubjectId, e.Title, e.Description, e.Difficulty, e.Type,
        string.IsNullOrWhiteSpace(e.SurveyJsSchemaJson) ? null : ParseJson(e.SurveyJsSchemaJson, "null"),
        e.TimeLimitMinutes, e.PassingThresholdPercent, e.AllowsFileUpload, e.Status, count, assignedStudentCount, e.CreatedAt, e.UpdatedAt);
    private static QuestionDto Map(Question e)
    {
        var options = JsonSerializer.Deserialize<List<QuestionOptionDto>>(string.IsNullOrWhiteSpace(e.OptionsJson) ? "[]" : e.OptionsJson, JsonOptions) ?? new();
        return new QuestionDto(e.Id, e.QuestionSetId, e.SkillTagId, e.PromptText, e.ImageUrl, e.AudioUrl,
            ParseJson(e.SurveyJsQuestionJson, "{}"), e.HintText, e.ExplanationText, options,
            ParseJson(e.CorrectAnswerJson, "null"), e.Difficulty, e.Type, e.DisplayOrder, e.Points, e.Status, e.CreatedAt, e.UpdatedAt);
    }
    private static WorkflowGraphDto Map(WorkflowGraph e) => new(
        e.Id, e.BoardId, e.ClassLevelId, e.SubjectId, e.Title, e.Description,
        ParseJson(e.NodesJson, "[]"), ParseJson(e.EdgesJson, "[]"), e.Version, e.Status, e.CreatedAt, e.UpdatedAt);
}
