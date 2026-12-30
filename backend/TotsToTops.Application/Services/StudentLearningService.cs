namespace TotsToTops.Application.Services;

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TotsToTops.Application.Abstractions;
using TotsToTops.Application.Common;
using TotsToTops.Application.Dtos;
using TotsToTops.Domain.Entities;
using TotsToTops.Domain.Enums;

public sealed class StudentLearningService : IStudentLearningService
{
    private readonly ITotsToTopsDbContext _db;
    private readonly LearningJudgmentService _judgment;
    private readonly IAttachmentStorage _storage;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public StudentLearningService(
        ITotsToTopsDbContext db,
        LearningJudgmentService judgment,
        IAttachmentStorage storage)
    {
        _db = db;
        _judgment = judgment;
        _storage = storage;
    }

    public async Task<IReadOnlyList<StudentCatalogItemDto>> GetCatalogAsync(
        Guid? boardId,
        Guid? classLevelId,
        Guid? subjectId,
        Guid? studentId,
        CancellationToken ct)
    {
        if (!studentId.HasValue || studentId.Value == Guid.Empty)
            return [];

        var sets = await _db.QuestionSets.AsNoTracking()
            .Where(x => x.Status == EntityStatus.Published
                && x.Subject.Status == EntityStatus.Published
                && x.Subject.Board.Status == EntityStatus.Published
                && x.Subject.ClassLevel.Status == EntityStatus.Published
                && x.Assignments.Any(a => a.StudentId == studentId.Value)
                && (!boardId.HasValue || x.Subject.BoardId == boardId.Value)
                && (!classLevelId.HasValue || x.Subject.ClassLevelId == classLevelId.Value)
                && (!subjectId.HasValue || x.SubjectId == subjectId.Value))
            .Select(x => new
            {
                Set = x,
                Subject = x.Subject,
                Board = x.Subject.Board,
                ClassLevel = x.Subject.ClassLevel,
                QuestionCount = x.Questions.Count(q => q.Status == EntityStatus.Published),
                ObjectiveCount = x.Questions.Count(q => q.Status == EntityStatus.Published && q.Type == QuestionType.MultipleChoice),
                TheoreticalCount = x.Questions.Count(q => q.Status == EntityStatus.Published && q.Type == QuestionType.Theoretical)
            })
            .Where(x => x.QuestionCount > 0)
            .OrderBy(x => x.Board.Code)
            .ThenBy(x => x.ClassLevel.Grade)
            .ThenBy(x => x.Subject.DisplayOrder)
            .ThenBy(x => x.Set.Title)
            .ToListAsync(ct);

        return sets.Select(x => new StudentCatalogItemDto(
            x.Set.Id,
            x.Set.Title,
            x.Set.Description,
            x.Set.Difficulty,
            x.Set.Type,
            x.Set.TimeLimitMinutes,
            x.Set.PassingThresholdPercent,
            x.QuestionCount,
            x.ObjectiveCount,
            x.TheoreticalCount,
            x.Set.AllowsFileUpload || x.TheoreticalCount > 0,
            x.Board.Id,
            x.Board.Code,
            x.Board.Name,
            x.ClassLevel.Id,
            x.ClassLevel.Name,
            x.ClassLevel.Grade,
            x.Subject.Id,
            x.Subject.Code,
            x.Subject.Name)).ToList();
    }

