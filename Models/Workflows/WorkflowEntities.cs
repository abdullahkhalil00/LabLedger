using System.ComponentModel.DataAnnotations;

namespace LabLedger.Models.Workflows;

public static class WorkflowStatuses
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string Issued = "Issued";
    public const string InProgress = "In progress";
    public const string Completed = "Completed";
    public const string Low = "Low";
    public const string Medium = "Medium";
    public const string High = "High";
}

public sealed class LabAssistantAssignment
{
    public int Id { get; set; }

    [Required]
    public string LabAssistantId { get; set; } = string.Empty;

    public int LaboratoryId { get; set; }

    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class EquipmentReservation
{
    public int Id { get; set; }

    [Required]
    public string StudentId { get; set; } = string.Empty;

    public int EquipmentId { get; set; }
    public int LaboratoryId { get; set; }
    public DateTime ReservationDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    [Range(1, int.MaxValue)]
    public int Quantity { get; set; } = 1;

    [Required]
    [StringLength(20)]
    public string Status { get; set; } = WorkflowStatuses.Pending;

    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public string? ReviewedByAssistantId { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
}

public sealed class EquipmentLoan
{
    public int Id { get; set; }
    public int? ReservationId { get; set; }

    [Required]
    public string StudentId { get; set; } = string.Empty;

    public int EquipmentId { get; set; }
    public int LaboratoryId { get; set; }
    [Range(1, int.MaxValue)]
    public int Quantity { get; set; } = 1;
    public DateTime IssuedAt { get; set; }
    public DateTime DueAt { get; set; }
    public DateTime? ReturnedAt { get; set; }

    [Required]
    public string IssuedByAssistantId { get; set; } = string.Empty;

    public string? ReturnedByAssistantId { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }
}

public sealed class MaintenanceRequest
{
    public int Id { get; set; }

    [Required]
    public string ReportedByUserId { get; set; } = string.Empty;

    public int EquipmentId { get; set; }
    public int LaboratoryId { get; set; }

    [Required]
    [StringLength(80)]
    public string DamageType { get; set; } = string.Empty;

    [Required]
    [StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    public DateTime ReportedAt { get; set; }
    public byte[]? ImageData { get; set; }

    [Required]
    [StringLength(20)]
    public string Priority { get; set; } = WorkflowStatuses.Medium;

    [Required]
    [StringLength(20)]
    public string Status { get; set; } = WorkflowStatuses.Pending;

    public string? UpdatedByAssistantId { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
}