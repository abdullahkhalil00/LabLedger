using LabLedger.Repositories;
using Microsoft.AspNetCore.Mvc;
using Equipmentnamespace;
using Laboratory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using LabLedger.Models.ViewModels;
using LabLedger.Models.Workflows;

namespace LabLedger.Controllers
{
    [Authorize(Roles = "User")]
    public class StudentController : Controller
    {
        private readonly IGenericRepo<EquipmentCatalog> _equipmentRepo;
        private readonly IGenericRepo<LaboratoryModel> _laboratoryRepo;
        private readonly IGenericRepo<EquipmentReservation> _reservationRepo;
        private readonly IGenericRepo<EquipmentLoan> _loanRepo;
        private readonly IGenericRepo<MaintenanceRequest> _maintenanceRepo;
        private readonly UserManager<ApplicationUser> _userManager;

        public StudentController(
            IGenericRepo<EquipmentCatalog> equipmentCatalog,
            IGenericRepo<LaboratoryModel> laboratoryRepo,
            IGenericRepo<EquipmentReservation> reservationRepo,
            IGenericRepo<EquipmentLoan> loanRepo,
            IGenericRepo<MaintenanceRequest> maintenanceRepo,
            UserManager<ApplicationUser> userManager)
        {
            _equipmentRepo = equipmentCatalog;
            _laboratoryRepo = laboratoryRepo;
            _reservationRepo = reservationRepo;
            _loanRepo = loanRepo;
            _maintenanceRepo = maintenanceRepo;
            _userManager = userManager;
        }

        public async Task<IActionResult> Dashboard() => await Dashbord();

        public async Task<IActionResult> Dashbord()
        {
            var userId = _userManager.GetUserId(User)!;
            var student = await _userManager.GetUserAsync(User);
            var equipment = (await _equipmentRepo.GetAllAsync()).ToList();
            var reservations = (await _reservationRepo.GetAllAsync(x => x.StudentId == userId))
                .OrderByDescending(x => x.RequestedAtUtc).ToList();
            var loans = (await _loanRepo.GetAllAsync(x => x.StudentId == userId && x.ReturnedAt == null))
                .OrderBy(x => x.DueAt).ToList();
            var activeLoans = await _loanRepo.GetAllAsync(x => x.ReturnedAt == null);

            return View("Dashbord", new StudentDashboardViewModel
            {
                StudentName = student?.Name ?? User.Identity?.Name ?? "Student",
                AvailableEquipmentCount = equipment.Where(item => IsUsable(item.Condition)).Sum(item => Math.Max(0, item.Quantity - activeLoans
                    .Where(loan => loan.EquipmentId == item.Id).Sum(loan => loan.Quantity))),
                ActiveReservationCount = reservations.Count(x => x.Status is WorkflowStatuses.Pending or WorkflowStatuses.Approved),
                BorrowedEquipmentCount = loans.Sum(x => x.Quantity),
                PendingReservationCount = reservations.Count(x => x.Status == WorkflowStatuses.Pending),
                RecentReservations = await BuildReservationRowsAsync(reservations.Take(5)),
                ActiveLoans = await BuildLoanRowsAsync(loans.Take(5))
            });
        }

        public async Task<IActionResult> Equipment()
        {
            var equipment = await _equipmentRepo.GetAllAsync();
            var activeLoans = await _loanRepo.GetAllAsync(x => x.ReturnedAt == null);
            return View(new StudentEquipmentViewModel
            {
                Items = equipment.Select(item => new EquipmentCatalogItemViewModel
                {
                    Equipment = item,
                    AvailableQuantity = Math.Max(0, item.Quantity - activeLoans
                        .Where(loan => loan.EquipmentId == item.Id).Sum(loan => loan.Quantity)),
                    IsUsable = IsUsable(item.Condition)
                }).ToList()
            });
        }

        [HttpGet]
        public async Task<IActionResult> EquipmentDetails(int? id)
        {
            if (id == null)
                return NotFound();

            var equipment = await _equipmentRepo.GetByIdAsync(id.Value);
            if (equipment == null)
                return NotFound();

            return View(await BuildEquipmentDetailsAsync(equipment));
        }