    public async Task<StudentSurveyDto> GetSurveyAsync(Guid questionSetId, Guid? studentId, CancellationToken ct)
    {
        if (!studentId.HasValue || studentId.Value == Guid.Empty)
            throw new ForbiddenException("You must be assigned to this question set by an administrator to attempt it.");

        var isAssigned = await _db.QuestionSetAssignments.AsNoTracking()
            .AnyAsync(a => a.QuestionSetId == questionSetId && a.StudentId == studentId.Value, ct);
        if (!isAssigned)
            throw new ForbiddenException("This question set has not been assigned to you by an administrator.");

        var set = await _db.QuestionSets.AsNoTracking()
            .Where(x => x.Id == questionSetId
                && x.Status == EntityStatus.Published
                && x.Subject.Status == EntityStatus.Published
                && x.Subject.Board.Status == EntityStatus.Published
                && x.Subject.ClassLevel.Status == EntityStatus.Published)
            .Include(x => x.Subject).ThenInclude(x => x.Board)
            .Include(x => x.Subject).ThenInclude(x => x.ClassLevel)
            .Include(x => x.Questions.Where(q => q.Status == EntityStatus.Published).OrderBy(q => q.DisplayOrder))
                .ThenInclude(x => x.SkillTag)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Published question set", questionSetId);

        var orderedQuestions = set.Questions.OrderBy(q => q.DisplayOrder).ToList();
        var (survey, elementNames) = CompileSurveyWithElementNames(set, orderedQuestions);
        var objectiveCount = orderedQuestions.Count(q => q.Type == QuestionType.MultipleChoice);
        var theoreticalCount = orderedQuestions.Count(q => q.Type == QuestionType.Theoretical);

        var questions = orderedQuestions.Select((x, idx) => new StudentSurveyQuestionDto(
            x.Id,
            x.SkillTagId,
            x.SkillTag.Code,
            x.SkillTag.Name,
            x.HintText,
            elementNames.TryGetValue(x.Id, out var name) ? name : $"q{idx + 1}",
            x.Type,
            x.PromptText,
            x.Points,
            x.DisplayOrder,
            x.ImageUrl,
            x.AudioUrl)).ToList();

        return new StudentSurveyDto(
            set.Id,
            set.Title,
            set.Description,
            set.TimeLimitMinutes,
            set.PassingThresholdPercent,
            set.AllowsFileUpload || theoreticalCount > 0,
            theoreticalCount > 0,
            objectiveCount,
            theoreticalCount,
            survey,
            questions,
            set.Subject.BoardId,
            set.Subject.Board.Code,
            set.Subject.Board.Name,
            set.Subject.ClassLevelId,
            set.Subject.ClassLevel.Name,
            set.Subject.ClassLevel.Grade,
            set.SubjectId,
            set.Subject.Code,
            set.Subject.Name);
    }

