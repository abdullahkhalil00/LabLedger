using Microsoft.AspNetCore.Mvc;
using LabRepo;
using Laboratory;
using Equipmentnamespace;
using CategoryModel;
using LabLedger.Models;
using LabLedger.Data;
using LabLedger.Models.Workflows;
using LabLedger.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly IGenericRepo<LaboratoryModel> _labRepo;
    private readonly IGenericRepo<EquipmentCatalog> _equipmentRepo;
    private readonly IGenericRepo<Category> _categoryRepo;
    private readonly IGenericRepo<LabAssistantAssignment> _assignmentRepo;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly ApplicationDbContext _context;
    public AdminController(
        IGenericRepo<LaboratoryModel> labrepo,
        IGenericRepo<EquipmentCatalog> equipmentRepo,
        IGenericRepo<Category> categoryRepo,
        IGenericRepo<LabAssistantAssignment> assignmentRepo,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        ApplicationDbContext context)
    {
        _labRepo = labrepo;
        _equipmentRepo = equipmentRepo;
        _categoryRepo = categoryRepo;
        _assignmentRepo = assignmentRepo;
        _userManager = userManager;
        _roleManager = roleManager;
        _context = context;
    }

    public async Task<IActionResult> Dashboard()
    {
        var students = await _userManager.GetUsersInRoleAsync("User");
        var assistants = await _userManager.GetUsersInRoleAsync("LabAssistant");
        var currentAdmin = await _userManager.GetUserAsync(User);
        var equipment = await _context.EquipmentCatalogs.AsNoTracking().ToListAsync();
        var activeLoans = await _context.EquipmentLoans.AsNoTracking()
            .Where(loan => loan.ReturnedAt == null)
            .Select(loan => loan.EquipmentId)
            .Distinct()
            .ToListAsync();
        var issuedEquipmentIds = activeLoans.ToHashSet();
        var maintenanceEquipment = equipment.Count(item => !IsUsable(item.Condition));
        var issuedEquipment = equipment.Count(item =>
            IsUsable(item.Condition) && issuedEquipmentIds.Contains(item.Id));
        var availableEquipment = equipment.Count(item =>
            IsUsable(item.Condition) && !issuedEquipmentIds.Contains(item.Id));

        var recentReservations = await _context.EquipmentReservations.AsNoTracking()
            .OrderByDescending(reservation => reservation.RequestedAtUtc)
            .Take(5)
            .ToListAsync();
        var usersById = await _userManager.Users.AsNoTracking().ToDictionaryAsync(user => user.Id);
        var equipmentById = equipment.ToDictionary(item => item.Id);
        var laboratoriesById = await _context.Laboratories.AsNoTracking()
            .ToDictionaryAsync(laboratory => laboratory.Id);

        var reservationRows = recentReservations.Select(reservation => new ReservationRowViewModel
        {
            Id = reservation.Id,
            StudentName = usersById.TryGetValue(reservation.StudentId, out var student)
                ? student.Name
                : "Unknown student",
            RegistrationNumber = student?.RollNo ?? string.Empty,
            EquipmentName = equipmentById.TryGetValue(reservation.EquipmentId, out var reservedEquipment)
                ? reservedEquipment.EquipmentName ?? "Unknown equipment"
                : "Unknown equipment",
            LaboratoryName = laboratoriesById.TryGetValue(reservation.LaboratoryId, out var laboratory)
                ? laboratory.LaboratoryName
                : "Unknown laboratory",
            ReservationDate = reservation.ReservationDate,
            StartTime = reservation.StartTime,
            EndTime = reservation.EndTime,
            Quantity = reservation.Quantity,
            Status = reservation.Status
        }).ToList();

        var recentLoans = await _context.EquipmentLoans.AsNoTracking()
            .OrderByDescending(loan => loan.ReturnedAt ?? loan.IssuedAt)
            .Take(5)
            .ToListAsync();
        var recentMaintenance = await _context.MaintenanceRequests.AsNoTracking()
            .OrderByDescending(request => request.ReportedAt)
            .Take(5)
            .ToListAsync();
        var activities = new List<(DateTime OccurredAt, AdminDashboardActivityViewModel Activity)>();

        foreach (var loan in recentLoans)
        {
            var returned = loan.ReturnedAt.HasValue;
            var studentName = usersById.TryGetValue(loan.StudentId, out var loanStudent)
                ? loanStudent.Name
                : "Unknown student";
            var equipmentName = equipmentById.TryGetValue(loan.EquipmentId, out var loanEquipment)
                ? loanEquipment.EquipmentName ?? "Unknown equipment"
                : "Unknown equipment";
            var occurredAt = loan.ReturnedAt ?? loan.IssuedAt;
            activities.Add((occurredAt, new AdminDashboardActivityViewModel
            {
                Icon = returned ? "bi-arrow-return-left" : "bi-box-arrow-up",
                Title = $"{equipmentName} {(returned ? "returned" : "issued")}",
                Detail = $"{studentName} · {occurredAt.ToLocalTime():dd MMM yyyy h:mm tt}",
                Status = returned ? "Returned" : "Issued"
            }));
        }

        foreach (var request in recentMaintenance)
        {
            var reporterName = usersById.TryGetValue(request.ReportedByUserId, out var reporter)
                ? reporter.Name
                : "Unknown user";
            var equipmentName = equipmentById.TryGetValue(request.EquipmentId, out var reportedEquipment)
                ? reportedEquipment.EquipmentName ?? "Unknown equipment"
                : "Unknown equipment";
            activities.Add((request.ReportedAt, new AdminDashboardActivityViewModel
            {
                Icon = "bi-exclamation-triangle",
                Title = $"{equipmentName} maintenance reported",
                Detail = $"{reporterName} · {request.ReportedAt.ToLocalTime():dd MMM yyyy h:mm tt}",
                Status = request.Status
            }));
        }

        var activeReservationCount = await _context.EquipmentReservations.AsNoTracking()
            .CountAsync(reservation => reservation.Status == WorkflowStatuses.Pending ||
                                       reservation.Status == WorkflowStatuses.Approved);
        var pendingMaintenanceCount = await _context.MaintenanceRequests.AsNoTracking()
            .CountAsync(request => request.Status != WorkflowStatuses.Completed);

        return View(new AdminDashboardViewModel
        {
            AdminName = string.IsNullOrWhiteSpace(currentAdmin?.Name)
                ? currentAdmin?.UserName ?? "Administrator"
                : currentAdmin.Name,
            TotalStudents = students.Count,
            LabAssistantCount = assistants.Count,
            LaboratoryCount = await _context.Laboratories.CountAsync(),
            TotalEquipment = equipment.Count,
            ActiveReservationCount = activeReservationCount,
            PendingMaintenanceCount = pendingMaintenanceCount,
            IssuedEquipment = issuedEquipment,
            MaintenanceEquipment = maintenanceEquipment,
            AvailableEquipment = availableEquipment,
            RecentReservations = reservationRows,
            RecentEquipmentActivity = activities
                .OrderByDescending(item => item.OccurredAt)
                .Take(5)
                .Select(item => item.Activity)
                .ToList()
        });
    }

    private static bool IsUsable(string? condition) => condition is not null &&
        (condition.Equals("Available", StringComparison.OrdinalIgnoreCase) ||
         condition.Equals("Good", StringComparison.OrdinalIgnoreCase) ||
         condition.Equals("Fair", StringComparison.OrdinalIgnoreCase));

    // GET Laboratories
    [HttpGet]
    public async Task<IActionResult> Laboratories()
    {
        var laboratories = await _labRepo.GetAllAsync();
        var assistants = await _userManager.GetUsersInRoleAsync("LabAssistant");
        var applicants = await _userManager.Users
            .Where(user => user.AppliedForLabAssistant)
            .ToListAsync();
        var eligibleAssistants = assistants.Concat(applicants)
            .DistinctBy(user => user.Id)
            .OrderBy(user => user.Name)
            .ToList();
        ViewBag.LabAssistants = eligibleAssistants;
        ViewBag.HasLabAssistantOptions = eligibleAssistants.Count > 0;

        return View(laboratories);
    }

    // CREATE Laboratory
    [HttpPost]
    public async Task<IActionResult> Laboratories(
        string name,
        string location,
        string labcode,
        string labassistant,
        string description,
        bool status)
    {
        var assistant = await FindLabAssistantAsync(labassistant);
        if (!string.IsNullOrWhiteSpace(labassistant) && assistant == null)
            return BadRequest(new { success = false, message = "Select a valid lab assistant." });

        var laboratory = new LaboratoryModel
        {
            LaboratoryName = name,
            Location = location,
            Labcode = labcode,
            Description = description,
            Status = status,
            LabAssistant = assistant?.Email ?? string.Empty
        };

        await _labRepo.AddSync(laboratory);
        await _labRepo.SaveAsync();
        await SyncAssistantAssignmentAsync(laboratory.Id, assistant);

        return Json(new
        {
            success = true,
            message = "Laboratory created successfully"
        });
    }

    // UPDATE Laboratory
    [HttpPost]
    public async Task<IActionResult> UpdateLaboratory(
        int id,
        string name,
        string location,
        string labcode,
        string labassistant,
        string description,
        bool status)
    {
        var laboratory = await _labRepo.GetByIdAsync(id);

        if (laboratory == null)
            return NotFound();

        var assistant = await FindLabAssistantAsync(labassistant);
        if (!string.IsNullOrWhiteSpace(labassistant) && assistant == null)
            return BadRequest(new { success = false, message = "Select a valid lab assistant." });

        laboratory.LaboratoryName = name;
        laboratory.Location = location;
        laboratory.Labcode = labcode;
        laboratory.LabAssistant = assistant?.Email ?? string.Empty;
        laboratory.Description = description;
        laboratory.Status = status;

        _labRepo.Update(laboratory);
        await _labRepo.SaveAsync();
        await SyncAssistantAssignmentAsync(laboratory.Id, assistant);

        return Json(new
        {
            success = true,
            message = "Laboratory updated successfully"
        });
    }

    // DELETE Laboratory
    [HttpPost]
    public async Task<IActionResult> DeleteLaboratory(int id)
    {
        var laboratory = await _context.Laboratories.FindAsync(id);

        if (laboratory == null)
            return NotFound(new { success = false, message = "Laboratory not found." });

        var reservations = await _context.EquipmentReservations
            .Where(reservation => reservation.LaboratoryId == id)
            .ToListAsync();
        var reservationIds = reservations.Select(reservation => reservation.Id).ToList();
        var loans = await _context.EquipmentLoans
            .Where(loan => loan.LaboratoryId == id ||
                           (loan.ReservationId.HasValue && reservationIds.Contains(loan.ReservationId.Value)))
            .ToListAsync();
        var maintenanceRequests = await _context.MaintenanceRequests
            .Where(request => request.LaboratoryId == id)
            .ToListAsync();
        var assignments = await _context.LabAssistantAssignments
            .Where(assignment => assignment.LaboratoryId == id)
            .ToListAsync();
        var assignedEquipment = await _context.EquipmentCatalogs
            .Where(equipment => equipment.LaboratoryId == id)
            .ToListAsync();

        foreach (var equipment in assignedEquipment)
        {
            equipment.LaboratoryId = null;
            equipment.labname = null;
        }

        _context.EquipmentLoans.RemoveRange(loans);
        _context.EquipmentReservations.RemoveRange(reservations);
        _context.MaintenanceRequests.RemoveRange(maintenanceRequests);
        _context.LabAssistantAssignments.RemoveRange(assignments);
        _context.Laboratories.Remove(laboratory);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                success = false,
                message = "The laboratory could not be deleted because related records still exist. Refresh the page and try again."
            });
        }

        return Json(new
        {
            success = true,
            message = "Laboratory deleted. Its assignments and workflow history were removed; assigned equipment was kept and unassigned."
        });
    }

    private async Task<ApplicationUser?> FindLabAssistantAsync(string? assistantIdentifier)
    {
        if (string.IsNullOrWhiteSpace(assistantIdentifier))
            return null;

        var assistants = await _userManager.GetUsersInRoleAsync("LabAssistant");
        var assistant = assistants.FirstOrDefault(user =>
            string.Equals(user.Email, assistantIdentifier.Trim(), StringComparison.OrdinalIgnoreCase) ||
            string.Equals(user.Name, assistantIdentifier.Trim(), StringComparison.OrdinalIgnoreCase));
        if (assistant != null)
            return assistant;

        var applicant = await _userManager.Users.FirstOrDefaultAsync(user =>
            user.AppliedForLabAssistant &&
            (string.Equals(user.Email, assistantIdentifier.Trim(), StringComparison.OrdinalIgnoreCase) ||
             string.Equals(user.Name, assistantIdentifier.Trim(), StringComparison.OrdinalIgnoreCase)));
        if (applicant == null)
            return null;

        var roleResult = await _userManager.AddToRoleAsync(applicant, "LabAssistant");
        return roleResult.Succeeded ? applicant : null;
    }

    private async Task SyncAssistantAssignmentAsync(int laboratoryId, ApplicationUser? assistant)
    {
        var currentAssignments = await _assignmentRepo.GetAllAsync(x => x.LaboratoryId == laboratoryId);
        foreach (var assignment in currentAssignments)
            _assignmentRepo.Delete(assignment);

        if (assistant != null)
        {
            await _assignmentRepo.AddSync(new LabAssistantAssignment
            {
                LabAssistantId = assistant.Id,
                LaboratoryId = laboratoryId
            });
        }

        await _assignmentRepo.SaveAsync();
    }

    // GET Equipment
    [HttpGet]
    public async Task<IActionResult> Equipment()
    {
        var equipment = await _equipmentRepo.GetAllAsync();
        ViewBag.Laboratories = await _labRepo.GetAllAsync();

        return View(equipment);
    }
    [HttpPost]
    public async Task<IActionResult> Equipment(
         string Category, 
         string EquipmentName, 
         string Condition, 
         string Description, 
         int Quantity,
         int? laboratoryId,
         string? labname
    )
    {
        if (Quantity < 1)
            return BadRequest(new { success = false, message = "Quantity must be at least 1." });

        var laboratory = laboratoryId.HasValue
            ? await _labRepo.GetByIdAsync(laboratoryId.Value)
            : null;
        if (laboratoryId.HasValue && laboratory == null)
            return BadRequest("The selected laboratory does not exist.");

        var EquipmentCatalog = new EquipmentCatalog
        {
            Category = Category,
            EquipmentName = EquipmentName,
            Condition = Condition,
            Description = Description,
            Quantity = Quantity,
            LaboratoryId = laboratory?.Id,
            labname = laboratory?.LaboratoryName ?? labname,
        };

        await _equipmentRepo.AddSync(EquipmentCatalog);
        await _equipmentRepo.SaveAsync();
        return Json(new
        {
            success = true,
            message = "Equipment added successfully"
        });
     }

    [HttpPost]
    public async Task<IActionResult> UpdateEquipment(
        int id,
        string? Category,
        string? EquipmentName,
        string? Condition,
        string? Description,
        int Quantity,
        int? laboratoryId,
        string? labname)
    {
        if (Quantity < 1)
            return BadRequest(new { success = false, message = "Quantity must be at least 1." });

        var equipment = await _equipmentRepo.GetByIdAsync(id);

        if (equipment == null)
            return NotFound();

        var laboratory = laboratoryId.HasValue
            ? await _labRepo.GetByIdAsync(laboratoryId.Value)
            : null;
        if (laboratoryId.HasValue && laboratory == null)
            return BadRequest("The selected laboratory does not exist.");

        equipment.Category = Category;
        equipment.EquipmentName = EquipmentName;
        equipment.Condition = Condition;
        equipment.Description = Description;
        equipment.Quantity = Quantity;
        equipment.LaboratoryId = laboratory?.Id;
        equipment.labname = laboratory?.LaboratoryName ?? labname;

        _equipmentRepo.Update(equipment);
        await _equipmentRepo.SaveAsync();

        return Json(new
        {
            success = true,
            message = "Equipment updated successfully"
        });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteEquipment(int id)
    {
        var equipment = await _context.EquipmentCatalogs.FindAsync(id);

        if (equipment == null)
            return NotFound(new { success = false, message = "Equipment not found." });

        var reservations = await _context.EquipmentReservations
            .Where(reservation => reservation.EquipmentId == id)
            .ToListAsync();
        var reservationIds = reservations.Select(reservation => reservation.Id).ToList();
        var loans = await _context.EquipmentLoans
            .Where(loan => loan.EquipmentId == id ||
                           (loan.ReservationId.HasValue && reservationIds.Contains(loan.ReservationId.Value)))
            .ToListAsync();
        var maintenanceRequests = await _context.MaintenanceRequests
            .Where(request => request.EquipmentId == id)
            .ToListAsync();

        _context.EquipmentLoans.RemoveRange(loans);
        _context.EquipmentReservations.RemoveRange(reservations);
        _context.MaintenanceRequests.RemoveRange(maintenanceRequests);
        _context.EquipmentCatalogs.Remove(equipment);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                success = false,
                message = "The equipment could not be deleted because related records still exist. Refresh the page and try again."
            });
        }

        return Json(new
        {
            success = true,
            message = "Equipment and its reservation, loan, and maintenance history were deleted successfully."
        });
    }

    [HttpGet]
    public async Task<IActionResult> Categories()
    {
        var categories = await _categoryRepo.GetAllAsync();
        return View(categories);
    }

    [HttpPost]
    public async Task<IActionResult> Categories(string categoryName, string categoryDescription)
    {
        var category = new Category
        {
            categoryName = categoryName,
            categoryDescription = categoryDescription
        };

        await _categoryRepo.AddSync(category);
        await _categoryRepo.SaveAsync();

        return Json(new { success = true, message = "Category added successfully" });
    }

    [HttpPost]
    public async Task<IActionResult> UpdateCategory(int id, string categoryName, string categoryDescription)
    {
        var category = await _categoryRepo.GetByIdAsync(id);

        if (category == null)
            return NotFound();

        category.categoryName = categoryName;
        category.categoryDescription = categoryDescription;

        _categoryRepo.Update(category);
        await _categoryRepo.SaveAsync();

        return Json(new { success = true, message = "Category updated successfully" });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var category = await _categoryRepo.GetByIdAsync(id);

        if (category == null)
            return NotFound();

        _categoryRepo.Delete(category);
        await _categoryRepo.SaveAsync();

        return Json(new { success = true, message = "Category deleted successfully" });
    }
    
    // GET Users
    [HttpGet]
    public async Task<IActionResult> Users()
    {
        var users = await _userManager.Users
            .OrderBy(user => user.Name)
            .ToListAsync();
        var userRows = new List<AdminUserViewModel>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            userRows.Add(new AdminUserViewModel
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                UserName = user.UserName,
                RollNo = user.RollNo,
                Department = user.Department,
                Program = user.Program,
                PhoneNumber = user.PhoneNumber,
                EmailConfirmed = user.EmailConfirmed,
                AppliedForLabAssistant = user.AppliedForLabAssistant,
                Roles = roles.ToList()
            });
        }

        var model = new AdminUsersViewModel
        {
            Users = userRows,
            AvailableRoles = await _roleManager.Roles
                .Select(role => role.Name!)
                .OrderBy(role => role)
                .ToListAsync()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateUserRole(string userId, string role)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(role) || !await _roleManager.RoleExistsAsync(role))
            return BadRequest("The selected role is not valid.");

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (!currentRoles.Contains(role))
        {
            var addResult = await _userManager.AddToRoleAsync(user, role);
            if (!addResult.Succeeded)
                return BadRequest(string.Join(" ", addResult.Errors.Select(error => error.Description)));
        }

        var rolesToRemove = currentRoles.Where(currentRole => currentRole != role).ToList();
        if (rolesToRemove.Count > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, rolesToRemove);
            if (!removeResult.Succeeded)
                return BadRequest(string.Join(" ", removeResult.Errors.Select(error => error.Description)));
        }

        return RedirectToAction(nameof(Users));
    }

    public async Task<IActionResult> Reports()
    {
        var equipment = await _context.EquipmentCatalogs.AsNoTracking().ToListAsync();
        var issuedEquipmentIds = await _context.EquipmentLoans.AsNoTracking()
            .Where(loan => loan.ReturnedAt == null)
            .Select(loan => loan.EquipmentId)
            .Distinct()
            .ToListAsync();
        var issuedEquipmentIdSet = issuedEquipmentIds.ToHashSet();
        var reservations = await _context.EquipmentReservations.AsNoTracking().ToListAsync();
        var maintenanceRequests = await _context.MaintenanceRequests.AsNoTracking().ToListAsync();
        var currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var firstMonth = currentMonth.AddMonths(-5);
        var monthlyReservations = reservations
            .Where(reservation => reservation.ReservationDate >= firstMonth && reservation.ReservationDate < currentMonth.AddMonths(1))
            .GroupBy(reservation => new DateTime(reservation.ReservationDate.Year, reservation.ReservationDate.Month, 1))
            .ToDictionary(group => group.Key, group => group.Count());

        return View(new AdminReportsViewModel
        {
            TotalEquipment = equipment.Count,
            TotalReservations = reservations.Count,
            IssuedQuantity = await _context.EquipmentLoans.AsNoTracking()
                .Where(loan => loan.ReturnedAt == null)
                .SumAsync(loan => (int?)loan.Quantity) ?? 0,
            MaintenanceRequestCount = maintenanceRequests.Count,
            MaintenanceEquipmentCount = equipment.Count(item => !IsUsable(item.Condition)),
            IssuedEquipmentCount = equipment.Count(item =>
                IsUsable(item.Condition) && issuedEquipmentIdSet.Contains(item.Id)),
            AvailableEquipmentCount = equipment.Count(item =>
                IsUsable(item.Condition) && !issuedEquipmentIdSet.Contains(item.Id)),
            ApprovedReservationCount = reservations.Count(item => item.Status == WorkflowStatuses.Approved),
            PendingReservationCount = reservations.Count(item => item.Status == WorkflowStatuses.Pending),
            RejectedReservationCount = reservations.Count(item => item.Status == WorkflowStatuses.Rejected),
            MonthlyReservations = Enumerable.Range(0, 6)
                .Select(offset => firstMonth.AddMonths(offset))
                .Select(month => new MonthlyReservationReportViewModel
                {
                    Month = month.ToString("MMM"),
                    ReservationCount = monthlyReservations.GetValueOrDefault(month)
                })
                .ToList(),
            PendingMaintenanceCount = maintenanceRequests.Count(item => item.Status == WorkflowStatuses.Pending),
            InProgressMaintenanceCount = maintenanceRequests.Count(item => item.Status == WorkflowStatuses.InProgress),
            CompletedMaintenanceCount = maintenanceRequests.Count(item => item.Status == WorkflowStatuses.Completed)
        });
    }
}