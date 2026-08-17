using ArtemisBankLogic.ViewModels.BeneficiaryVM;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading.Tasks;
using System;
using ArtemisBankLogic.Interfaces.Services.Client;

namespace ArtemisBankWebApp.Controllers.Client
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
            var response = await _beneficiaryService.GetAllByClientIdAsync(clientId!);

            // Asumiendo que tu response devuelve el ResponseDto y la Data es la lista de ViewModel
            var beneficiaries = response.Data ?? new List<BeneficiaryViewModel>();

            return View(beneficiaries);
        }

        public async Task<IActionResult> Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BeneficiarySaveViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Datos inválidos. Revise el número de cuenta ingresado (debe tener exactamente 9 dígitos).";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var response = await _beneficiaryService.CreateAsync(model, clientId!);

                if (response.HasError)
                {
                    TempData["ErrorMessage"] = response.Error;
                }
                else
                {
                    TempData["SuccessMessage"] = "Beneficiario agregado correctamente.";
                }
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
                var response = await _beneficiaryService.DeleteAsync(id, clientId!);

                if (response.HasError)
                {
                    TempData["ErrorMessage"] = response.Error;
                }
                else
                {
                    TempData["SuccessMessage"] = "Beneficiario eliminado correctamente.";
                }
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "Ocurrió un error al intentar eliminar el beneficiario.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}