    public async Task<AttemptResultDto> SubmitAttemptAsync(SubmitStudentAttemptRequest request, CancellationToken ct)
    {
        if (request.StudentId == Guid.Empty)
            throw new ConflictException("A student ID is required.");
        if (request.Answers is null || request.Answers.Count == 0)
            throw new ConflictException("At least one answer is required.");

        var isAssigned = await _db.QuestionSetAssignments.AsNoTracking()
            .AnyAsync(a => a.QuestionSetId == request.QuestionSetId && a.StudentId == request.StudentId, ct);
        if (!isAssigned)
            throw new ForbiddenException("This question set has not been assigned to you by an administrator.");
        if (request.Answers.Any(x => x.QuestionId == Guid.Empty || x.TimeSpentMs < 0 || x.Answer.ValueKind == JsonValueKind.Undefined))
            throw new ConflictException("Each answer requires a question ID, a JSON answer, and a non-negative time.");
        if (request.Answers.Select(x => x.QuestionId).Distinct().Count() != request.Answers.Count)
            throw new ConflictException("A question can only be answered once per attempt.");

        var set = await _db.QuestionSets
            .Where(x => x.Id == request.QuestionSetId
                && x.Status == EntityStatus.Published
                && x.Subject.Status == EntityStatus.Published
                && x.Subject.Board.Status == EntityStatus.Published
                && x.Subject.ClassLevel.Status == EntityStatus.Published)
            .Include(x => x.Subject).ThenInclude(x => x.Board)
            .Include(x => x.Subject).ThenInclude(x => x.ClassLevel)
            .Include(x => x.Questions.Where(q => q.Status == EntityStatus.Published).OrderBy(q => q.DisplayOrder))
                .ThenInclude(x => x.SkillTag)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Published question set", request.QuestionSetId);

        var questionIds = set.Questions.Select(x => x.Id).ToHashSet();
        if (set.Questions.Count == 0)
            throw new InvalidOperationException($"Published question set '{set.Id}' contains no published questions.");
        if (request.Answers.Count != questionIds.Count || request.Answers.Any(x => !questionIds.Contains(x.QuestionId)))
            throw new ConflictException("Answers must contain exactly one response for every published question in the set.");

        var now = DateTimeOffset.UtcNow;
        var attempt = new StudentAttempt
        {
            StudentId = request.StudentId,
            StudentDisplayName = request.StudentDisplayName?.Trim(),
            QuestionSetId = set.Id,
            QuestionSet = set,
            StartedAt = now,
            CompletedAt = now,
            Status = EntityStatus.Published
        };
        var workflow = await _db.WorkflowGraphs.AsNoTracking()
            .Where(x => x.SubjectId == set.SubjectId
                && x.BoardId == set.Subject.BoardId
                && x.ClassLevelId == set.Subject.ClassLevelId
                && x.Status == EntityStatus.Published)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(ct);

        var result = _judgment.Judge(
            attempt.Id,
            request.StudentId,
            attempt.StudentDisplayName,
            now,
            set,
            set.Questions.OrderBy(x => x.DisplayOrder).ToList(),
            request.Answers,
            workflow?.NodesJson,
            workflow?.EdgesJson);

        attempt.ScorePercent = result.ScorePercent;
        attempt.IsPassed = result.TotalPoints > 0 ? result.IsPassed : null;
        attempt.RequiresManualReview = result.RequiresManualReview;
        attempt.PendingReviewCount = result.PendingReviewCount;

        _db.StudentAttempts.Add(attempt);
        foreach (var answer in result.Answers)
        {
            var submission = request.Answers.Single(x => x.QuestionId == answer.QuestionId);
            _db.StudentAnswers.Add(new StudentAnswer
            {
                StudentAttemptId = attempt.Id,
                StudentAttempt = attempt,
                QuestionId = answer.QuestionId,
                Question = set.Questions.Single(x => x.Id == answer.QuestionId),
                SelectedAnswer = submission.Answer.GetRawText(),
                IsCorrect = answer.IsCorrect,
                RequiresManualReview = answer.RequiresManualReview,
                TimeSpentMs = submission.TimeSpentMs,
                HintUsed = submission.HintUsed,
                Flag = answer.Flag,
                Status = EntityStatus.Published
            });
        }

        await _db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<AttemptResultDto> GetAttemptAsync(Guid attemptId, CancellationToken ct)
    {
        var attempt = await _db.StudentAttempts.AsNoTracking()
            .Include(x => x.QuestionSet).ThenInclude(x => x.Subject).ThenInclude(x => x.Board)
            .Include(x => x.QuestionSet).ThenInclude(x => x.Subject).ThenInclude(x => x.ClassLevel)
            .Include(x => x.Answers).ThenInclude(x => x.Question).ThenInclude(x => x.SkillTag)
            .Include(x => x.Attachments).ThenInclude(x => x.Question)
            .FirstOrDefaultAsync(x => x.Id == attemptId, ct)
            ?? throw new NotFoundException("Student attempt", attemptId);

        var orderedAnswers = attempt.Answers.OrderBy(a => a.Question.DisplayOrder).ToList();
        var objectiveAnswers = orderedAnswers.Where(a => !a.RequiresManualReview).ToList();
        var theoreticalCount = orderedAnswers.Count(a => a.RequiresManualReview);
        var earnedPoints = objectiveAnswers.Where(a => a.IsCorrect).Sum(a => a.Question.Points);
        var totalPoints = objectiveAnswers.Sum(a => a.Question.Points);
        var scorePercent = attempt.ScorePercent ?? (totalPoints == 0 ? 0m : Math.Round(earnedPoints * 100m / totalPoints, 2));

        var mastery = objectiveAnswers
            .GroupBy(a => a.Question.SkillTagId)
            .Select(group =>
            {
                var tag = group.First().Question.SkillTag;
                var correctCount = group.Count(a => a.IsCorrect);
                return new SkillMasteryDto(
                    tag.Id,
                    tag.Code,
                    tag.Name,
                    correctCount,
                    group.Count(),
                    group.Count() - correctCount,
                    Percentage(correctCount, group.Count()),
                    AverageTime(group.Select(a => a.TimeSpentMs)));
            })
            .OrderBy(x => x.SkillTagName)
            .ToList();

        var workflow = await _db.WorkflowGraphs.AsNoTracking()
            .Where(x => x.SubjectId == attempt.QuestionSet.SubjectId
                && x.BoardId == attempt.QuestionSet.Subject.BoardId
                && x.ClassLevelId == attempt.QuestionSet.Subject.ClassLevelId
                && x.Status == EntityStatus.Published)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(ct);

        var recommendation = totalPoints == 0
            ? null
            : LearningJudgmentService.ResolveWorkflowRecommendation(
                workflow?.NodesJson,
                workflow?.EdgesJson,
                scorePercent,
                mastery.Any(m => m.MissCount >= 2),
                attempt.QuestionSet.PassingThresholdPercent);

        var attachments = attempt.Attachments
            .OrderBy(a => a.CreatedAt)
            .Select(MapAttachment)
            .ToList();

        return new AttemptResultDto(
            attempt.Id,
            attempt.StudentId,
            attempt.StudentDisplayName,
            attempt.QuestionSetId,
            attempt.QuestionSet.Title,
            attempt.QuestionSet.Subject.Name,
            attempt.QuestionSet.Subject.ClassLevel.Name,
            attempt.QuestionSet.Subject.Board.Name,
            attempt.QuestionSet.AllowsFileUpload || theoreticalCount > 0,
            attempt.RequiresManualReview || theoreticalCount > 0,
            attempt.PendingReviewCount > 0 ? attempt.PendingReviewCount : theoreticalCount,
            objectiveAnswers.Count,
            theoreticalCount,
            scorePercent,
            attempt.IsPassed ?? false,
            earnedPoints,
            totalPoints,
            AverageTime(orderedAnswers.Select(a => a.TimeSpentMs)),
            attempt.CompletedAt ?? attempt.StartedAt,
            mastery,
            orderedAnswers.Select(a => new AttemptAnswerResultDto(
                a.QuestionId,
                a.Question.Type,
                a.IsCorrect,
                a.RequiresManualReview,
                a.TimeSpentMs,
                a.HintUsed,
                a.Flag,
                a.Question.PromptText,
                a.Question.ExplanationText,
                ParseJsonOrNull(a.SelectedAnswer),
                ParseJsonOrNull(a.Question.CorrectAnswerJson))).ToList(),
            attachments,
            recommendation?.NodeId,
            recommendation?.NodeId is null ? null : recommendation.ShouldAdvance ? "Next Set" : "Booster Set",
            recommendation?.QuestionSetId);
    }

    public async Task<IReadOnlyList<StudentAttemptSummaryDto>> GetStudentAttemptsAsync(Guid studentId, CancellationToken ct)
    {
        if (studentId == Guid.Empty)
            return [];

        var attempts = await _db.StudentAttempts.AsNoTracking()
            .Where(x => x.StudentId == studentId && x.CompletedAt != null)
            .Include(x => x.QuestionSet).ThenInclude(x => x.Subject).ThenInclude(x => x.Board)
            .Include(x => x.QuestionSet).ThenInclude(x => x.Subject).ThenInclude(x => x.ClassLevel)
            .Include(x => x.Attachments)
            .OrderByDescending(x => x.CompletedAt)
            .Take(50)
            .ToListAsync(ct);

        return attempts.Select(a => new StudentAttemptSummaryDto(
            a.Id,
            a.QuestionSetId,
            a.QuestionSet.Title,
            a.QuestionSet.Subject.Name,
            a.QuestionSet.Subject.ClassLevel.Name,
            a.QuestionSet.Subject.Board.Name,
            a.ScorePercent ?? 0m,
            a.IsPassed,
            a.RequiresManualReview,
            a.PendingReviewCount,
            a.Attachments.Count,
            a.CompletedAt ?? a.StartedAt)).ToList();
    }

    public async Task<AttemptAttachmentDto> UploadAttachmentAsync(
        Guid attemptId,
        Guid? questionId,
        Stream content,
        string originalFileName,
        string contentType,
        CancellationToken ct)
    {
        var attempt = await _db.StudentAttempts
            .Include(x => x.QuestionSet)
            .FirstOrDefaultAsync(x => x.Id == attemptId, ct)
            ?? throw new NotFoundException("Student attempt", attemptId);

        Question? question = null;
        if (questionId.HasValue && questionId.Value != Guid.Empty)
        {
            question = await _db.Questions.FirstOrDefaultAsync(
                q => q.Id == questionId.Value && q.QuestionSetId == attempt.QuestionSetId,
                ct) ?? throw new NotFoundException("Question in attempt's set", questionId.Value);
        }

        var safeName = Path.GetFileName(string.IsNullOrWhiteSpace(originalFileName) ? "answer-sheet" : originalFileName);
        var stored = await _storage.SaveAsync(content, safeName, contentType, ct);

        var attachment = new AttemptAttachment
        {
            StudentAttemptId = attempt.Id,
            StudentAttempt = attempt,
            QuestionId = question?.Id,
            Question = question,
            OriginalFileName = safeName,
            StoredFileName = stored.StoredFileName,
            ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType,
            FileSizeBytes = stored.FileSizeBytes,
            StoragePath = stored.StoragePath,
            Status = EntityStatus.Published
        };

        _db.AttemptAttachments.Add(attachment);
        await _db.SaveChangesAsync(ct);

        return MapAttachment(attachment);
    }

    public async Task<IReadOnlyList<AttemptAttachmentDto>> GetAttachmentsAsync(Guid attemptId, CancellationToken ct)
    {
        var exists = await _db.StudentAttempts.AsNoTracking().AnyAsync(x => x.Id == attemptId, ct);
        if (!exists) throw new NotFoundException("Student attempt", attemptId);

        var items = await _db.AttemptAttachments.AsNoTracking()
            .Where(x => x.StudentAttemptId == attemptId)
            .Include(x => x.Question)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(ct);

        return items.Select(MapAttachment).ToList();
    }

    public async Task<(Stream Stream, string ContentType, string FileName)> DownloadAttachmentAsync(
        Guid attemptId,
        Guid attachmentId,
        CancellationToken ct)
    {
        var attachment = await _db.AttemptAttachments.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == attachmentId && x.StudentAttemptId == attemptId, ct)
            ?? throw new NotFoundException("Attempt attachment", attachmentId);

        var stream = await _storage.OpenReadAsync(attachment.StoragePath, ct);
        return (stream, attachment.ContentType, attachment.OriginalFileName);
    }

