using Equipmentnamespace;
using Laboratory;
using LabLedger.Models.ViewModels;
using LabLedger.Models.Workflows;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Authorize(Roles = "LabAssistant")]
public class LabAssistantController : Controller
{
	private readonly IGenericRepo<LabAssistantAssignment> _assignmentRepo;
	private readonly IGenericRepo<LaboratoryModel> _laboratoryRepo;
	private readonly IGenericRepo<EquipmentCatalog> _equipmentRepo;
	private readonly IGenericRepo<EquipmentReservation> _reservationRepo;
	private readonly IGenericRepo<EquipmentLoan> _loanRepo;
	private readonly IGenericRepo<MaintenanceRequest> _maintenanceRepo;
	private readonly UserManager<ApplicationUser> _userManager;

	public LabAssistantController(
		IGenericRepo<LabAssistantAssignment> assignmentRepo,
		IGenericRepo<LaboratoryModel> laboratoryRepo,
		IGenericRepo<EquipmentCatalog> equipmentRepo,
		IGenericRepo<EquipmentReservation> reservationRepo,
		IGenericRepo<EquipmentLoan> loanRepo,
		IGenericRepo<MaintenanceRequest> maintenanceRepo,
		UserManager<ApplicationUser> userManager)
	{
		_assignmentRepo = assignmentRepo;
		_laboratoryRepo = laboratoryRepo;
		_equipmentRepo = equipmentRepo;
		_reservationRepo = reservationRepo;
		_loanRepo = loanRepo;
		_maintenanceRepo = maintenanceRepo;
		_userManager = userManager;
	}

	[HttpGet]
	public async Task<IActionResult> Dashboard()
	{
		var labIds = await GetAssignedLaboratoryIdsAsync();
		var reservations = (await _reservationRepo.GetAllAsync(x => labIds.Contains(x.LaboratoryId)))
			.OrderByDescending(x => x.RequestedAtUtc).ToList();
		var loans = (await _loanRepo.GetAllAsync(x => labIds.Contains(x.LaboratoryId)))
			.OrderByDescending(x => x.IssuedAt).ToList();
		var maintenance = await _maintenanceRepo.GetAllAsync(x => labIds.Contains(x.LaboratoryId));
		var labs = await _laboratoryRepo.GetAllAsync(x => labIds.Contains(x.Id));
		var equipment = await _equipmentRepo.GetAllAsync(x => x.LaboratoryId.HasValue && labIds.Contains(x.LaboratoryId.Value));

		return View(new LabAssistantDashboardViewModel
		{
			TotalEquipment = equipment.Sum(x => x.Quantity),
			PendingReservations = reservations.Count(x => x.Status == WorkflowStatuses.Pending),
			CurrentlyIssued = loans.Where(x => x.ReturnedAt == null).Sum(x => x.Quantity),
			OverdueReturns = loans.Count(x => x.ReturnedAt == null && x.DueAt.Date < DateTime.Today),
			MaintenanceRequests = maintenance.Count(x => x.Status != WorkflowStatuses.Completed),
			RecentReservations = await BuildReservationRowsAsync(reservations.Take(5)),
			RecentLoans = await BuildLoanRowsAsync(loans.Where(x => x.ReturnedAt == null).Take(5))
		});
	}

