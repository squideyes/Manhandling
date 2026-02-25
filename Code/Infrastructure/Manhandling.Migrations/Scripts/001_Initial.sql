-- 001_Initial.sql
-- Full schema creation — translated from EF Core migration 20260224111613_Initial

-- ══════════════════════════════════════════════════════════════════════════════
--  TABLES
-- ══════════════════════════════════════════════════════════════════════════════

CREATE TABLE "Organizations" (
    "Id"        uuid            NOT NULL,
    "Name"      varchar(200)    NOT NULL,
    "Slug"      varchar(100)    NOT NULL,
    "CreatedAt" timestamptz     NOT NULL,
    "UpdatedAt" timestamptz,
    CONSTRAINT "PK_Organizations" PRIMARY KEY ("Id")
);

CREATE TABLE "AuditLogEntries" (
    "Id"             uuid            NOT NULL,
    "OrganizationId" uuid            NOT NULL,
    "ChapterId"      uuid,
    "UserId"         uuid,
    "EntityType"     varchar(200)    NOT NULL,
    "EntityId"       uuid            NOT NULL,
    "Action"         varchar(100)    NOT NULL,
    "Payload"        jsonb,
    "Timestamp"      timestamptz     NOT NULL,
    "CreatedAt"      timestamptz     NOT NULL,
    "UpdatedAt"      timestamptz,
    CONSTRAINT "PK_AuditLogEntries" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AuditLogEntries_Organizations_OrganizationId"
        FOREIGN KEY ("OrganizationId") REFERENCES "Organizations" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Chapters" (
    "Id"             uuid            NOT NULL,
    "OrganizationId" uuid            NOT NULL,
    "Name"           varchar(200)    NOT NULL,
    "Slug"           varchar(100)    NOT NULL,
    "Description"    varchar(2000),
    "TimeZone"       varchar(100),
    "CreatedAt"      timestamptz     NOT NULL,
    "UpdatedAt"      timestamptz,
    CONSTRAINT "PK_Chapters" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Chapters_Organizations_OrganizationId"
        FOREIGN KEY ("OrganizationId") REFERENCES "Organizations" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Campaigns" (
    "Id"             uuid            NOT NULL,
    "OrganizationId" uuid            NOT NULL,
    "ChapterId"      uuid,
    "Name"           varchar(200)    NOT NULL,
    "Description"    varchar(4000),
    "Status"         integer         NOT NULL,
    "IsCrossChapter" boolean         NOT NULL,
    "StartsAt"       timestamptz,
    "EndsAt"         timestamptz,
    "CreatedAt"      timestamptz     NOT NULL,
    "UpdatedAt"      timestamptz,
    CONSTRAINT "PK_Campaigns" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Campaigns_Chapters_ChapterId"
        FOREIGN KEY ("ChapterId") REFERENCES "Chapters" ("Id"),
    CONSTRAINT "FK_Campaigns_Organizations_OrganizationId"
        FOREIGN KEY ("OrganizationId") REFERENCES "Organizations" ("Id") ON DELETE CASCADE
);