    public async Task DeleteAttachmentAsync(Guid attemptId, Guid attachmentId, CancellationToken ct)
    {
        var attachment = await _db.AttemptAttachments
            .FirstOrDefaultAsync(x => x.Id == attachmentId && x.StudentAttemptId == attemptId, ct)
            ?? throw new NotFoundException("Attempt attachment", attachmentId);

        var storagePath = attachment.StoragePath;
        _db.AttemptAttachments.Remove(attachment);
        await _db.SaveChangesAsync(ct);
        await _storage.DeleteAsync(storagePath, ct);
    }

    public async Task<StudentAnalyticsSummaryDto> GetStudentSummaryAsync(Guid studentId, CancellationToken ct)
    {
        if (studentId == Guid.Empty)
            throw new NotFoundException("Student", studentId);

        var attempts = await _db.StudentAttempts.AsNoTracking()
            .Where(x => x.StudentId == studentId && x.CompletedAt != null)
            .Include(x => x.QuestionSet).ThenInclude(x => x.Subject)
            .Include(x => x.Answers).ThenInclude(x => x.Question).ThenInclude(x => x.SkillTag)
            .OrderBy(x => x.CompletedAt)
            .ToListAsync(ct);

        var answers = attempts.SelectMany(attempt => attempt.Answers
            .Where(answer => !answer.RequiresManualReview)
            .Select(answer => new
            {
                Attempt = attempt,
                Answer = answer,
                Question = answer.Question,
                SkillTag = answer.Question.SkillTag
            })).ToList();

        var subjectIds = attempts.Select(x => x.QuestionSet.SubjectId).Distinct().ToList();
        var groupedAnswers = answers.GroupBy(x => x.SkillTag.Id).ToDictionary(x => x.Key, x => x.ToList());
        var allSubjectSkillTags = subjectIds.Count == 0
            ? []
            : await _db.SkillTags.AsNoTracking()
                .Where(x => subjectIds.Contains(x.SubjectId))
                .Include(x => x.Subject)
                .OrderBy(x => x.Subject.DisplayOrder)
                .ThenBy(x => x.Name)
                .ToListAsync(ct);
        var skillTags = allSubjectSkillTags
            .Where(x => x.Status == EntityStatus.Published || groupedAnswers.ContainsKey(x.Id))
            .ToList();

        var matrix = skillTags.Select(skill =>
        {
            var skillAnswers = groupedAnswers.GetValueOrDefault(skill.Id) ?? [];
            var correctCount = skillAnswers.Count(x => x.Answer.IsCorrect);
            var count = skillAnswers.Count;
            return new StudentSkillSummaryDto(
                skill.SubjectId,
                skill.Subject.Name,
                skill.Id,
                skill.Code,
                skill.Name,
                correctCount,
                count,
                count - correctCount,
                Percentage(correctCount, count),
                AverageTime(skillAnswers.Select(x => x.Answer.TimeSpentMs)));
        }).ToList();

        var totalCount = answers.Count;
        var totalCorrect = answers.Count(x => x.Answer.IsCorrect);
        var worksheet = answers
            .Where(x => !x.Answer.IsCorrect)
            .OrderByDescending(x => x.Attempt.CompletedAt)
            .ThenBy(x => x.Question.DisplayOrder)
            .Select(x => new WorksheetQuestionDto(
                x.Attempt.QuestionSet.Subject.Name,
                x.SkillTag.Name,
                x.Question.PromptText,
                ParseJsonOrNull(x.Question.CorrectAnswerJson),
                x.Question.ExplanationText,
                x.Question.HintText))
            .ToList();

        return new StudentAnalyticsSummaryDto(
            studentId,
            DateTimeOffset.UtcNow,
            attempts.Count,
            Percentage(totalCorrect, totalCount),
            matrix,
            matrix.Where(x => x.QuestionCount > 0 && x.AccuracyPercent >= 80m).ToList(),
            matrix.Where(x => x.QuestionCount > 0 && x.AccuracyPercent < 60m).ToList(),
            worksheet);
    }

