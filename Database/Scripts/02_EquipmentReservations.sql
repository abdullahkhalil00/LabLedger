IF OBJECT_ID(N'dbo.EquipmentReservations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EquipmentReservations
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_EquipmentReservations PRIMARY KEY,
        StudentId nvarchar(450) NOT NULL,
        EquipmentId int NOT NULL,
        LaboratoryId int NOT NULL,
        ReservationDate date NOT NULL,
        StartTime time NOT NULL,
        EndTime time NOT NULL,
        Quantity int NOT NULL CONSTRAINT DF_EquipmentReservations_Quantity DEFAULT 1,
        Status nvarchar(20) NOT NULL CONSTRAINT DF_EquipmentReservations_Status DEFAULT N'Pending',
        RequestedAtUtc datetime2 NOT NULL CONSTRAINT DF_EquipmentReservations_RequestedAtUtc DEFAULT SYSUTCDATETIME(),
        ReviewedByAssistantId nvarchar(450) NULL,
        ReviewedAtUtc datetime2 NULL,
        CONSTRAINT FK_EquipmentReservations_Student FOREIGN KEY (StudentId)
            REFERENCES dbo.AspNetUsers(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_EquipmentReservations_Reviewer FOREIGN KEY (ReviewedByAssistantId)
            REFERENCES dbo.AspNetUsers(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_EquipmentReservations_Equipment FOREIGN KEY (EquipmentId)
            REFERENCES dbo.EquipmentCatalog(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_EquipmentReservations_Laboratory FOREIGN KEY (LaboratoryId)
            REFERENCES dbo.Laboratories(Id) ON DELETE NO ACTION,
        CONSTRAINT CK_EquipmentReservations_Quantity CHECK (Quantity > 0),
        CONSTRAINT CK_EquipmentReservations_Time CHECK (EndTime > StartTime),
        CONSTRAINT CK_EquipmentReservations_Status CHECK (Status IN (N'Pending', N'Approved', N'Rejected', N'Issued', N'Cancelled'))
    );

    CREATE INDEX IX_EquipmentReservations_Laboratory_Date_Status
        ON dbo.EquipmentReservations(LaboratoryId, ReservationDate, Status);
    CREATE INDEX IX_EquipmentReservations_Student_RequestedAt
        ON dbo.EquipmentReservations(StudentId, RequestedAtUtc DESC);
END;