	[HttpGet]
	public async Task<IActionResult> ReservationRequests()
	{
		var labIds = await GetAssignedLaboratoryIdsAsync();
		var reservations = (await _reservationRepo.GetAllAsync(x => labIds.Contains(x.LaboratoryId)))
			.OrderByDescending(x => x.RequestedAtUtc).ToList();
		return View(new LabAssistantReservationsViewModel
		{
			Reservations = await BuildReservationRowsAsync(reservations)
		});
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> UpdateReservationStatus(int id, string status)
	{
		if (status is not (WorkflowStatuses.Approved or WorkflowStatuses.Rejected))
			return BadRequest("The requested status is not valid.");

		var labIds = await GetAssignedLaboratoryIdsAsync();
		var reservation = await _reservationRepo.GetByIdAsync(id);
		if (reservation == null || !labIds.Contains(reservation.LaboratoryId))
			return NotFound();
		if (reservation.Status != WorkflowStatuses.Pending)
			return BadRequest("Only pending requests can be reviewed.");

		reservation.Status = status;
		reservation.ReviewedByAssistantId = _userManager.GetUserId(User);
		reservation.ReviewedAtUtc = DateTime.UtcNow;
		_reservationRepo.Update(reservation);
		await _reservationRepo.SaveAsync();
		TempData["SuccessMessage"] = $"Reservation {status.ToLowerInvariant()}.";
		return RedirectToAction(nameof(ReservationRequests));
	}

	[HttpGet]
	public async Task<IActionResult> IssueEquipment()
	{
		var labIds = await GetAssignedLaboratoryIdsAsync();
		var reservations = (await _reservationRepo.GetAllAsync(x =>
			labIds.Contains(x.LaboratoryId) && x.Status == WorkflowStatuses.Approved))
			.OrderBy(x => x.ReservationDate).ToList();
		return View(new IssueEquipmentViewModel
		{
			ApprovedReservations = await BuildReservationRowsAsync(reservations)
		});
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> IssueEquipment(int reservationId, DateTime dueAt, string? notes)
	{
		var labIds = await GetAssignedLaboratoryIdsAsync();
		var reservation = await _reservationRepo.GetByIdAsync(reservationId);
		if (reservation == null || !labIds.Contains(reservation.LaboratoryId))
			return NotFound();
		if (reservation.Status != WorkflowStatuses.Approved)
			return BadRequest("Only approved reservations can be issued.");
		if (dueAt.Date < DateTime.Today)
		{
			ModelState.AddModelError(nameof(dueAt), "The expected return date must be today or later.");
			return await RenderIssueEquipmentAsync(labIds);
		}

		var equipment = await _equipmentRepo.GetByIdAsync(reservation.EquipmentId);
		if (equipment == null)
			return NotFound();
		if (!IsUsable(equipment.Condition))
		{
			ModelState.AddModelError(string.Empty, "This equipment is not in an issuable condition.");
			return await RenderIssueEquipmentAsync(labIds);
		}

		var activeLoans = await _loanRepo.GetAllAsync(x =>
			x.EquipmentId == equipment.Id && x.ReturnedAt == null);
		if (activeLoans.Sum(x => x.Quantity) + reservation.Quantity > equipment.Quantity)
		{
			ModelState.AddModelError(string.Empty, "There is not enough unissued stock for this reservation.");
			return await RenderIssueEquipmentAsync(labIds);
		}

		await _loanRepo.AddSync(new EquipmentLoan
		{
			ReservationId = reservation.Id,
			StudentId = reservation.StudentId,
			EquipmentId = reservation.EquipmentId,
			LaboratoryId = reservation.LaboratoryId,
			Quantity = reservation.Quantity,
			IssuedAt = DateTime.Now,
			DueAt = dueAt.Date,
			IssuedByAssistantId = _userManager.GetUserId(User)!,
			Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
		});
		reservation.Status = WorkflowStatuses.Issued;
		_reservationRepo.Update(reservation);
		await _loanRepo.SaveAsync();
		TempData["SuccessMessage"] = "Equipment issued and loan recorded.";
		return RedirectToAction(nameof(ReturnEquipment));
	}

	[HttpGet]
	public async Task<IActionResult> ReturnEquipment()
	{
		var labIds = await GetAssignedLaboratoryIdsAsync();
		var loans = (await _loanRepo.GetAllAsync(x => labIds.Contains(x.LaboratoryId)))
			.OrderByDescending(x => x.ReturnedAt == null).ThenBy(x => x.DueAt).ToList();
		return View(new ReturnEquipmentViewModel
		{
			Loans = await BuildLoanRowsAsync(loans)
		});
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> ProcessReturn(int id)
	{
		var labIds = await GetAssignedLaboratoryIdsAsync();
		var loan = await _loanRepo.GetByIdAsync(id);
		if (loan == null || !labIds.Contains(loan.LaboratoryId))
			return NotFound();
		if (loan.ReturnedAt != null)
			return BadRequest("This loan has already been returned.");

		loan.ReturnedAt = DateTime.Now;
		loan.ReturnedByAssistantId = _userManager.GetUserId(User);
		_loanRepo.Update(loan);
		await _loanRepo.SaveAsync();
		TempData["SuccessMessage"] = "Equipment return recorded.";
		return RedirectToAction(nameof(ReturnEquipment));
	}

	[HttpGet]
	public async Task<IActionResult> MaintenanceRequests()
	{
		var labIds = await GetAssignedLaboratoryIdsAsync();
		var requests = (await _maintenanceRepo.GetAllAsync(x => labIds.Contains(x.LaboratoryId)))
			.OrderByDescending(x => x.ReportedAt).ToList();
		return View(new LabAssistantMaintenanceViewModel
		{
			Requests = await BuildMaintenanceRowsAsync(requests)
		});
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> UpdateMaintenanceStatus(int id, string status)
	{
		if (status is not (WorkflowStatuses.Pending or WorkflowStatuses.InProgress or WorkflowStatuses.Completed))
			return BadRequest("The requested status is not valid.");

		var labIds = await GetAssignedLaboratoryIdsAsync();
		var request = await _maintenanceRepo.GetByIdAsync(id);
		if (request == null || !labIds.Contains(request.LaboratoryId))
			return NotFound();

		request.Status = status;
		request.UpdatedByAssistantId = _userManager.GetUserId(User);
		request.UpdatedAtUtc = DateTime.UtcNow;
		_maintenanceRepo.Update(request);
		await _maintenanceRepo.SaveAsync();
		TempData["SuccessMessage"] = "Maintenance request status updated.";
		return RedirectToAction(nameof(MaintenanceRequests));
	}

	private async Task<IActionResult> RenderIssueEquipmentAsync(List<int> labIds)
	{
		var reservations = (await _reservationRepo.GetAllAsync(x =>
			labIds.Contains(x.LaboratoryId) && x.Status == WorkflowStatuses.Approved))
			.OrderBy(x => x.ReservationDate).ToList();
		return View("IssueEquipment", new IssueEquipmentViewModel
		{
			ApprovedReservations = await BuildReservationRowsAsync(reservations)
		});
	}

	private async Task<List<int>> GetAssignedLaboratoryIdsAsync()
	{
		var assistantId = _userManager.GetUserId(User)!;
		var assignments = await _assignmentRepo.GetAllAsync(x => x.LabAssistantId == assistantId);
		var ids = assignments.Select(x => x.LaboratoryId).Distinct().ToList();
		var activeLabs = await _laboratoryRepo.GetAllAsync(x => ids.Contains(x.Id));
		ViewBag.LabAssistantName = (await _userManager.GetUserAsync(User))?.Name ?? User.Identity?.Name ?? "Lab Assistant";
		return activeLabs.Select(x => x.Id).ToList();
	}

	private async Task<List<ReservationRowViewModel>> BuildReservationRowsAsync(IEnumerable<EquipmentReservation> reservations)
	{
		var rows = reservations.ToList();
		var equipment = (await _equipmentRepo.GetAllAsync()).ToDictionary(x => x.Id);
		var laboratories = (await _laboratoryRepo.GetAllAsync()).ToDictionary(x => x.Id);
		var users = await _userManager.Users.ToDictionaryAsync(x => x.Id);
		return rows.Select(item =>
		{
			users.TryGetValue(item.StudentId, out var student);
			equipment.TryGetValue(item.EquipmentId, out var asset);
			laboratories.TryGetValue(item.LaboratoryId, out var lab);
			return new ReservationRowViewModel
			{
				Id = item.Id,
				StudentName = student?.Name ?? "Unknown student",
				RegistrationNumber = student?.RollNo ?? string.Empty,
				EquipmentName = asset?.EquipmentName ?? "Unknown equipment",
				LaboratoryName = lab?.LaboratoryName ?? "Unknown laboratory",
				ReservationDate = item.ReservationDate,
				StartTime = item.StartTime,
				EndTime = item.EndTime,
				Quantity = item.Quantity,
				Status = item.Status
			};
		}).ToList();
	}

	private async Task<List<EquipmentLoanRowViewModel>> BuildLoanRowsAsync(IEnumerable<EquipmentLoan> loans)
	{
		var rows = loans.ToList();
		var equipment = (await _equipmentRepo.GetAllAsync()).ToDictionary(x => x.Id);
		var laboratories = (await _laboratoryRepo.GetAllAsync()).ToDictionary(x => x.Id);
		var users = await _userManager.Users.ToDictionaryAsync(x => x.Id);
		return rows.Select(item =>
		{
			users.TryGetValue(item.StudentId, out var student);
			equipment.TryGetValue(item.EquipmentId, out var asset);
			laboratories.TryGetValue(item.LaboratoryId, out var lab);
			return new EquipmentLoanRowViewModel
			{
				Id = item.Id,
				StudentName = student?.Name ?? "Unknown student",
				RegistrationNumber = student?.RollNo ?? string.Empty,
				EquipmentName = asset?.EquipmentName ?? "Unknown equipment",
				LaboratoryName = lab?.LaboratoryName ?? "Unknown laboratory",
				Quantity = item.Quantity,
				IssuedAt = item.IssuedAt,
				DueAt = item.DueAt,
				ReturnedAt = item.ReturnedAt,
				Status = GetLoanStatus(item)
			};
		}).ToList();
	}

	private async Task<List<MaintenanceRequestRowViewModel>> BuildMaintenanceRowsAsync(IEnumerable<MaintenanceRequest> requests)
	{
		var rows = requests.ToList();
		var equipment = (await _equipmentRepo.GetAllAsync()).ToDictionary(x => x.Id);
		var laboratories = (await _laboratoryRepo.GetAllAsync()).ToDictionary(x => x.Id);
		var users = await _userManager.Users.ToDictionaryAsync(x => x.Id);
		return rows.Select(item =>
		{
			users.TryGetValue(item.ReportedByUserId, out var reporter);
			equipment.TryGetValue(item.EquipmentId, out var asset);
			laboratories.TryGetValue(item.LaboratoryId, out var lab);
			return new MaintenanceRequestRowViewModel
			{
				Id = item.Id,
				EquipmentName = asset?.EquipmentName ?? "Unknown equipment",
				LaboratoryName = lab?.LaboratoryName ?? "Unknown laboratory",
				ReporterName = reporter?.Name ?? "Unknown user",
				DamageType = item.DamageType,
				Description = item.Description,
				ReportedAt = item.ReportedAt,
				Priority = item.Priority,
				Status = item.Status
			};
		}).ToList();
	}

	private static string GetLoanStatus(EquipmentLoan loan) => loan.ReturnedAt != null
		? "Returned"
		: loan.DueAt.Date < DateTime.Today ? "Overdue" : WorkflowStatuses.Issued;

	private static bool IsUsable(string? condition) => condition is not null &&
		(condition.Equals("Available", StringComparison.OrdinalIgnoreCase) ||
		 condition.Equals("Good", StringComparison.OrdinalIgnoreCase) ||
		 condition.Equals("Fair", StringComparison.OrdinalIgnoreCase));
}
