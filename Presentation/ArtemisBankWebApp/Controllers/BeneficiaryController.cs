using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.ViewModels.BeneficiaryVM;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Presentation.WebApp.Controllers
{
    [Authorize(Roles = "Cliente")]
    public class BeneficiaryController : Controller
    {
        private readonly IBeneficiaryService _beneficiaryService;

        public BeneficiaryController(IBeneficiaryService beneficiaryService)
        {
            _beneficiaryService = beneficiaryService;
        }

        public async Task<IActionResult> Index()
        {
            var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var beneficiaries = await _beneficiaryService.GetAllByClientIdAsync(clientId!);
            return View(beneficiaries);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BeneficiarySaveViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Datos inválidos. Revise el número de cuenta ingresado.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                await _beneficiaryService.CreateAsync(model, clientId!);
                TempData["SuccessMessage"] = "Beneficiario agregado correctamente.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            try
            {
                var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                await _beneficiaryService.DeleteAsync(id, clientId!);
                TempData["SuccessMessage"] = "Beneficiario eliminado correctamente.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Ocurrió un error al intentar eliminar el beneficiario.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}