    private static (JsonElement Survey, Dictionary<Guid, string> ElementNames) CompileSurveyWithElementNames(
        QuestionSet set,
        IReadOnlyList<Question> orderedQuestions)
    {
        var elementNames = new Dictionary<Guid, string>();

        if (!string.IsNullOrWhiteSpace(set.SurveyJsSchemaJson))
        {
            var parsed = ParseJson(set.SurveyJsSchemaJson);
            var extractedNames = ExtractSurveyElementNames(parsed);
            for (var i = 0; i < orderedQuestions.Count; i++)
            {
                elementNames[orderedQuestions[i].Id] = i < extractedNames.Count
                    ? extractedNames[i]
                    : $"q{i + 1}";
            }
            return (parsed, elementNames);
        }

        var elements = new List<JsonElement>();
        for (var i = 0; i < orderedQuestions.Count; i++)
        {
            var question = orderedQuestions[i];
            var element = ParseJson(question.SurveyJsQuestionJson);
            var name = element.ValueKind == JsonValueKind.Object
                && element.TryGetProperty("name", out var nameProp)
                && nameProp.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(nameProp.GetString())
                    ? nameProp.GetString()!
                    : $"q{i + 1}";
            elementNames[question.Id] = name;
            elements.Add(element);
        }

        var survey = JsonSerializer.SerializeToElement(new
        {
            title = set.Title,
            description = set.Description,
            showProgressBar = "top",
            pages = new[] { new { name = "page1", elements } }
        }, JsonOptions);

        return (survey, elementNames);
    }