CREATE TABLE "IdentityProviderMappings" (
    "Id"                 uuid            NOT NULL,
    "OrganizationId"     uuid            NOT NULL,
    "ProviderType"       varchar(50)     NOT NULL,
    "ExternalIdentifier" varchar(200)    NOT NULL,
    "ChapterId"          uuid,
    "IsActive"           boolean         NOT NULL,
    "RoleMappings"       jsonb,
    "CreatedAt"          timestamptz     NOT NULL,
    "UpdatedAt"          timestamptz,
    CONSTRAINT "PK_IdentityProviderMappings" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_IdentityProviderMappings_Chapters_ChapterId"
        FOREIGN KEY ("ChapterId") REFERENCES "Chapters" ("Id"),
    CONSTRAINT "FK_IdentityProviderMappings_Organizations_OrganizationId"
        FOREIGN KEY ("OrganizationId") REFERENCES "Organizations" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Targets" (
    "Id"             uuid            NOT NULL,
    "OrganizationId" uuid            NOT NULL,
    "ChapterId"      uuid            NOT NULL,
    "Name"           varchar(200)    NOT NULL,
    "Title"          varchar(200),
    "Email"          varchar(320),
    "Phone"          varchar(50),
    "Address"        varchar(500),
    "District"       varchar(100),
    "Notes"          varchar(4000),
    "CreatedAt"      timestamptz     NOT NULL,
    "UpdatedAt"      timestamptz,
    CONSTRAINT "PK_Targets" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Targets_Chapters_ChapterId"
        FOREIGN KEY ("ChapterId") REFERENCES "Chapters" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Targets_Organizations_OrganizationId"
        FOREIGN KEY ("OrganizationId") REFERENCES "Organizations" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Users" (
    "Id"                      uuid            NOT NULL,
    "OrganizationId"          uuid            NOT NULL,
    "HomeChapterId"           uuid            NOT NULL,
    "DisplayName"             varchar(200)    NOT NULL,
    "Email"                   varchar(320),
    "AvatarUrl"               varchar(2000),
    "Role"                    integer         NOT NULL,
    "SkillTags"               jsonb,
    "NotificationPreferences" jsonb,
    "CreatedAt"               timestamptz     NOT NULL,
    "UpdatedAt"               timestamptz,
    CONSTRAINT "PK_Users" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Users_Chapters_HomeChapterId"
        FOREIGN KEY ("HomeChapterId") REFERENCES "Chapters" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Users_Organizations_OrganizationId"
        FOREIGN KEY ("OrganizationId") REFERENCES "Organizations" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Playbooks" (
    "Id"          uuid            NOT NULL,
    "CampaignId"  uuid            NOT NULL,
    "Name"        varchar(200)    NOT NULL,
    "Description" varchar(4000),
    "CreatedAt"   timestamptz     NOT NULL,
    "UpdatedAt"   timestamptz,
    CONSTRAINT "PK_Playbooks" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Playbooks_Campaigns_CampaignId"
        FOREIGN KEY ("CampaignId") REFERENCES "Campaigns" ("Id") ON DELETE CASCADE
);

CREATE TABLE "CampaignTargets" (
    "Id"         uuid        NOT NULL,
    "CampaignId" uuid        NOT NULL,
    "TargetId"   uuid        NOT NULL,
    "CreatedAt"  timestamptz NOT NULL,
    "UpdatedAt"  timestamptz,
    CONSTRAINT "PK_CampaignTargets" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CampaignTargets_Campaigns_CampaignId"
        FOREIGN KEY ("CampaignId") REFERENCES "Campaigns" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_CampaignTargets_Targets_TargetId"
        FOREIGN KEY ("TargetId") REFERENCES "Targets" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AvailabilityWindows" (
    "Id"        uuid                    NOT NULL,
    "UserId"    uuid                    NOT NULL,
    "DayOfWeek" integer                 NOT NULL,
    "StartTime" time without time zone  NOT NULL,
    "EndTime"   time without time zone  NOT NULL,
    "TimeZone"  varchar(100),
    "CreatedAt" timestamptz             NOT NULL,
    "UpdatedAt" timestamptz,
    CONSTRAINT "PK_AvailabilityWindows" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AvailabilityWindows_Users_UserId"
        FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);

CREATE TABLE "CampaignParticipants" (
    "Id"         uuid        NOT NULL,
    "CampaignId" uuid        NOT NULL,
    "UserId"     uuid        NOT NULL,
    "EnrolledAt" timestamptz NOT NULL,
    "CreatedAt"  timestamptz NOT NULL,
    "UpdatedAt"  timestamptz,
    CONSTRAINT "PK_CampaignParticipants" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CampaignParticipants_Campaigns_CampaignId"
        FOREIGN KEY ("CampaignId") REFERENCES "Campaigns" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_CampaignParticipants_Users_UserId"
        FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);

