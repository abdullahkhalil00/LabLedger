using System.ComponentModel.DataAnnotations;
using Equipmentnamespace;
using Laboratory;
using LabLedger.Models.Workflows;

namespace LabLedger.Models.ViewModels;

public sealed class EquipmentCatalogItemViewModel
{
    public required EquipmentCatalog Equipment { get; init; }
    public int AvailableQuantity { get; init; }
    public bool IsUsable { get; init; }
}

public sealed class StudentEquipmentViewModel
{
    public IReadOnlyList<EquipmentCatalogItemViewModel> Items { get; init; } = [];
}

public sealed class StudentEquipmentDetailsViewModel
{
    public required EquipmentCatalog Equipment { get; init; }
    public IReadOnlyList<LaboratoryModel> Laboratories { get; init; } = [];
    public int AvailableQuantity { get; init; }
    public int? SuggestedLaboratoryId { get; init; }
    public bool IsUsable { get; init; }
    public ReservationInputViewModel Input { get; init; } = new();
}

public sealed class ReservationInputViewModel : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int EquipmentId { get; set; }

    [Range(1, int.MaxValue)]
    public int LaboratoryId { get; set; }

    [Required]
    public DateTime ReservationDate { get; set; }

    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }

    [Range(1, 100)]
    public int Quantity { get; set; } = 1;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndTime <= StartTime)
            yield return new ValidationResult("The end time must be after the start time.", [nameof(EndTime)]);
    }
}

public sealed class ReservationRowViewModel
{
    public int Id { get; init; }
    public string StudentName { get; init; } = "Unknown student";
    public string RegistrationNumber { get; init; } = string.Empty;
    public string EquipmentName { get; init; } = "Unknown equipment";
    public string LaboratoryName { get; init; } = "Unknown laboratory";
    public DateTime ReservationDate { get; init; }
    public TimeOnly StartTime { get; init; }
    public TimeOnly EndTime { get; init; }
    public int Quantity { get; init; }
    public string Status { get; init; } = WorkflowStatuses.Pending;
}

public sealed class EquipmentLoanRowViewModel
{
    public int Id { get; init; }
    public string StudentName { get; init; } = "Unknown student";
    public string RegistrationNumber { get; init; } = string.Empty;
    public string EquipmentName { get; init; } = "Unknown equipment";
    public string LaboratoryName { get; init; } = "Unknown laboratory";
    public int Quantity { get; init; }
    public DateTime IssuedAt { get; init; }
    public DateTime DueAt { get; init; }
    public DateTime? ReturnedAt { get; init; }
    public string Status { get; init; } = WorkflowStatuses.Issued;
}