    private static List<string> ExtractSurveyElementNames(JsonElement survey)
    {
        var names = new List<string>();
        if (survey.ValueKind != JsonValueKind.Object) return names;

        if (survey.TryGetProperty("pages", out var pages) && pages.ValueKind == JsonValueKind.Array)
        {
            foreach (var page in pages.EnumerateArray())
            {
                if (page.TryGetProperty("elements", out var pageElements) && pageElements.ValueKind == JsonValueKind.Array)
                    CollectElementNames(pageElements, names);
            }
        }
        else if (survey.TryGetProperty("elements", out var elements) && elements.ValueKind == JsonValueKind.Array)
        {
            CollectElementNames(elements, names);
        }

        return names;
    }

    private static void CollectElementNames(JsonElement elements, List<string> names)
    {
        foreach (var el in elements.EnumerateArray())
        {
            if (el.ValueKind == JsonValueKind.Object && el.TryGetProperty("name", out var nameProp) && nameProp.ValueKind == JsonValueKind.String)
            {
                var name = nameProp.GetString();
                if (!string.IsNullOrWhiteSpace(name)) names.Add(name);
            }
        }
    }

    private static AttemptAttachmentDto MapAttachment(AttemptAttachment a) => new(
        a.Id,
        a.StudentAttemptId,
        a.QuestionId,
        a.Question?.PromptText,
        a.OriginalFileName,
        a.ContentType,
        a.FileSizeBytes,
        a.CreatedAt,
        $"/api/student/attempts/{a.StudentAttemptId}/attachments/{a.Id}/download");

    private static JsonElement ParseJson(string value)
    {
        using var document = JsonDocument.Parse(value);
        return document.RootElement.Clone();
    }

    private static JsonElement ParseJsonOrNull(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            using var nullDoc = JsonDocument.Parse("null");
            return nullDoc.RootElement.Clone();
        }
        using var document = JsonDocument.Parse(value);
        return document.RootElement.Clone();
    }

    private static decimal Percentage(int count, int total) =>
        total == 0 ? 0m : Math.Round(count * 100m / total, 2);

    private static int AverageTime(IEnumerable<int> times)
    {
        var values = times.ToList();
        return values.Count == 0
            ? 0
            : (int)Math.Round(values.Average(), MidpointRounding.AwayFromZero);
    }
}
