using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading.Tasks;

namespace ArtemisBankWebApp.Controllers
{
    [Authorize(Roles = "Cajero")]
    public class CashierTransactionController : Controller
    {
        private readonly ICashierTransactionService _transactionService;

        public CashierTransactionController(ICashierTransactionService transactionService)
        {
            _transactionService = transactionService;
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

            var validation = await _transactionService.ValidateDepositAsync(vm);

            if (validation.HasError)
            {
                ModelState.AddModelError(string.Empty, validation.ErrorMessage);
                return View(vm);
            }

            // Encedemos la bandera del modal y le pasamos los datos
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
            // CORREGIDO: Le agregamos ?? string.Empty para que nunca sea nulo
            var cashierId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

            var result = await _transactionService.ProcessDepositAsync(vm, cashierId);

            // Guardamos el mensaje para mostrarlo en el Home
            TempData["TransactionMessage"] = result.Error;

            return RedirectToAction("Index", "Cashier");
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

            var validation = await _transactionService.ValidateCreditCardPaymentAsync(vm);

            if (validation.HasError)
            {
                ModelState.AddModelError(string.Empty, validation.ErrorMessage);
                return View(vm);
            }

            // Encendemos la bandera del modal y pasamos los datos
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
            var result = await _transactionService.ProcessCreditCardPaymentAsync(vm, cashierId);

            TempData["TransactionMessage"] = result.Error;
            return RedirectToAction("Index", "Cashier");
        }

        // PANTALLA 1: Formulario de Transacción a Terceros
        public IActionResult ThirdPartyTransfer()
        {
            return View(new CashierThirdPartyTransferViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ThirdPartyTransfer(CashierThirdPartyTransferViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var validation = await _transactionService.ValidateThirdPartyTransferAsync(vm);

            if (validation.HasError)
            {
                ModelState.AddModelError(string.Empty, validation.ErrorMessage);
                return View(vm);
            }

            // Encendemos la bandera del modal y pasamos los datos
            ViewBag.ShowConfirmModal = true;
            ViewBag.ConfirmData = validation.Data;

            return View(vm);
        }

        // PANTALLA 2: Procesamiento
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessThirdPartyTransfer(CashierThirdPartyTransferConfirmViewModel vm)
        {
            var cashierId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var result = await _transactionService.ProcessThirdPartyTransferAsync(vm, cashierId);

            TempData["TransactionMessage"] = result.Error;
            return RedirectToAction("Index", "Cashier");
        }
    }
}