public sealed class MaintenanceRequestRowViewModel
{
    public int Id { get; init; }
    public string EquipmentName { get; init; } = "Unknown equipment";
    public string LaboratoryName { get; init; } = "Unknown laboratory";
    public string ReporterName { get; init; } = "Unknown user";
    public string DamageType { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public DateTime ReportedAt { get; init; }
    public string Priority { get; init; } = WorkflowStatuses.Medium;
    public string Status { get; init; } = WorkflowStatuses.Pending;
}

public sealed class StudentDashboardViewModel
{
    public string StudentName { get; init; } = string.Empty;
    public int AvailableEquipmentCount { get; init; }
    public int ActiveReservationCount { get; init; }
    public int BorrowedEquipmentCount { get; init; }
    public int PendingReservationCount { get; init; }
    public IReadOnlyList<ReservationRowViewModel> RecentReservations { get; init; } = [];
    public IReadOnlyList<EquipmentLoanRowViewModel> ActiveLoans { get; init; } = [];
}

public sealed class AdminDashboardActivityViewModel
{
    public string Icon { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Detail { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
}

public sealed class AdminDashboardViewModel
{
    public string AdminName { get; init; } = "Administrator";
    public int TotalStudents { get; init; }
    public int LabAssistantCount { get; init; }
    public int LaboratoryCount { get; init; }
    public int TotalEquipment { get; init; }
    public int TotalInventoryUnits { get; init; }
    public int ActiveReservationCount { get; init; }
    public int PendingMaintenanceCount { get; init; }
    public int AvailableEquipment { get; init; }
    public int IssuedEquipment { get; init; }
    public int MaintenanceEquipment { get; init; }
    public IReadOnlyList<ReservationRowViewModel> RecentReservations { get; init; } = [];
    public IReadOnlyList<AdminDashboardActivityViewModel> RecentEquipmentActivity { get; init; } = [];
}

public sealed class MonthlyReservationReportViewModel
{
    public string Month { get; init; } = string.Empty;
    public int ReservationCount { get; init; }
}

public sealed class AdminReportsViewModel
{
    public int TotalEquipment { get; init; }
    public int TotalReservations { get; init; }
    public int IssuedQuantity { get; init; }
    public int MaintenanceRequestCount { get; init; }
    public int AvailableEquipmentCount { get; init; }
    public int IssuedEquipmentCount { get; init; }
    public int MaintenanceEquipmentCount { get; init; }
    public int ApprovedReservationCount { get; init; }
    public int PendingReservationCount { get; init; }
    public int RejectedReservationCount { get; init; }
    public IReadOnlyList<MonthlyReservationReportViewModel> MonthlyReservations { get; init; } = [];
    public int PendingMaintenanceCount { get; init; }
    public int InProgressMaintenanceCount { get; init; }
    public int CompletedMaintenanceCount { get; init; }
}

public sealed class StudentReservationsViewModel
{
    public IReadOnlyList<ReservationRowViewModel> Reservations { get; init; } = [];
    public int TotalCount => Reservations.Count;
    public int ApprovedCount => Reservations.Count(x => x.Status == WorkflowStatuses.Approved);
    public int PendingCount => Reservations.Count(x => x.Status == WorkflowStatuses.Pending);
    public int RejectedCount => Reservations.Count(x => x.Status == WorkflowStatuses.Rejected);
}

public sealed class StudentLoansViewModel
{
    public IReadOnlyList<EquipmentLoanRowViewModel> Loans { get; init; } = [];
    public int BorrowedCount => Loans.Where(x => x.ReturnedAt == null).Sum(x => x.Quantity);
    public int DueThisWeekCount => Loans.Count(x => x.ReturnedAt == null && x.DueAt.Date >= DateTime.Today && x.DueAt.Date <= DateTime.Today.AddDays(7));
    public int OverdueCount => Loans.Count(x => x.ReturnedAt == null && x.DueAt.Date < DateTime.Today);
}

public sealed class DamageReportPageViewModel
{
    public IReadOnlyList<EquipmentCatalog> Equipment { get; init; } = [];
    public IReadOnlyList<LaboratoryModel> Laboratories { get; init; } = [];
    public MaintenanceReportInputViewModel Input { get; init; } = new();
}

public sealed class MaintenanceReportInputViewModel
{
    [Range(1, int.MaxValue)]
    public int EquipmentId { get; set; }

    [Range(1, int.MaxValue)]
    public int LaboratoryId { get; set; }

    [Required]
    [StringLength(80)]
    public string DamageType { get; set; } = string.Empty;

    [Required]
    [StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public DateTime ReportedAt { get; set; } = DateTime.Today;

    public IFormFile? Image { get; set; }
}

public sealed class StudentProfileViewModel
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    public string RollNo { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Department { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Program { get; set; } = string.Empty;

    public string Email { get; init; } = string.Empty;
}

public sealed class StudentProfilePageViewModel
{
    public StudentProfileViewModel Profile { get; init; } = new();
    public ChangePasswordInputViewModel PasswordInput { get; init; } = new();
}

public sealed class ChangePasswordInputViewModel
{
    [Required]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 6)]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword))]
    public string ConfirmNewPassword { get; set; } = string.Empty;
}

public sealed class LabAssistantDashboardViewModel
{
    public int TotalEquipment { get; init; }
    public int PendingReservations { get; init; }
    public int CurrentlyIssued { get; init; }
    public int OverdueReturns { get; init; }
    public int MaintenanceRequests { get; init; }
    public IReadOnlyList<ReservationRowViewModel> RecentReservations { get; init; } = [];
    public IReadOnlyList<EquipmentLoanRowViewModel> RecentLoans { get; init; } = [];
}

public sealed class LabAssistantReservationsViewModel
{
    public IReadOnlyList<ReservationRowViewModel> Reservations { get; init; } = [];
    public int PendingCount => Reservations.Count(x => x.Status == WorkflowStatuses.Pending);
    public int ApprovedCount => Reservations.Count(x => x.Status == WorkflowStatuses.Approved);
    public int RejectedCount => Reservations.Count(x => x.Status == WorkflowStatuses.Rejected);
}

public sealed class IssueEquipmentViewModel
{
    public IReadOnlyList<ReservationRowViewModel> ApprovedReservations { get; init; } = [];
}

public sealed class ReturnEquipmentViewModel
{
    public IReadOnlyList<EquipmentLoanRowViewModel> Loans { get; init; } = [];
    public int IssuedCount => Loans.Where(x => x.ReturnedAt == null).Sum(x => x.Quantity);
    public int ReturnedThisMonthCount => Loans.Count(x => x.ReturnedAt?.Month == DateTime.Today.Month && x.ReturnedAt?.Year == DateTime.Today.Year);
    public int OverdueCount => Loans.Count(x => x.ReturnedAt == null && x.DueAt.Date < DateTime.Today);
}

public sealed class LabAssistantMaintenanceViewModel
{
    public IReadOnlyList<MaintenanceRequestRowViewModel> Requests { get; init; } = [];
    public int PendingCount => Requests.Count(x => x.Status == WorkflowStatuses.Pending);
    public int InProgressCount => Requests.Count(x => x.Status == WorkflowStatuses.InProgress);
    public int CompletedCount => Requests.Count(x => x.Status == WorkflowStatuses.Completed);
}