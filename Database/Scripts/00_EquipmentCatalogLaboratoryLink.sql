IF COL_LENGTH(N'dbo.EquipmentCatalog', N'LaboratoryId') IS NULL
BEGIN
    ALTER TABLE dbo.EquipmentCatalog ADD LaboratoryId int NULL;
END;

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys
    WHERE name = N'FK_EquipmentCatalog_Laboratories'
      AND parent_object_id = OBJECT_ID(N'dbo.EquipmentCatalog')
)
BEGIN
    ALTER TABLE dbo.EquipmentCatalog
        ADD CONSTRAINT FK_EquipmentCatalog_Laboratories
        FOREIGN KEY (LaboratoryId) REFERENCES dbo.Laboratories(Id)
        ON DELETE SET NULL;
END;

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_EquipmentCatalog_LaboratoryId'
      AND object_id = OBJECT_ID(N'dbo.EquipmentCatalog')
)
BEGIN
    CREATE INDEX IX_EquipmentCatalog_LaboratoryId
        ON dbo.EquipmentCatalog(LaboratoryId);
END;

UPDATE equipment
SET LaboratoryId = laboratory.Id
FROM dbo.EquipmentCatalog AS equipment
INNER JOIN dbo.Laboratories AS laboratory
    ON laboratory.LaboratoryName = equipment.labname
WHERE equipment.LaboratoryId IS NULL;