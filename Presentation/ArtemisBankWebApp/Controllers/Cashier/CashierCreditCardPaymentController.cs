using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading.Tasks;

namespace ArtemisBankWebApp.Controllers.Cashier
{
    [Authorize(Roles = "Cajero")]
    public class CashierCreditCardPaymentController : Controller
    {
        private readonly ICashierCreditCardPaymentService _creditCardPaymentService;

        public CashierCreditCardPaymentController(ICashierCreditCardPaymentService creditCardPaymentService)
        {
            _creditCardPaymentService = creditCardPaymentService;
        }

        // PANTALLA 1: Formulario de Pago a Tarjeta de Crédito
        public IActionResult CreditCardPayment()
        {
            return View(new CashierCreditCardPaymentViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreditCardPayment(CashierCreditCardPaymentViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var validation = await _creditCardPaymentService.ValidateCreditCardPaymentAsync(vm);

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
        public async Task<IActionResult> ProcessCreditCardPayment(CashierCreditCardPaymentConfirmViewModel vm)
        {
            var cashierId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var result = await _creditCardPaymentService.ProcessCreditCardPaymentAsync(vm, cashierId);

            TempData["TransactionMessage"] = result.Error;
            return RedirectToAction("Index", "Cashier");
        }
    }
}