using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading.Tasks;

namespace ArtemisBankWebApp.Controllers.Cashier
{
    [Authorize(Roles = "Cajero")]
    public class CashierThirdPartyTransferController : Controller
    {
        private readonly ICashierThirdPartyTransferService _thirdPartyTransferService;

        public CashierThirdPartyTransferController(ICashierThirdPartyTransferService thirdPartyTransferService)
        {
            _thirdPartyTransferService = thirdPartyTransferService;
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

            var validation = await _thirdPartyTransferService.ValidateThirdPartyTransferAsync(vm);

            if (validation.HasError)
            {
                ModelState.AddModelError(string.Empty, validation.ErrorMessage);
                return View(vm);
            }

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
            var result = await _thirdPartyTransferService.ProcessThirdPartyTransferAsync(vm, cashierId);

            TempData["TransactionMessage"] = result.Error;
            return RedirectToAction("Index", "Cashier");
        }
    }
}