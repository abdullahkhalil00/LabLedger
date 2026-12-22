using Microsoft.AspNetCore.Mvc;
using LabRepo;
using Laboratory;
using Equipmentnamespace;
using CategoryModel;
using LabLedger.Models;
using LabLedger.Models.Workflows;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

// [Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly IGenericRepo<LaboratoryModel> _labRepo;
    private readonly IGenericRepo<EquipmentCatalog> _equipmentRepo;
    private readonly IGenericRepo<Category> _categoryRepo;
    private readonly IGenericRepo<LabAssistantAssignment> _assignmentRepo;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    public AdminController(
        IGenericRepo<LaboratoryModel> labrepo,
        IGenericRepo<EquipmentCatalog> equipmentRepo,
        IGenericRepo<Category> categoryRepo,
        IGenericRepo<LabAssistantAssignment> assignmentRepo,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        _labRepo = labrepo;
        _equipmentRepo = equipmentRepo;
        _categoryRepo = categoryRepo;
        _assignmentRepo = assignmentRepo;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public IActionResult Dashboard() => View();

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
        var laboratory = await _labRepo.GetByIdAsync(id);

        if (laboratory == null)
            return NotFound();

        _labRepo.Delete(laboratory);
        await _labRepo.SaveAsync();

        return Json(new
        {
            success = true,
            message = "Laboratory deleted successfully"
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
        var equipment = await _equipmentRepo.GetByIdAsync(id);

        if (equipment == null)
            return NotFound();

        _equipmentRepo.Delete(equipment);
        await _equipmentRepo.SaveAsync();

        return Json(new
        {
            success = true,
            message = "Equipment deleted successfully"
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

    public IActionResult Reports() => View();
}