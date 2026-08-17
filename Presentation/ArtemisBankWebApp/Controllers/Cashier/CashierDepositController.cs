using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.Interfaces.Services.Casher;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading.Tasks;

namespace ArtemisBankWebApp.Controllers.Cashier
{
    [Authorize(Roles = "Cajero")]
    public class CashierDepositController : Controller
    {
        private readonly ICashierDepositService _depositService;

        public CashierDepositController(ICashierDepositService depositService)
        {
            _depositService = depositService;
        }

        // PANTALLA 1: Formulario de Depósito
        public IActionResult Deposit()
        {
            return View(new DepositViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deposit(DepositViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var validation = await _depositService.ValidateDepositAsync(vm);

            if (validation.HasError)
            {
                ModelState.AddModelError(string.Empty, validation.ErrorMessage);
                return View(vm);
            }

            // Encendemos la bandera del modal y le pasamos los datos
            ViewBag.ShowConfirmModal = true;
            ViewBag.ConfirmData = validation.Data;

            // Retornamos la misma vista donde el cajero estaba
            return View(vm);
        }

        // PANTALLA 2: Procesamiento de la Confirmación
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessDeposit(DepositConfirmViewModel vm)
        {
            var cashierId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

            var result = await _depositService.ProcessDepositAsync(vm, cashierId);

            // Guardamos el mensaje para mostrarlo en el Home
            TempData["TransactionMessage"] = result.Error;

            return RedirectToAction("Index", "Cashier");
        }
    }
}