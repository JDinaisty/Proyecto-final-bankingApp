using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;
using ArtemisBankLogic.ViewModels.LoanVM;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading.Tasks;

namespace ArtemisBankWebApp.Controllers.Cashier
{
    [Authorize(Roles = "Cajero")]
    public class CashierLoanPaymentController : Controller
    {
        private readonly ICashierLoanPaymentService _loanPaymentService;

        public CashierLoanPaymentController(ICashierLoanPaymentService loanPaymentService)
        {
            _loanPaymentService = loanPaymentService;
        }

        // PANTALLA 1: Formulario de Pago de Préstamo
        public IActionResult LoanPayment()
        {
            return View(new CashierLoanPaymentViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LoanPayment(CashierLoanPaymentViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var validation = await _loanPaymentService.ValidateLoanPaymentAsync(vm);

            if (validation.HasError)
            {
                ModelState.AddModelError(string.Empty, validation.ErrorMessage);
                return View(vm);
            }

            ViewBag.ShowConfirmModal = true;
            ViewBag.ConfirmData = validation.Data;

            return View(vm);
        }

        // PANTALLA 2: Procesamiento del Pago
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessLoanPayment(CashierLoanPaymentConfirmViewModel vm)
        {
            var cashierId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var result = await _loanPaymentService.ProcessLoanPaymentAsync(vm, cashierId);

            TempData["TransactionMessage"] = result.Error;
            return RedirectToAction("Index", "Cashier");
        }
    }
}