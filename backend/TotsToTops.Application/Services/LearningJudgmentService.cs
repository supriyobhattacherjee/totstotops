namespace TotsToTops.Application.Services;

using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using TotsToTops.Application.Dtos;
using TotsToTops.Domain.Entities;
using TotsToTops.Domain.Enums;

public sealed class LearningJudgmentService
{
    private static readonly Regex ScoreCondition = new(
        @"^\s*score\s*(>=|<=|>|<|==|=)\s*(\d+(?:\.\d+)?|threshold)\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public AttemptResultDto Judge(
        Guid attemptId,
        Guid studentId,
        string? studentDisplayName,
        DateTimeOffset completedAt,
        QuestionSet questionSet,
        IReadOnlyList<Question> questions,
        IReadOnlyList<StudentAnswerSubmissionDto> submissions,
        string? workflowNodesJson,
        string? workflowEdgesJson)
    {
        var submissionsByQuestion = submissions.ToDictionary(x => x.QuestionId);
        var questionResults = questions
            .OrderBy(x => x.DisplayOrder)
            .Select(question =>
            {
                var submission = submissionsByQuestion[question.Id];
                var correctRaw = string.IsNullOrWhiteSpace(question.CorrectAnswerJson) ? "null" : question.CorrectAnswerJson;
                using var correctDocument = JsonDocument.Parse(correctRaw);

                if (question.Type == QuestionType.Theoretical)
                {
                    return new JudgedQuestion(
                        question,
                        submission,
                        IsCorrect: false,
                        RequiresManualReview: true,
                        Flag: AnswerFlag.Normal,
                        correctDocument.RootElement.Clone());
                }

                var isCorrect = JsonValuesEqual(correctDocument.RootElement, submission.Answer);
                var flag = !isCorrect && submission.TimeSpentMs < 2_000
                    ? AnswerFlag.LikelyGuessed
                    : submission.TimeSpentMs > 45_000
                        ? AnswerFlag.NeedsConceptualHelp
                        : AnswerFlag.Normal;

                return new JudgedQuestion(
                    question,
                    submission,
                    isCorrect,
                    RequiresManualReview: false,
                    flag,
                    correctDocument.RootElement.Clone());
            })
            .ToList();

        var objectiveResults = questionResults.Where(x => !x.RequiresManualReview).ToList();
        var pendingReviewCount = questionResults.Count(x => x.RequiresManualReview);
        var requiresManualReview = pendingReviewCount > 0;

        var totalPoints = objectiveResults.Sum(x => x.Question.Points);
        var earnedPoints = objectiveResults.Where(x => x.IsCorrect).Sum(x => x.Question.Points);
        var scorePercent = totalPoints == 0 ? 0m : Math.Round(earnedPoints * 100m / totalPoints, 2);
        var isPassed = totalPoints > 0 && scorePercent >= questionSet.PassingThresholdPercent;

        var mastery = objectiveResults
            .GroupBy(x => x.Question.SkillTagId)
            .Select(group =>
            {
                var first = group.First().Question.SkillTag;
                var correctCount = group.Count(x => x.IsCorrect);
                return new SkillMasteryDto(
                    first.Id,
                    first.Code,
                    first.Name,
                    correctCount,
                    group.Count(),
                    group.Count() - correctCount,
                    Percentage(correctCount, group.Count()),
                    (int)Math.Round(group.Average(x => x.Submission.TimeSpentMs), MidpointRounding.AwayFromZero));
            })
            .OrderBy(x => x.SkillTagName)
            .ToList();

        var hasRepeatedSkillMisses = mastery.Any(x => x.MissCount >= 2);
        var workflowRecommendation = workflowNodesJson is null || workflowEdgesJson is null || totalPoints == 0
            ? null
            : ResolveNextNode(
                workflowNodesJson,
                workflowEdgesJson,
                scorePercent,
                hasRepeatedSkillMisses,
                questionSet.PassingThresholdPercent);

        return new AttemptResultDto(
            attemptId,
            studentId,
            studentDisplayName,
            questionSet.Id,
            questionSet.Title,
            questionSet.Subject.Name,
            questionSet.Subject.ClassLevel.Name,
            questionSet.Subject.Board.Name,
            questionSet.AllowsFileUpload || requiresManualReview,
            requiresManualReview,
            pendingReviewCount,
            objectiveResults.Count,
            pendingReviewCount,
            scorePercent,
            isPassed,
            earnedPoints,
            totalPoints,
            questionResults.Count == 0
                ? 0
                : (int)Math.Round(questionResults.Average(x => x.Submission.TimeSpentMs), MidpointRounding.AwayFromZero),
            completedAt,
            mastery,
            questionResults.Select(x => new AttemptAnswerResultDto(
                x.Question.Id,
                x.Question.Type,
                x.IsCorrect,
                x.RequiresManualReview,
                x.Submission.TimeSpentMs,
                x.Submission.HintUsed,
                x.Flag,
                x.Question.PromptText,
                x.Question.ExplanationText,
                x.Submission.Answer.Clone(),
                x.CorrectAnswer)).ToList(),
            [],
            workflowRecommendation?.NodeId,
            workflowRecommendation?.NodeId is null
                ? null
                : workflowRecommendation.ShouldAdvance ? "Next Set" : "Booster Set",
            workflowRecommendation?.QuestionSetId);
    }

