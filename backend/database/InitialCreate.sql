IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE TABLE [Boards] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(16) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Description] nvarchar(500) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [Status] int NOT NULL,
        CONSTRAINT [PK_Boards] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE TABLE [ClassLevels] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(50) NOT NULL,
        [Grade] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [Status] int NOT NULL,
        CONSTRAINT [PK_ClassLevels] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE TABLE [Subjects] (
        [Id] uniqueidentifier NOT NULL,
        [BoardId] uniqueidentifier NOT NULL,
        [ClassLevelId] uniqueidentifier NOT NULL,
        [Code] nvarchar(32) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Description] nvarchar(500) NULL,
        [DisplayOrder] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [Status] int NOT NULL,
        CONSTRAINT [PK_Subjects] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Subjects_Boards_BoardId] FOREIGN KEY ([BoardId]) REFERENCES [Boards] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Subjects_ClassLevels_ClassLevelId] FOREIGN KEY ([ClassLevelId]) REFERENCES [ClassLevels] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE TABLE [QuestionSets] (
        [Id] uniqueidentifier NOT NULL,
        [SubjectId] uniqueidentifier NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [Difficulty] int NOT NULL,
        [Type] int NOT NULL,
        [SurveyJsSchemaJson] nvarchar(max) NULL,
        [TimeLimitMinutes] int NULL,
        [PassingThresholdPercent] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [Status] int NOT NULL,
        CONSTRAINT [PK_QuestionSets] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_QuestionSets_PassingThreshold] CHECK ([PassingThresholdPercent] BETWEEN 0 AND 100),
        CONSTRAINT [FK_QuestionSets_Subjects_SubjectId] FOREIGN KEY ([SubjectId]) REFERENCES [Subjects] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE TABLE [SkillTags] (
        [Id] uniqueidentifier NOT NULL,
        [SubjectId] uniqueidentifier NOT NULL,
        [Code] nvarchar(100) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Description] nvarchar(500) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [Status] int NOT NULL,
        CONSTRAINT [PK_SkillTags] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SkillTags_Subjects_SubjectId] FOREIGN KEY ([SubjectId]) REFERENCES [Subjects] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE TABLE [WorkflowGraphs] (
        [Id] uniqueidentifier NOT NULL,
        [BoardId] uniqueidentifier NOT NULL,
        [ClassLevelId] uniqueidentifier NOT NULL,
        [SubjectId] uniqueidentifier NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [NodesJson] nvarchar(max) NOT NULL,
        [EdgesJson] nvarchar(max) NOT NULL,
        [Version] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [Status] int NOT NULL,
        CONSTRAINT [PK_WorkflowGraphs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WorkflowGraphs_Boards_BoardId] FOREIGN KEY ([BoardId]) REFERENCES [Boards] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_WorkflowGraphs_ClassLevels_ClassLevelId] FOREIGN KEY ([ClassLevelId]) REFERENCES [ClassLevels] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_WorkflowGraphs_Subjects_SubjectId] FOREIGN KEY ([SubjectId]) REFERENCES [Subjects] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE TABLE [StudentAttempts] (
        [Id] uniqueidentifier NOT NULL,
        [StudentId] uniqueidentifier NOT NULL,
        [StudentDisplayName] nvarchar(150) NULL,
        [QuestionSetId] uniqueidentifier NOT NULL,
        [StartedAt] datetimeoffset NOT NULL,
        [CompletedAt] datetimeoffset NULL,
        [ScorePercent] decimal(5,2) NULL,
        [IsPassed] bit NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [Status] int NOT NULL,
        CONSTRAINT [PK_StudentAttempts] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StudentAttempts_Score] CHECK ([ScorePercent] IS NULL OR ([ScorePercent] BETWEEN 0 AND 100)),
        CONSTRAINT [FK_StudentAttempts_QuestionSets_QuestionSetId] FOREIGN KEY ([QuestionSetId]) REFERENCES [QuestionSets] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE TABLE [Questions] (
        [Id] uniqueidentifier NOT NULL,
        [QuestionSetId] uniqueidentifier NOT NULL,
        [SkillTagId] uniqueidentifier NOT NULL,
        [PromptText] nvarchar(2000) NOT NULL,
        [ImageUrl] nvarchar(1000) NULL,
        [AudioUrl] nvarchar(1000) NULL,
        [SurveyJsQuestionJson] nvarchar(max) NOT NULL,
        [HintText] nvarchar(1000) NULL,
        [ExplanationText] nvarchar(2000) NULL,
        [OptionsJson] nvarchar(max) NOT NULL,
        [CorrectAnswerJson] nvarchar(max) NOT NULL,
        [Difficulty] int NOT NULL,
        [DisplayOrder] int NOT NULL,
        [Points] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [Status] int NOT NULL,
        CONSTRAINT [PK_Questions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Questions_QuestionSets_QuestionSetId] FOREIGN KEY ([QuestionSetId]) REFERENCES [QuestionSets] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Questions_SkillTags_SkillTagId] FOREIGN KEY ([SkillTagId]) REFERENCES [SkillTags] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE TABLE [StudentAnswers] (
        [Id] uniqueidentifier NOT NULL,
        [StudentAttemptId] uniqueidentifier NOT NULL,
        [QuestionId] uniqueidentifier NOT NULL,
        [SelectedAnswer] nvarchar(max) NULL,
        [IsCorrect] bit NOT NULL,
        [TimeSpentMs] int NOT NULL,
        [HintUsed] bit NOT NULL,
        [Flag] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [Status] int NOT NULL,
        CONSTRAINT [PK_StudentAnswers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StudentAnswers_Questions_QuestionId] FOREIGN KEY ([QuestionId]) REFERENCES [Questions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StudentAnswers_StudentAttempts_StudentAttemptId] FOREIGN KEY ([StudentAttemptId]) REFERENCES [StudentAttempts] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Boards_Code] ON [Boards] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Boards_Status] ON [Boards] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClassLevels_Grade] ON [ClassLevels] ([Grade]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClassLevels_Name] ON [ClassLevels] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ClassLevels_Status] ON [ClassLevels] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Questions_QuestionSetId_DisplayOrder] ON [Questions] ([QuestionSetId], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Questions_SkillTagId] ON [Questions] ([SkillTagId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Questions_Status] ON [Questions] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_QuestionSets_Status] ON [QuestionSets] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_QuestionSets_SubjectId_Type_Difficulty] ON [QuestionSets] ([SubjectId], [Type], [Difficulty]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SkillTags_Status] ON [SkillTags] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SkillTags_SubjectId_Code] ON [SkillTags] ([SubjectId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StudentAnswers_QuestionId] ON [StudentAnswers] ([QuestionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StudentAnswers_Status] ON [StudentAnswers] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_StudentAnswers_StudentAttemptId_QuestionId] ON [StudentAnswers] ([StudentAttemptId], [QuestionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StudentAttempts_QuestionSetId] ON [StudentAttempts] ([QuestionSetId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StudentAttempts_Status] ON [StudentAttempts] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StudentAttempts_StudentId_StartedAt] ON [StudentAttempts] ([StudentId], [StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Subjects_BoardId_ClassLevelId_Code] ON [Subjects] ([BoardId], [ClassLevelId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Subjects_ClassLevelId] ON [Subjects] ([ClassLevelId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Subjects_Status] ON [Subjects] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_WorkflowGraphs_BoardId_ClassLevelId_SubjectId] ON [WorkflowGraphs] ([BoardId], [ClassLevelId], [SubjectId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_WorkflowGraphs_ClassLevelId] ON [WorkflowGraphs] ([ClassLevelId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_WorkflowGraphs_Status] ON [WorkflowGraphs] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_WorkflowGraphs_SubjectId] ON [WorkflowGraphs] ([SubjectId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228155758_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261228155758_InitialCreate', N'9.0.6');
END;

COMMIT;
GO