CREATE TABLE "LinkedIdentities" (
    "Id"               uuid            NOT NULL,
    "UserId"           uuid            NOT NULL,
    "ProviderType"     integer         NOT NULL,
    "ExternalUserId"   varchar(200)    NOT NULL,
    "ExternalUsername"  varchar(200),
    "VerifiedEmail"    varchar(320),
    "IsPrimary"        boolean         NOT NULL,
    "LinkedAt"         timestamptz     NOT NULL,
    "ProviderMetadata" jsonb,
    "CreatedAt"        timestamptz     NOT NULL,
    "UpdatedAt"        timestamptz,
    CONSTRAINT "PK_LinkedIdentities" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_LinkedIdentities_Users_UserId"
        FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);

CREATE TABLE "RewardAccounts" (
    "Id"              uuid        NOT NULL,
    "UserId"          uuid        NOT NULL,
    "TotalPoints"     integer     NOT NULL,
    "AvailablePoints" integer     NOT NULL,
    "Badges"          jsonb,
    "CreatedAt"       timestamptz NOT NULL,
    "UpdatedAt"       timestamptz,
    CONSTRAINT "PK_RewardAccounts" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_RewardAccounts_Users_UserId"
        FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Sessions" (
    "Id"                      uuid            NOT NULL,
    "OrganizationId"          uuid            NOT NULL,
    "ChapterId"               uuid            NOT NULL,
    "CampaignId"              uuid,
    "HostUserId"              uuid,
    "Title"                   varchar(300)    NOT NULL,
    "Description"             varchar(4000),
    "ScheduledStart"          timestamptz     NOT NULL,
    "ScheduledEnd"            timestamptz,
    "MeetingUrl"              varchar(2000),
    "MeetingProvider"         varchar(100),
    "MeetingProviderMetadata" jsonb,
    "Notes"                   varchar(8000),
    "CreatedAt"               timestamptz     NOT NULL,
    "UpdatedAt"               timestamptz,
    CONSTRAINT "PK_Sessions" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Sessions_Campaigns_CampaignId"
        FOREIGN KEY ("CampaignId") REFERENCES "Campaigns" ("Id"),
    CONSTRAINT "FK_Sessions_Chapters_ChapterId"
        FOREIGN KEY ("ChapterId") REFERENCES "Chapters" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Sessions_Organizations_OrganizationId"
        FOREIGN KEY ("OrganizationId") REFERENCES "Organizations" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Sessions_Users_HostUserId"
        FOREIGN KEY ("HostUserId") REFERENCES "Users" ("Id") ON DELETE SET NULL
);

CREATE TABLE "PlaybookSteps" (
    "Id"               uuid            NOT NULL,
    "PlaybookId"       uuid            NOT NULL,
    "Name"             varchar(200)    NOT NULL,
    "Description"      varchar(4000),
    "Instructions"     varchar(8000),
    "SortOrder"        integer         NOT NULL,
    "DependsOnStepId"  uuid,
    "EstimatedMinutes" integer,
    "PointsValue"      integer         NOT NULL,
    "CreatedAt"        timestamptz     NOT NULL,
    "UpdatedAt"        timestamptz,
    CONSTRAINT "PK_PlaybookSteps" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_PlaybookSteps_PlaybookSteps_DependsOnStepId"
        FOREIGN KEY ("DependsOnStepId") REFERENCES "PlaybookSteps" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_PlaybookSteps_Playbooks_PlaybookId"
        FOREIGN KEY ("PlaybookId") REFERENCES "Playbooks" ("Id") ON DELETE CASCADE
);

CREATE TABLE "FulfillmentOrders" (
    "Id"              uuid            NOT NULL,
    "RewardAccountId" uuid            NOT NULL,
    "ItemDescription" varchar(500)    NOT NULL,
    "PointsCost"      integer         NOT NULL,
    "Status"          varchar(50)     NOT NULL,
    "ShippingAddress"  varchar(1000),
    "TrackingNumber"  varchar(200),
    "OrderedAt"       timestamptz     NOT NULL,
    "ShippedAt"       timestamptz,
    "CreatedAt"       timestamptz     NOT NULL,
    "UpdatedAt"       timestamptz,
    CONSTRAINT "PK_FulfillmentOrders" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_FulfillmentOrders_RewardAccounts_RewardAccountId"
        FOREIGN KEY ("RewardAccountId") REFERENCES "RewardAccounts" ("Id") ON DELETE CASCADE
);