    internal static WorkflowRecommendation? ResolveWorkflowRecommendation(
        string? nodesJson,
        string? edgesJson,
        decimal scorePercent,
        bool hasRepeatedSkillMisses,
        int setThreshold)
    {
        if (string.IsNullOrWhiteSpace(nodesJson) || string.IsNullOrWhiteSpace(edgesJson))
            return null;
        return ResolveNextNode(nodesJson, edgesJson, scorePercent, hasRepeatedSkillMisses, setThreshold);
    }

    private static WorkflowRecommendation ResolveNextNode(
        string nodesJson,
        string edgesJson,
        decimal scorePercent,
        bool hasRepeatedSkillMisses,
        int setThreshold)
    {
        using var nodesDocument = JsonDocument.Parse(nodesJson);
        using var edgesDocument = JsonDocument.Parse(edgesJson);
        var nodes = nodesDocument.RootElement;
        var edges = edgesDocument.RootElement;
        if (nodes.ValueKind != JsonValueKind.Array || edges.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException("The published workflow graph must contain node and edge arrays.");

        var nodeList = nodes.EnumerateArray().ToList();
        var nodesById = nodeList
            .Where(x => TryGetString(x, "id", out _))
            .ToDictionary(x => GetString(x, "id"), StringComparer.Ordinal);
        var decision = nodeList.FirstOrDefault(IsDecisionNode);
        if (decision.ValueKind == JsonValueKind.Undefined)
            throw new InvalidOperationException("The published workflow graph has no decision node.");

        var decisionId = GetString(decision, "id");
        var data = GetProperty(decision, "data");
        var threshold = TryGetNumber(data, "thresholdPercent", out var graphThreshold)
            ? graphThreshold
            : setThreshold;
        var shouldAdvance = scorePercent >= threshold && !hasRepeatedSkillMisses;
        var directNodeId = GetString(data, shouldAdvance ? "nextNodeId" : "remedialNodeId");
        if (string.IsNullOrWhiteSpace(directNodeId))
            directNodeId = GetString(decision, shouldAdvance ? "nextNodeId" : "remedialNodeId");
        if (!string.IsNullOrWhiteSpace(directNodeId))
            return new WorkflowRecommendation(directNodeId, shouldAdvance, ExtractQuestionSetId(directNodeId, nodesById));

        var outgoing = edges.EnumerateArray()
            .Where(x => string.Equals(GetString(x, "source"), decisionId, StringComparison.Ordinal))
            .ToList();
        var matching = default(JsonElement);
        if (shouldAdvance)
        {
            matching = outgoing.FirstOrDefault(x => IsScoreConditionMatch(x, scorePercent, threshold, true));
            if (matching.ValueKind == JsonValueKind.Undefined)
                matching = outgoing.FirstOrDefault(x => IsPositiveBranch(x, nodesById));
        }
        else
        {
            matching = outgoing.FirstOrDefault(x => TargetsRemediation(x, nodesById));
            if (matching.ValueKind == JsonValueKind.Undefined)
                matching = outgoing.FirstOrDefault(x => IsScoreConditionMatch(x, scorePercent, threshold, false));
        }

        if (matching.ValueKind == JsonValueKind.Undefined)
            throw new InvalidOperationException("The published workflow graph has no matching next or remedial branch.");

        var targetId = GetString(matching, "target");
        return new WorkflowRecommendation(
            string.IsNullOrWhiteSpace(targetId) ? null : targetId,
            shouldAdvance,
            ExtractQuestionSetId(targetId, nodesById));
    }

    private static Guid? ExtractQuestionSetId(string? nodeId, IReadOnlyDictionary<string, JsonElement> nodesById)
    {
        if (string.IsNullOrWhiteSpace(nodeId) || !nodesById.TryGetValue(nodeId, out var node))
            return null;
        var raw = GetString(GetProperty(node, "data"), "questionSetId");
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    private static bool IsDecisionNode(JsonElement node)
    {
        var data = GetProperty(node, "data");
        return string.Equals(GetString(data, "kind"), "decision", StringComparison.OrdinalIgnoreCase)
            || GetProperty(data, "thresholdPercent").ValueKind != JsonValueKind.Undefined;
    }

    private static bool IsScoreConditionMatch(JsonElement edge, decimal score, decimal threshold, bool expectPassingCondition)
    {
        var data = GetProperty(edge, "data");
        var condition = GetString(data, "condition");
        if (string.IsNullOrWhiteSpace(condition))
            return false;

        var match = ScoreCondition.Match(condition);
        if (!match.Success)
            return false;

        var operatorText = match.Groups[1].Value;
        var thresholdText = match.Groups[2].Value;
        var conditionThreshold = string.Equals(thresholdText, "threshold", StringComparison.OrdinalIgnoreCase)
            ? threshold
            : decimal.Parse(thresholdText, CultureInfo.InvariantCulture);
        var conditionIsTrue = operatorText switch
        {
            ">=" => score >= conditionThreshold,
            "<=" => score <= conditionThreshold,
            ">" => score > conditionThreshold,
            "<" => score < conditionThreshold,
            "==" or "=" => score == conditionThreshold,
            _ => false
        };
        var branchIsPassing = operatorText is ">=" or ">" or "==" or "="
            ? conditionThreshold <= threshold
            : operatorText is "<" or "<="
                ? conditionThreshold >= threshold
                : false;
        return conditionIsTrue && branchIsPassing == expectPassingCondition;
    }

    private static bool IsPositiveBranch(JsonElement edge, IReadOnlyDictionary<string, JsonElement> nodesById)
    {
        var label = GetString(GetProperty(edge, "data"), "label");
        if (ContainsAny(label, "pass", "next", "complete"))
            return true;
        var target = GetString(edge, "target");
        return nodesById.TryGetValue(target, out var node) && !IsRemediationNode(node);
    }

    private static bool TargetsRemediation(JsonElement edge, IReadOnlyDictionary<string, JsonElement> nodesById)
    {
        var label = GetString(GetProperty(edge, "data"), "label");
        if (ContainsAny(label, "booster", "remedial", "needs help"))
            return true;
        var target = GetString(edge, "target");
        return nodesById.TryGetValue(target, out var node) && IsRemediationNode(node);
    }

    private static bool IsRemediationNode(JsonElement node)
    {
        var data = GetProperty(node, "data");
        return ContainsAny(GetString(data, "questionSetType"), "booster", "remedial")
            || ContainsAny(GetString(data, "kind"), "booster", "remedial");
    }

    private static bool ContainsAny(string? value, params string[] fragments) =>
        value is not null && fragments.Any(fragment => value.Contains(fragment, StringComparison.OrdinalIgnoreCase));

    private static bool JsonValuesEqual(JsonElement left, JsonElement right)
    {
        if (left.ValueKind != right.ValueKind)
            return left.ValueKind == JsonValueKind.Number
                && right.ValueKind == JsonValueKind.Number
                && left.GetDecimal() == right.GetDecimal();

        return left.ValueKind switch
        {
            JsonValueKind.Object => ObjectsEqual(left, right),
            JsonValueKind.Array => ArraysEqual(left, right),
            JsonValueKind.String => left.GetString() == right.GetString(),
            JsonValueKind.Number => left.GetDecimal() == right.GetDecimal(),
            JsonValueKind.True or JsonValueKind.False => left.GetBoolean() == right.GetBoolean(),
            JsonValueKind.Null => true,
            _ => false
        };
    }

    private static bool ObjectsEqual(JsonElement left, JsonElement right)
    {
        var leftProperties = left.EnumerateObject().ToDictionary(x => x.Name, x => x.Value, StringComparer.Ordinal);
        var rightProperties = right.EnumerateObject().ToDictionary(x => x.Name, x => x.Value, StringComparer.Ordinal);
        return leftProperties.Count == rightProperties.Count
            && leftProperties.All(x => rightProperties.TryGetValue(x.Key, out var value) && JsonValuesEqual(x.Value, value));
    }

    private static bool ArraysEqual(JsonElement left, JsonElement right)
    {
        var leftItems = left.EnumerateArray().ToList();
        var rightItems = right.EnumerateArray().ToList();
        return leftItems.Count == rightItems.Count
            && leftItems.Zip(rightItems).All(pair => JsonValuesEqual(pair.First, pair.Second));
    }

    private static JsonElement GetProperty(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value)
            ? value
            : default;

    private static string GetString(JsonElement element, string name)
    {
        var value = GetProperty(element, name);
        return value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : string.Empty;
    }

    private static bool TryGetString(JsonElement element, string name, out string value)
    {
        var property = GetProperty(element, name);
        value = property.ValueKind == JsonValueKind.String ? property.GetString() ?? string.Empty : string.Empty;
        return !string.IsNullOrWhiteSpace(value);
    }

    private static bool TryGetNumber(JsonElement element, string name, out decimal value)
    {
        var property = GetProperty(element, name);
        return property.ValueKind == JsonValueKind.Number && property.TryGetDecimal(out value)
            ? true
            : SetZero(out value);
    }

    private static bool SetZero(out decimal value)
    {
        value = 0;
        return false;
    }

    private static decimal Percentage(int count, int total) =>
        total == 0 ? 0m : Math.Round(count * 100m / total, 2);

    internal sealed record WorkflowRecommendation(string? NodeId, bool ShouldAdvance, Guid? QuestionSetId);

    private sealed record JudgedQuestion(
        Question Question,
        StudentAnswerSubmissionDto Submission,
        bool IsCorrect,
        bool RequiresManualReview,
        AnswerFlag Flag,
        JsonElement CorrectAnswer);
}
