IF OBJECT_ID(N'dbo.MaintenanceRequests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MaintenanceRequests
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_MaintenanceRequests PRIMARY KEY,
        ReportedByUserId nvarchar(450) NOT NULL,
        EquipmentId int NOT NULL,
        LaboratoryId int NOT NULL,
        DamageType nvarchar(80) NOT NULL,
        Description nvarchar(2000) NOT NULL,
        ReportedAt datetime2 NOT NULL,
        ImageData varbinary(max) NULL,
        Priority nvarchar(20) NOT NULL CONSTRAINT DF_MaintenanceRequests_Priority DEFAULT N'Medium',
        Status nvarchar(20) NOT NULL CONSTRAINT DF_MaintenanceRequests_Status DEFAULT N'Pending',
        UpdatedByAssistantId nvarchar(450) NULL,
        UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_MaintenanceRequests_Reporter FOREIGN KEY (ReportedByUserId)
            REFERENCES dbo.AspNetUsers(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_MaintenanceRequests_UpdatedBy FOREIGN KEY (UpdatedByAssistantId)
            REFERENCES dbo.AspNetUsers(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_MaintenanceRequests_Equipment FOREIGN KEY (EquipmentId)
            REFERENCES dbo.EquipmentCatalog(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_MaintenanceRequests_Laboratory FOREIGN KEY (LaboratoryId)
            REFERENCES dbo.Laboratories(Id) ON DELETE NO ACTION,
        CONSTRAINT CK_MaintenanceRequests_Priority CHECK (Priority IN (N'Low', N'Medium', N'High')),
        CONSTRAINT CK_MaintenanceRequests_Status CHECK (Status IN (N'Pending', N'In progress', N'Completed'))
    );

    CREATE INDEX IX_MaintenanceRequests_Laboratory_Status_ReportedAt
        ON dbo.MaintenanceRequests(LaboratoryId, Status, ReportedAt DESC);
    CREATE INDEX IX_MaintenanceRequests_Reporter_ReportedAt
        ON dbo.MaintenanceRequests(ReportedByUserId, ReportedAt DESC);
END;