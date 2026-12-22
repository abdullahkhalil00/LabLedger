IF OBJECT_ID(N'dbo.LabAssistantAssignments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LabAssistantAssignments
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_LabAssistantAssignments PRIMARY KEY,
        LabAssistantId nvarchar(450) NOT NULL,
        LaboratoryId int NOT NULL,
        AssignedAtUtc datetime2 NOT NULL CONSTRAINT DF_LabAssistantAssignments_AssignedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_LabAssistantAssignments_AspNetUsers FOREIGN KEY (LabAssistantId)
            REFERENCES dbo.AspNetUsers(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_LabAssistantAssignments_Laboratories FOREIGN KEY (LaboratoryId)
            REFERENCES dbo.Laboratories(Id) ON DELETE CASCADE,
        CONSTRAINT UQ_LabAssistantAssignments_Assistant_Laboratory UNIQUE (LabAssistantId, LaboratoryId)
    );
END;