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
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [Demo] bit NOT NULL,
        [Suspended] bit NOT NULL,
        [Created] datetime2 NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [Catalog] (
        [Id] int NOT NULL IDENTITY,
        [Kind] nvarchar(30) NOT NULL,
        [Name] nvarchar(110) NOT NULL,
        [ParentId] int NULL,
        [Enabled] bit NOT NULL,
        [Details] nvarchar(max) NOT NULL,
        [Created] datetime2 NOT NULL,
        CONSTRAINT [PK_Catalog] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Catalog_Catalog_ParentId] FOREIGN KEY ([ParentId]) REFERENCES [Catalog] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [Logs] (
        [Id] int NOT NULL IDENTITY,
        [Actor] nvarchar(max) NOT NULL,
        [Action] nvarchar(max) NOT NULL,
        [Created] datetime2 NOT NULL,
        CONSTRAINT [PK_Logs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [Usage] (
        [Id] int NOT NULL IDENTITY,
        [Hash] nvarchar(90) NOT NULL,
        [Task] nvarchar(max) NOT NULL,
        [Model] nvarchar(max) NOT NULL,
        [Result] nvarchar(max) NOT NULL,
        [Tokens] int NOT NULL,
        [Cost] float NOT NULL,
        [Success] bit NOT NULL,
        [Created] datetime2 NOT NULL,
        CONSTRAINT [PK_Usage] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [Notifications] (
        [Id] int NOT NULL IDENTITY,
        [Title] nvarchar(max) NOT NULL,
        [Route] nvarchar(max) NOT NULL,
        [Seen] bit NOT NULL,
        [Created] datetime2 NOT NULL,
        [MemberId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Notifications_AspNetUsers_MemberId] FOREIGN KEY ([MemberId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [Awards] (
        [Id] int NOT NULL IDENTITY,
        [BadgeId] int NOT NULL,
        [Created] datetime2 NOT NULL,
        [MemberId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_Awards] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Awards_AspNetUsers_MemberId] FOREIGN KEY ([MemberId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Awards_Catalog_BadgeId] FOREIGN KEY ([BadgeId]) REFERENCES [Catalog] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [Bookmarks] (
        [Id] int NOT NULL IDENTITY,
        [EntryId] int NOT NULL,
        [Created] datetime2 NOT NULL,
        [MemberId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_Bookmarks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Bookmarks_AspNetUsers_MemberId] FOREIGN KEY ([MemberId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Bookmarks_Catalog_EntryId] FOREIGN KEY ([EntryId]) REFERENCES [Catalog] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [Claims] (
        [Id] int NOT NULL IDENTITY,
        [SkillId] int NOT NULL,
        [Level] int NOT NULL,
        [Created] datetime2 NOT NULL,
        [MemberId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_Claims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Claims_AspNetUsers_MemberId] FOREIGN KEY ([MemberId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Claims_Catalog_SkillId] FOREIGN KEY ([SkillId]) REFERENCES [Catalog] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [Goals] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] int NOT NULL,
        [LevelId] int NOT NULL,
        [Location] nvarchar(max) NOT NULL,
        [Days] int NOT NULL,
        [Minutes] int NOT NULL,
        [Active] bit NOT NULL,
        [Created] datetime2 NOT NULL,
        [MemberId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_Goals] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Goals_AspNetUsers_MemberId] FOREIGN KEY ([MemberId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Goals_Catalog_LevelId] FOREIGN KEY ([LevelId]) REFERENCES [Catalog] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Goals_Catalog_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Catalog] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [Profiles] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(90) NOT NULL,
        [Picture] nvarchar(max) NOT NULL,
        [Age] int NULL,
        [Country] nvarchar(max) NOT NULL,
        [Location] nvarchar(max) NOT NULL,
        [Language] nvarchar(max) NOT NULL,
        [Employment] nvarchar(max) NOT NULL,
        [IndustryId] int NOT NULL,
        [ProfessionId] int NOT NULL,
        [CurrentRoleId] int NOT NULL,
        [Years] float NOT NULL,
        [Relevant] float NOT NULL,
        [Education] nvarchar(max) NOT NULL,
        [Responsibilities] nvarchar(max) NOT NULL,
        [Projects] nvarchar(max) NOT NULL,
        [Public] bit NOT NULL,
        [Alias] nvarchar(max) NOT NULL,
        [Consent] bit NOT NULL,
        [Reminders] bit NOT NULL,
        [Created] datetime2 NOT NULL,
        [MemberId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_Profiles] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Profiles_AspNetUsers_MemberId] FOREIGN KEY ([MemberId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Profiles_Catalog_CurrentRoleId] FOREIGN KEY ([CurrentRoleId]) REFERENCES [Catalog] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Profiles_Catalog_IndustryId] FOREIGN KEY ([IndustryId]) REFERENCES [Catalog] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Profiles_Catalog_ProfessionId] FOREIGN KEY ([ProfessionId]) REFERENCES [Catalog] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [Questions] (
        [Id] int NOT NULL IDENTITY,
        [SkillId] int NOT NULL,
        [Format] nvarchar(max) NOT NULL,
        [Prompt] nvarchar(max) NOT NULL,
        [Answer] nvarchar(max) NOT NULL,
        [Options] nvarchar(max) NOT NULL,
        [Explanation] nvarchar(max) NOT NULL,
        [Source] nvarchar(max) NOT NULL,
        [Difficulty] nvarchar(max) NOT NULL,
        [Tests] nvarchar(max) NOT NULL,
        [Enabled] bit NOT NULL,
        [Version] int NOT NULL,
        [Created] datetime2 NOT NULL,
        CONSTRAINT [PK_Questions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Questions_Catalog_SkillId] FOREIGN KEY ([SkillId]) REFERENCES [Catalog] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [MarketHistory] (
        [Id] int NOT NULL IDENTITY,
        [GoalId] int NOT NULL,
        [Source] nvarchar(max) NOT NULL,
        [References] nvarchar(max) NOT NULL,
        [Created] datetime2 NOT NULL,
        CONSTRAINT [PK_MarketHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MarketHistory_Goals_GoalId] FOREIGN KEY ([GoalId]) REFERENCES [Goals] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [Roadmap] (
        [Id] int NOT NULL IDENTITY,
        [GoalId] int NOT NULL,
        [Cycle] int NOT NULL,
        [Day] int NOT NULL,
        [SkillId] int NOT NULL,
        [Title] nvarchar(max) NOT NULL,
        [Kind] nvarchar(max) NOT NULL,
        [Minutes] int NOT NULL,
        [Done] datetime2 NULL,
        [Created] datetime2 NOT NULL,
        CONSTRAINT [PK_Roadmap] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Roadmap_Catalog_SkillId] FOREIGN KEY ([SkillId]) REFERENCES [Catalog] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Roadmap_Goals_GoalId] FOREIGN KEY ([GoalId]) REFERENCES [Goals] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [Sessions] (
        [Id] int NOT NULL IDENTITY,
        [GoalId] int NOT NULL,
        [Mode] nvarchar(80) NOT NULL,
        [Period] nvarchar(80) NULL,
        [ActivityId] int NULL,
        [Limit] int NOT NULL,
        [Submitted] datetime2 NULL,
        [Seconds] int NOT NULL,
        [Accuracy] int NOT NULL,
        [Practical] int NOT NULL,
        [Readiness] int NOT NULL,
        [Xp] int NOT NULL,
        [Breakdown] nvarchar(max) NOT NULL,
        [Version] rowversion NULL,
        [Created] datetime2 NOT NULL,
        [MemberId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_Sessions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Sessions_AspNetUsers_MemberId] FOREIGN KEY ([MemberId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Sessions_Goals_GoalId] FOREIGN KEY ([GoalId]) REFERENCES [Goals] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [Reports] (
        [Id] int NOT NULL IDENTITY,
        [ItemId] int NOT NULL,
        [Note] nvarchar(max) NOT NULL,
        [Closed] bit NOT NULL,
        [Created] datetime2 NOT NULL,
        [MemberId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_Reports] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Reports_AspNetUsers_MemberId] FOREIGN KEY ([MemberId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Reports_Questions_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [Questions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [Requirements] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] int NOT NULL,
        [SkillId] int NOT NULL,
        [Importance] int NOT NULL,
        [Category] nvarchar(max) NOT NULL,
        [ResearchId] int NULL,
        [Created] datetime2 NOT NULL,
        CONSTRAINT [PK_Requirements] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Requirements_Catalog_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Catalog] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Requirements_Catalog_SkillId] FOREIGN KEY ([SkillId]) REFERENCES [Catalog] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Requirements_MarketHistory_ResearchId] FOREIGN KEY ([ResearchId]) REFERENCES [MarketHistory] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [Answers] (
        [Id] int NOT NULL IDENTITY,
        [AttemptId] int NOT NULL,
        [ItemId] int NOT NULL,
        [Value] nvarchar(max) NOT NULL,
        [Flag] bit NOT NULL,
        [Score] int NOT NULL,
        [Feedback] nvarchar(max) NOT NULL,
        [Created] datetime2 NOT NULL,
        CONSTRAINT [PK_Answers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Answers_Questions_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [Questions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Answers_Sessions_AttemptId] FOREIGN KEY ([AttemptId]) REFERENCES [Sessions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE TABLE [Scores] (
        [Id] int NOT NULL IDENTITY,
        [AttemptId] int NOT NULL,
        [SkillId] int NOT NULL,
        [Score] int NOT NULL,
        [Previous] int NOT NULL,
        [Created] datetime2 NOT NULL,
        CONSTRAINT [PK_Scores] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Scores_Catalog_SkillId] FOREIGN KEY ([SkillId]) REFERENCES [Catalog] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Scores_Sessions_AttemptId] FOREIGN KEY ([AttemptId]) REFERENCES [Sessions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Answers_AttemptId_ItemId] ON [Answers] ([AttemptId], [ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Answers_ItemId] ON [Answers] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Awards_BadgeId] ON [Awards] ([BadgeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Awards_MemberId_BadgeId] ON [Awards] ([MemberId], [BadgeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Bookmarks_EntryId] ON [Bookmarks] ([EntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Bookmarks_MemberId_EntryId] ON [Bookmarks] ([MemberId], [EntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Catalog_Kind_Name] ON [Catalog] ([Kind], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Catalog_ParentId] ON [Catalog] ([ParentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Claims_MemberId_SkillId] ON [Claims] ([MemberId], [SkillId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Claims_SkillId] ON [Claims] ([SkillId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Goals_LevelId] ON [Goals] ([LevelId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Goals_MemberId] ON [Goals] ([MemberId]) WHERE [Active] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Goals_RoleId] ON [Goals] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_MarketHistory_GoalId] ON [MarketHistory] ([GoalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Notifications_MemberId] ON [Notifications] ([MemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Profiles_CurrentRoleId] ON [Profiles] ([CurrentRoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Profiles_IndustryId] ON [Profiles] ([IndustryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Profiles_MemberId] ON [Profiles] ([MemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Profiles_ProfessionId] ON [Profiles] ([ProfessionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Questions_SkillId] ON [Questions] ([SkillId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Reports_ItemId] ON [Reports] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Reports_MemberId] ON [Reports] ([MemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Requirements_ResearchId] ON [Requirements] ([ResearchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Requirements_RoleId_SkillId_ResearchId] ON [Requirements] ([RoleId], [SkillId], [ResearchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Requirements_SkillId] ON [Requirements] ([SkillId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Roadmap_GoalId_Cycle_Day] ON [Roadmap] ([GoalId], [Cycle], [Day]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Roadmap_SkillId] ON [Roadmap] ([SkillId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Scores_AttemptId_SkillId] ON [Scores] ([AttemptId], [SkillId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Scores_SkillId] ON [Scores] ([SkillId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Sessions_GoalId] ON [Sessions] ([GoalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Sessions_MemberId_Period] ON [Sessions] ([MemberId], [Period]) WHERE [Period] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Sessions_MemberId_Submitted] ON [Sessions] ([MemberId], [Submitted]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    CREATE INDEX [IX_Usage_Hash_Created] ON [Usage] ([Hash], [Created]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226180438_Foundation'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261226180438_Foundation', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226182858_LearningEvidence'
)
BEGIN
    DROP INDEX [IX_Roadmap_GoalId_Cycle_Day] ON [Roadmap];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226182858_LearningEvidence'
)
BEGIN
    ALTER TABLE [Sessions] ADD [Consistency] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226182858_LearningEvidence'
)
BEGIN
    ALTER TABLE [Sessions] ADD [Interview] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226182858_LearningEvidence'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Roadmap]') AND [c].[name] = N'Kind');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Roadmap] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Roadmap] ALTER COLUMN [Kind] nvarchar(450) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226182858_LearningEvidence'
)
BEGIN
    ALTER TABLE [Roadmap] ADD [Outcome] nvarchar(max) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226182858_LearningEvidence'
)
BEGIN
    ALTER TABLE [Questions] ADD [OwnerId] nvarchar(450) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226182858_LearningEvidence'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Roadmap_GoalId_Cycle_Day_Kind] ON [Roadmap] ([GoalId], [Cycle], [Day], [Kind]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226182858_LearningEvidence'
)
BEGIN
    CREATE INDEX [IX_Questions_OwnerId_SkillId_Enabled] ON [Questions] ([OwnerId], [SkillId], [Enabled]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226182858_LearningEvidence'
)
BEGIN
    ALTER TABLE [Questions] ADD CONSTRAINT [FK_Questions_AspNetUsers_OwnerId] FOREIGN KEY ([OwnerId]) REFERENCES [AspNetUsers] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226182858_LearningEvidence'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261226182858_LearningEvidence', N'10.0.16');
END;

COMMIT;
GO

