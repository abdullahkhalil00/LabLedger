IF OBJECT_ID(N'dbo.EquipmentLoans', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EquipmentLoans
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_EquipmentLoans PRIMARY KEY,
        ReservationId int NULL,
        StudentId nvarchar(450) NOT NULL,
        EquipmentId int NOT NULL,
        LaboratoryId int NOT NULL,
        Quantity int NOT NULL,
        IssuedAt datetime2 NOT NULL CONSTRAINT DF_EquipmentLoans_IssuedAt DEFAULT SYSUTCDATETIME(),
        DueAt datetime2 NOT NULL,
        ReturnedAt datetime2 NULL,
        IssuedByAssistantId nvarchar(450) NOT NULL,
        ReturnedByAssistantId nvarchar(450) NULL,
        Notes nvarchar(1000) NULL,
        CONSTRAINT FK_EquipmentLoans_Reservation FOREIGN KEY (ReservationId)
            REFERENCES dbo.EquipmentReservations(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_EquipmentLoans_Student FOREIGN KEY (StudentId)
            REFERENCES dbo.AspNetUsers(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_EquipmentLoans_IssuedBy FOREIGN KEY (IssuedByAssistantId)
            REFERENCES dbo.AspNetUsers(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_EquipmentLoans_ReturnedBy FOREIGN KEY (ReturnedByAssistantId)
            REFERENCES dbo.AspNetUsers(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_EquipmentLoans_Equipment FOREIGN KEY (EquipmentId)
            REFERENCES dbo.EquipmentCatalog(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_EquipmentLoans_Laboratory FOREIGN KEY (LaboratoryId)
            REFERENCES dbo.Laboratories(Id) ON DELETE NO ACTION,
        CONSTRAINT CK_EquipmentLoans_Quantity CHECK (Quantity > 0),
        CONSTRAINT CK_EquipmentLoans_Dates CHECK (DueAt >= IssuedAt),
        CONSTRAINT CK_EquipmentLoans_ReturnDate CHECK (ReturnedAt IS NULL OR ReturnedAt >= IssuedAt)
    );

    CREATE UNIQUE INDEX UX_EquipmentLoans_Reservation
        ON dbo.EquipmentLoans(ReservationId)
        WHERE ReservationId IS NOT NULL;
    CREATE INDEX IX_EquipmentLoans_Student_ReturnedAt
        ON dbo.EquipmentLoans(StudentId, ReturnedAt);
    CREATE INDEX IX_EquipmentLoans_Laboratory_ReturnedAt
        ON dbo.EquipmentLoans(LaboratoryId, ReturnedAt);
END;