CREATE TABLE "SessionParticipants" (
    "Id"        uuid        NOT NULL,
    "SessionId" uuid        NOT NULL,
    "UserId"    uuid        NOT NULL,
    "JoinedAt"  timestamptz,
    "LeftAt"    timestamptz,
    "CreatedAt" timestamptz NOT NULL,
    "UpdatedAt" timestamptz,
    CONSTRAINT "PK_SessionParticipants" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_SessionParticipants_Sessions_SessionId"
        FOREIGN KEY ("SessionId") REFERENCES "Sessions" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_SessionParticipants_Users_UserId"
        FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);

CREATE TABLE "TaskInstances" (
    "Id"                  uuid            NOT NULL,
    "CampaignId"          uuid            NOT NULL,
    "PlaybookStepId"      uuid            NOT NULL,
    "TargetId"            uuid            NOT NULL,
    "AssignedToUserId"    uuid,
    "Status"              integer         NOT NULL,
    "AssignedAt"          timestamptz,
    "StartedAt"           timestamptz,
    "CompletedAt"         timestamptz,
    "CompletionMethod"    varchar(100),
    "CompletionNotes"     varchar(4000),
    "CompletionArtifacts" jsonb,
    "CreatedAt"           timestamptz     NOT NULL,
    "UpdatedAt"           timestamptz,
    CONSTRAINT "PK_TaskInstances" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_TaskInstances_Campaigns_CampaignId"
        FOREIGN KEY ("CampaignId") REFERENCES "Campaigns" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_TaskInstances_PlaybookSteps_PlaybookStepId"
        FOREIGN KEY ("PlaybookStepId") REFERENCES "PlaybookSteps" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_TaskInstances_Targets_TargetId"
        FOREIGN KEY ("TargetId") REFERENCES "Targets" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_TaskInstances_Users_AssignedToUserId"
        FOREIGN KEY ("AssignedToUserId") REFERENCES "Users" ("Id")
);

CREATE TABLE "EngagementRecords" (
    "Id"             uuid            NOT NULL,
    "TargetId"       uuid            NOT NULL,
    "CampaignId"     uuid            NOT NULL,
    "TaskInstanceId" uuid,
    "UserId"         uuid,
    "ContactMethod"  varchar(100)    NOT NULL,
    "Summary"        varchar(4000),
    "Outcome"        varchar(500),
    "ContactedAt"    timestamptz     NOT NULL,
    "CreatedAt"      timestamptz     NOT NULL,
    "UpdatedAt"      timestamptz,
    CONSTRAINT "PK_EngagementRecords" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EngagementRecords_Campaigns_CampaignId"
        FOREIGN KEY ("CampaignId") REFERENCES "Campaigns" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_EngagementRecords_Targets_TargetId"
        FOREIGN KEY ("TargetId") REFERENCES "Targets" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_EngagementRecords_TaskInstances_TaskInstanceId"
        FOREIGN KEY ("TaskInstanceId") REFERENCES "TaskInstances" ("Id"),
    CONSTRAINT "FK_EngagementRecords_Users_UserId"
        FOREIGN KEY ("UserId") REFERENCES "Users" ("Id")
);

-- ══════════════════════════════════════════════════════════════════════════════
--  INDEXES
-- ══════════════════════════════════════════════════════════════════════════════

CREATE INDEX "IX_AuditLogEntries_EntityType_EntityId" ON "AuditLogEntries" ("EntityType", "EntityId");
CREATE INDEX "IX_AuditLogEntries_OrganizationId_Timestamp" ON "AuditLogEntries" ("OrganizationId", "Timestamp");

CREATE INDEX "IX_AvailabilityWindows_UserId" ON "AvailabilityWindows" ("UserId");

CREATE UNIQUE INDEX "IX_CampaignParticipants_CampaignId_UserId" ON "CampaignParticipants" ("CampaignId", "UserId");
CREATE INDEX "IX_CampaignParticipants_UserId" ON "CampaignParticipants" ("UserId");

