using ArtemisBankLogic.ViewModels.CreditCardVM;
using Core.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Presentation.WebApp.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class CreditCardController : Controller
    {
        private readonly ICreditCardService _creditCardService;

        public CreditCardController(ICreditCardService creditCardService)
        {
            _creditCardService = creditCardService;
        }

        public async Task<IActionResult> Index(string identification = "", string status = "Activa", int page = 1)
        {
            var cards = await _creditCardService.GetAllAsync(status, identification);
            ViewBag.CurrentStatusFilter = status;
            ViewBag.CurrentIdentification = identification;
            return View(cards);
        }

        public IActionResult Create()
        {
            return View(new CreditCardSaveViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreditCardSaveViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                await _creditCardService.CreateAsync(model, adminId!);
                TempData["SuccessMessage"] = "Tarjeta de crédito asignada correctamente. Correo de notificación enviado.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(model);
            }
        }

        public async Task<IActionResult> Details(Guid id)
        {
            var cardDetails = await _creditCardService.GetDetailsByIdAsync(id);
            if (cardDetails == null) return NotFound();
            return View(cardDetails);
        }

        public IActionResult Edit(Guid id)
        {
            var vm = new CreditCardUpdateLimitViewModel { Id = id };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, CreditCardUpdateLimitViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                await _creditCardService.UpdateLimitAsync(id, model);
                TempData["SuccessMessage"] = "Límite actualizado y correo enviado exitosamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(Guid id)
        {
            try
            {
                await _creditCardService.CancelAsync(id);
                TempData["SuccessMessage"] = "Tarjeta cancelada exitosamente.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }
    }
}