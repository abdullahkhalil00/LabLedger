using LabLedger.Repositories;
using Microsoft.AspNetCore.Mvc;
using Equipmentnamespace;
using Microsoft.AspNetCore.Authorization;
namespace LabLedger.Controllers
{
    // [Authorize]
    public class StudentController : Controller
    {
private readonly IGenericRepo<EquipmentCatalog> _equipmentRepo;
         public StudentController(IGenericRepo<EquipmentCatalog> equipmentCatalog)
         {
             _equipmentRepo = equipmentCatalog;
         }

        public IActionResult Dashboard() => View("Dashbord");

        public IActionResult Dashbord()
        {
            return View();
        }

        public async Task<IActionResult> Equipment()
        {
            var result = await _equipmentRepo.GetAllAsync();
            return View(result);
        }

        public IActionResult EquipmentDetails(int? id) => View();

        public IActionResult EquipmentDetail(int? id) =>
            RedirectToAction(nameof(EquipmentDetails), new { id });

        public IActionResult MyReservations() => View();

        public IActionResult MyBorrowedEquipment() => View();

        public IActionResult ReportDamage() => View();

        public IActionResult Profile() => View();
    }
}