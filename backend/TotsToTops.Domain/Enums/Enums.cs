namespace TotsToTops.Domain.Enums;

public enum EntityStatus
{
    Draft = 0,
    Published = 1,
    Archived = 2
}

public enum QuestionSetType
{
    Main = 0,
    Booster = 1
}

public enum DifficultyLevel
{
    Easy = 0,
    Medium = 1,
    Hard = 2
}

/// <summary>Per-answer behavioural flag computed when an attempt is scored.</summary>
public enum AnswerFlag
{
    Normal = 0,
    LikelyGuessed = 1,
    NeedsConceptualHelp = 2
}

/// <summary>Question authoring and grading mode.</summary>
public enum QuestionType
{
    MultipleChoice = 0,
    Theoretical = 1
}

/// <summary>Student demographic gender selection captured during first-login onboarding.</summary>
public enum Gender
{
    Unspecified = 0,
    Male = 1,
    Female = 2,
    Other = 3,
    PreferNotToSay = 4
}