CREATE INDEX "IX_Campaigns_ChapterId" ON "Campaigns" ("ChapterId");
CREATE INDEX "IX_Campaigns_OrganizationId" ON "Campaigns" ("OrganizationId");

CREATE UNIQUE INDEX "IX_CampaignTargets_CampaignId_TargetId" ON "CampaignTargets" ("CampaignId", "TargetId");
CREATE INDEX "IX_CampaignTargets_TargetId" ON "CampaignTargets" ("TargetId");

CREATE UNIQUE INDEX "IX_Chapters_OrganizationId_Slug" ON "Chapters" ("OrganizationId", "Slug");

CREATE INDEX "IX_EngagementRecords_CampaignId" ON "EngagementRecords" ("CampaignId");
CREATE INDEX "IX_EngagementRecords_TargetId" ON "EngagementRecords" ("TargetId");
CREATE INDEX "IX_EngagementRecords_TaskInstanceId" ON "EngagementRecords" ("TaskInstanceId");
CREATE INDEX "IX_EngagementRecords_UserId" ON "EngagementRecords" ("UserId");

CREATE INDEX "IX_FulfillmentOrders_RewardAccountId" ON "FulfillmentOrders" ("RewardAccountId");

CREATE INDEX "IX_IdentityProviderMappings_ChapterId" ON "IdentityProviderMappings" ("ChapterId");
CREATE UNIQUE INDEX "IX_IdentityProviderMappings_OrganizationId_ProviderType_Extern~" ON "IdentityProviderMappings" ("OrganizationId", "ProviderType", "ExternalIdentifier");

CREATE UNIQUE INDEX "IX_LinkedIdentities_ProviderType_ExternalUserId" ON "LinkedIdentities" ("ProviderType", "ExternalUserId");
CREATE INDEX "IX_LinkedIdentities_UserId" ON "LinkedIdentities" ("UserId");

CREATE UNIQUE INDEX "IX_Organizations_Slug" ON "Organizations" ("Slug");

CREATE UNIQUE INDEX "IX_Playbooks_CampaignId" ON "Playbooks" ("CampaignId");

CREATE INDEX "IX_PlaybookSteps_DependsOnStepId" ON "PlaybookSteps" ("DependsOnStepId");
CREATE INDEX "IX_PlaybookSteps_PlaybookId" ON "PlaybookSteps" ("PlaybookId");

CREATE UNIQUE INDEX "IX_RewardAccounts_UserId" ON "RewardAccounts" ("UserId");

CREATE UNIQUE INDEX "IX_SessionParticipants_SessionId_UserId" ON "SessionParticipants" ("SessionId", "UserId");
CREATE INDEX "IX_SessionParticipants_UserId" ON "SessionParticipants" ("UserId");

CREATE INDEX "IX_Sessions_CampaignId" ON "Sessions" ("CampaignId");
CREATE INDEX "IX_Sessions_ChapterId" ON "Sessions" ("ChapterId");
CREATE INDEX "IX_Sessions_HostUserId" ON "Sessions" ("HostUserId");
CREATE INDEX "IX_Sessions_OrganizationId" ON "Sessions" ("OrganizationId");

CREATE INDEX "IX_Targets_ChapterId" ON "Targets" ("ChapterId");
CREATE INDEX "IX_Targets_OrganizationId" ON "Targets" ("OrganizationId");

CREATE INDEX "IX_TaskInstances_AssignedToUserId" ON "TaskInstances" ("AssignedToUserId");
CREATE UNIQUE INDEX "IX_TaskInstances_CampaignId_PlaybookStepId_TargetId" ON "TaskInstances" ("CampaignId", "PlaybookStepId", "TargetId");
CREATE INDEX "IX_TaskInstances_PlaybookStepId" ON "TaskInstances" ("PlaybookStepId");
CREATE INDEX "IX_TaskInstances_TargetId" ON "TaskInstances" ("TargetId");

CREATE INDEX "IX_Users_HomeChapterId" ON "Users" ("HomeChapterId");
CREATE INDEX "IX_Users_OrganizationId_Email" ON "Users" ("OrganizationId", "Email");