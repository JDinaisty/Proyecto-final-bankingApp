using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ArtemisBankWebApp.Controllers.Cashier
{
    [Authorize(Roles = "Cajero")]
    public class CashierWithdrawalController : Controller
    {
        private readonly ICashierWithdrawalService _withdrawalService;

        public CashierWithdrawalController(ICashierWithdrawalService withdrawalService)
        {
            _withdrawalService = withdrawalService;
        }

        // PANTALLA 1: Formulario de Retiro
        public IActionResult Withdrawal()
        {
            return View(new WithdrawalViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Withdrawal(WithdrawalViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var validation = await _withdrawalService.ValidateWithdrawalAsync(vm);

            if (validation.HasError)
            {
                ModelState.AddModelError(string.Empty, validation.ErrorMessage);
                return View(vm);
            }

            ViewBag.ShowConfirmModal = true;
            ViewBag.ConfirmData = validation.Data;

            return View(vm);
        }

        // PANTALLA 2: Procesamiento de Retiro
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessWithdrawal(WithdrawalConfirmViewModel vm)
        {
            var cashierId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

            var result = await _withdrawalService.ProcessWithdrawalAsync(vm, cashierId);

            if (result.HasError)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Error procesando el retiro");
                return View("Withdrawal", new WithdrawalViewModel { Amount = vm.Amount, SourceAccountNumber = vm.AccountNumber });
            }

            TempData["TransactionMessage"] = result.Error;
            return RedirectToAction("Index", "Cashier");
        }
    }
}