        public IActionResult EquipmentDetail(int? id) =>
            RedirectToAction(nameof(EquipmentDetails), new { id });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateReservation(ReservationInputViewModel input)
        {
            var equipment = await _equipmentRepo.GetByIdAsync(input.EquipmentId);
            var laboratory = await _laboratoryRepo.GetByIdAsync(input.LaboratoryId);
            if (equipment == null || laboratory == null || !laboratory.Status)
                return NotFound();

            if (input.ReservationDate.Date < DateTime.Today)
                ModelState.AddModelError(nameof(input.ReservationDate), "Choose today or a future date.");

            var matchingLaboratory = equipment.LaboratoryId.HasValue
                ? await _laboratoryRepo.GetByIdAsync(equipment.LaboratoryId.Value)
                : string.IsNullOrWhiteSpace(equipment.labname)
                ? null
                : (await _laboratoryRepo.GetAllAsync(x => x.LaboratoryName == equipment.labname)).FirstOrDefault();
            if (matchingLaboratory != null && matchingLaboratory.Id != laboratory.Id)
                ModelState.AddModelError(nameof(input.LaboratoryId), "Choose the laboratory where this equipment is allocated.");

            if (!IsUsable(equipment.Condition))
                ModelState.AddModelError(string.Empty, "This equipment is not currently available for reservation.");

            var overlappingReservations = await _reservationRepo.GetAllAsync(x =>
                x.EquipmentId == equipment.Id &&
                x.LaboratoryId == laboratory.Id &&
                x.ReservationDate == input.ReservationDate.Date &&
                (x.Status == WorkflowStatuses.Pending || x.Status == WorkflowStatuses.Approved) &&
                x.StartTime < input.EndTime && x.EndTime > input.StartTime);
            var activeLoans = await _loanRepo.GetAllAsync(x =>
                x.EquipmentId == equipment.Id && x.ReturnedAt == null);
            var available = equipment.Quantity - activeLoans.Sum(x => x.Quantity) - overlappingReservations.Sum(x => x.Quantity);
            if (input.Quantity > available)
                ModelState.AddModelError(nameof(input.Quantity), "The requested quantity is not available for that time slot.");

            if (!ModelState.IsValid)
                return View("EquipmentDetails", await BuildEquipmentDetailsAsync(equipment, input));

            await _reservationRepo.AddSync(new EquipmentReservation
            {
                StudentId = _userManager.GetUserId(User)!,
                EquipmentId = equipment.Id,
                LaboratoryId = laboratory.Id,
                ReservationDate = input.ReservationDate.Date,
                StartTime = input.StartTime,
                EndTime = input.EndTime,
                Quantity = input.Quantity,
                Status = WorkflowStatuses.Pending,
                RequestedAtUtc = DateTime.UtcNow
            });
            await _reservationRepo.SaveAsync();
            TempData["SuccessMessage"] = "Reservation request submitted.";
            return RedirectToAction(nameof(MyReservations));
        }

        [HttpGet]
        public async Task<IActionResult> MyReservations()
        {
            var userId = _userManager.GetUserId(User)!;
            var reservations = (await _reservationRepo.GetAllAsync(x => x.StudentId == userId))
                .OrderByDescending(x => x.RequestedAtUtc).ToList();
            return View(new StudentReservationsViewModel
            {
                Reservations = await BuildReservationRowsAsync(reservations)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelReservation(int id)
        {
            var reservation = await _reservationRepo.GetByIdAsync(id);
            if (reservation == null || reservation.StudentId != _userManager.GetUserId(User))
                return NotFound();
            if (reservation.Status != WorkflowStatuses.Pending)
                return BadRequest("Only pending reservations can be cancelled.");

            reservation.Status = "Cancelled";
            _reservationRepo.Update(reservation);
            await _reservationRepo.SaveAsync();
            TempData["SuccessMessage"] = "Reservation cancelled.";
            return RedirectToAction(nameof(MyReservations));
        }

        [HttpGet]
        public async Task<IActionResult> MyBorrowedEquipment()
        {
            var userId = _userManager.GetUserId(User)!;
            var loans = (await _loanRepo.GetAllAsync(x => x.StudentId == userId))
                .OrderByDescending(x => x.IssuedAt).ToList();
            return View(new StudentLoansViewModel
            {
                Loans = await BuildLoanRowsAsync(loans)
            });
        }

        [HttpGet]
        public async Task<IActionResult> ReportDamage()
        {
            return View(await BuildDamageReportPageAsync(new MaintenanceReportInputViewModel()));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReportDamage(MaintenanceReportInputViewModel input)
        {
            var equipment = await _equipmentRepo.GetByIdAsync(input.EquipmentId);
            var laboratory = await _laboratoryRepo.GetByIdAsync(input.LaboratoryId);
            if (equipment == null || laboratory == null || !laboratory.Status)
                return NotFound();

            if (!string.IsNullOrWhiteSpace(equipment.labname))
            {
                var matchingLab = (await _laboratoryRepo.GetAllAsync(x => x.LaboratoryName == equipment.labname)).FirstOrDefault();
                if (matchingLab != null && matchingLab.Id != laboratory.Id)
                    ModelState.AddModelError(nameof(input.LaboratoryId), "Choose the laboratory where this equipment is allocated.");
            }

            if (input.Image is { Length: > 5_242_880 })
                ModelState.AddModelError(nameof(input.Image), "The image must be 5 MB or smaller.");
            if (input.Image is { Length: > 0 } && input.Image.ContentType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) != true)
                ModelState.AddModelError(nameof(input.Image), "Upload an image file.");
            if (input.ReportedAt.Date > DateTime.Today)
                ModelState.AddModelError(nameof(input.ReportedAt), "The damage date cannot be in the future.");

            if (!ModelState.IsValid)
                return View(await BuildDamageReportPageAsync(input));

            byte[]? imageData = null;
            if (input.Image is { Length: > 0 })
            {
                await using var memory = new MemoryStream();
                await input.Image.CopyToAsync(memory);
                imageData = memory.ToArray();
            }

            await _maintenanceRepo.AddSync(new MaintenanceRequest
            {
                ReportedByUserId = _userManager.GetUserId(User)!,
                EquipmentId = equipment.Id,
                LaboratoryId = laboratory.Id,
                DamageType = input.DamageType,
                Description = input.Description,
                ReportedAt = input.ReportedAt.Date,
                ImageData = imageData,
                Priority = WorkflowStatuses.Medium,
                Status = WorkflowStatuses.Pending
            });
            await _maintenanceRepo.SaveAsync();
            TempData["SuccessMessage"] = "Damage report submitted to the laboratory team.";
            return RedirectToAction(nameof(ReportDamage));
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return NotFound();
            return View(new StudentProfilePageViewModel { Profile = ToProfileViewModel(user) });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(StudentProfileViewModel input)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return NotFound();
            if (!ModelState.IsValid)
                return View("Profile", new StudentProfilePageViewModel
                {
                    Profile = new StudentProfileViewModel
                    {
                        Name = input.Name,
                        RollNo = input.RollNo,
                        Department = input.Department,
                        Program = input.Program,
                        Email = user.Email ?? string.Empty
                    }
                });

            user.Name = input.Name.Trim();
            user.RollNo = input.RollNo.Trim();
            user.Department = input.Department.Trim();
            user.Program = input.Program.Trim();
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View("Profile", new StudentProfilePageViewModel
                {
                    Profile = new StudentProfileViewModel
                    {
                        Name = input.Name,
                        RollNo = input.RollNo,
                        Department = input.Department,
                        Program = input.Program,
                        Email = user.Email ?? string.Empty
                    }
                });
            }

            TempData["SuccessMessage"] = "Profile details updated.";
            return RedirectToAction(nameof(Profile));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordInputViewModel input)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return NotFound();
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = string.Join(" ", ModelState.Values
                    .SelectMany(value => value.Errors).Select(error => error.ErrorMessage));
                return RedirectToAction(nameof(Profile));
            }

            var result = await _userManager.ChangePasswordAsync(user, input.CurrentPassword, input.NewPassword);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded
                ? "Password updated."
                : string.Join(" ", result.Errors.Select(error => error.Description));
            return RedirectToAction(nameof(Profile));
        }

