using Microsoft.AspNetCore.Mvc;
using LabRepo;
using Laboratory;
using Equipmentnamespace;
using CategoryModel;
public class AdminController : Controller
{
    private readonly IGenericRepo<LaboratoryModel> _labRepo;
    private readonly IGenericRepo<EquipmentCatalog> _equipmentRepo;
    private readonly IGenericRepo<ApplicationUser> _userRepo;
    private readonly IGenericRepo<Category> _categoryRepo;
    public AdminController(
        IGenericRepo<LaboratoryModel> labrepo,
        IGenericRepo<EquipmentCatalog> equipmentRepo,
        IGenericRepo<ApplicationUser> userRepo,
        IGenericRepo<Category> categoryRepo)
    {
        _labRepo = labrepo;
        _equipmentRepo = equipmentRepo;
        _userRepo = userRepo;
        _categoryRepo = categoryRepo;
    }

    public IActionResult Dashboard() => View();

    // GET Laboratories
    [HttpGet]
    public async Task<IActionResult> Laboratories()
    {
        var laboratories = await _labRepo.GetAllAsync();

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
        var laboratory = new LaboratoryModel
        {
            LaboratoryName = name,
            Location = location,
            Labcode = labcode,
            Description = description,
            Status = status,
            LabAssistant = labassistant
        };

        await _labRepo.AddSync(laboratory);
        await _labRepo.SaveAsync();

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

        laboratory.LaboratoryName = name;
        laboratory.Location = location;
        laboratory.Labcode = labcode;
        laboratory.LabAssistant = labassistant;
        laboratory.Description = description;
        laboratory.Status = status;

        _labRepo.Update(laboratory);
        await _labRepo.SaveAsync();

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

    // GET Equipment
    [HttpGet]
    public async Task<IActionResult> Equipment()
    {
        var equipment = await _equipmentRepo.GetAllAsync();

        return View(equipment);
    }
    [HttpPost]
    public async Task<IActionResult> Equipment(
         string Category, 
         string EquipmentName, 
         string Condition, 
         string Description, 
         int Quantity,
         string labname
    )
    {
        var EquipmentCatalog = new EquipmentCatalog
        {
            Category = Category,
            EquipmentName = EquipmentName,
            Condition = Condition,
            Description = Description,
            Quantity = Quantity,
            labname = labname,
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
        string? labname)
    {
        var equipment = await _equipmentRepo.GetByIdAsync(id);

        if (equipment == null)
            return NotFound();

        equipment.Category = Category;
        equipment.EquipmentName = EquipmentName;
        equipment.Condition = Condition;
        equipment.Description = Description;
        equipment.Quantity = Quantity;
        equipment.labname = labname;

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
        var users = await _userRepo.GetAllAsync();

        return View(users);
    }

    public IActionResult Reports() => View();
}