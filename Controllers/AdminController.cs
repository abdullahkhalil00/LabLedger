using Microsoft.AspNetCore.Mvc;
using LabRepo;
using Laboratory;
using Equipmentnamespace;

public class AdminController : Controller
{
    private readonly IGenericRepo<LaboratoryModel> _labRepo;
    private readonly IGenericRepo<EquipmentCatalog> _equipmentRepo;
    private readonly IGenericRepo<ApplicationUser> _userRepo;

    public AdminController(
        IGenericRepo<LaboratoryModel> labrepo,
        IGenericRepo<EquipmentCatalog> equipmentRepo,
        IGenericRepo<ApplicationUser> userRepo)
    {
        _labRepo = labrepo;
        _equipmentRepo = equipmentRepo;
        _userRepo = userRepo;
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

    public IActionResult Categories() => View();

    // GET Users
    [HttpGet]
    public async Task<IActionResult> Users()
    {
        var users = await _userRepo.GetAllAsync();

        return View(users);
    }

    public IActionResult Reports() => View();
}