        private async Task<StudentEquipmentDetailsViewModel> BuildEquipmentDetailsAsync(
            EquipmentCatalog equipment,
            ReservationInputViewModel? input = null)
        {
            var laboratories = (await _laboratoryRepo.GetAllAsync(x => x.Status)).ToList();
            var activeLoans = await _loanRepo.GetAllAsync(x => x.EquipmentId == equipment.Id && x.ReturnedAt == null);
            var suggestedLab = equipment.LaboratoryId.HasValue
                ? laboratories.FirstOrDefault(x => x.Id == equipment.LaboratoryId.Value)
                : laboratories.FirstOrDefault(x =>
                string.Equals(x.LaboratoryName, equipment.labname, StringComparison.OrdinalIgnoreCase));
            return new StudentEquipmentDetailsViewModel
            {
                Equipment = equipment,
                Laboratories = laboratories,
                SuggestedLaboratoryId = suggestedLab?.Id,
                AvailableQuantity = Math.Max(0, equipment.Quantity - activeLoans.Sum(x => x.Quantity)),
                IsUsable = IsUsable(equipment.Condition),
                Input = input ?? new ReservationInputViewModel { EquipmentId = equipment.Id, Quantity = 1 }
            };
        }

        private async Task<DamageReportPageViewModel> BuildDamageReportPageAsync(MaintenanceReportInputViewModel input)
        {
            return new DamageReportPageViewModel
            {
                Equipment = (await _equipmentRepo.GetAllAsync()).ToList(),
                Laboratories = (await _laboratoryRepo.GetAllAsync(x => x.Status)).ToList(),
                Input = input
            };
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

        private static StudentProfileViewModel ToProfileViewModel(ApplicationUser user) => new()
        {
            Name = user.Name ?? string.Empty,
            RollNo = user.RollNo ?? string.Empty,
            Department = user.Department ?? string.Empty,
            Program = user.Program ?? string.Empty,
            Email = user.Email ?? string.Empty
        };

        private static string GetLoanStatus(EquipmentLoan loan) => loan.ReturnedAt != null
            ? "Returned"
            : loan.DueAt.Date < DateTime.Today ? "Overdue" : WorkflowStatuses.Issued;

        private static bool IsUsable(string? condition) => condition is not null &&
            (condition.Equals("Available", StringComparison.OrdinalIgnoreCase) ||
             condition.Equals("Good", StringComparison.OrdinalIgnoreCase) ||
             condition.Equals("Fair", StringComparison.OrdinalIgnoreCase));
    }
}