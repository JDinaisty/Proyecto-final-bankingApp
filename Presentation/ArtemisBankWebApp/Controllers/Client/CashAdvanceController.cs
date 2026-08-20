using System.Security.Claims;
using ArtemisBankLogic.ViewModels.ClientTransactionVM;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ArtemisBankLogic.Interfaces.Services.Client;
using ArtemisBankLogic.Interfaces.Services.Admin;

namespace ArtemisBankWebApp.Controllers.Client
{
    [Authorize(Roles = "Cliente")]
    public class CashAdvanceController : Controller
    {
        private readonly ICashAdvanceService _cashAdvanceService;
        private readonly ICreditCardService _creditCardService;
        private readonly ISavingsAccountService _savingsAccountService;

        public CashAdvanceController(
            ICashAdvanceService cashAdvanceService,
            ICreditCardService creditCardService,
            ISavingsAccountService savingsAccountService)
        {
            _cashAdvanceService = cashAdvanceService;
            _creditCardService = creditCardService;
            _savingsAccountService = savingsAccountService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            await LoadDropdownsAsync();
            return View(new CashAdvanceViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Process(CashAdvanceViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadDropdownsAsync();
                return View("Index", model);
            }

            var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var response = await _cashAdvanceService.ProcessCashAdvanceAsync(model, clientId!);

            if (response.HasError)
            {
                TempData["ErrorMessage"] = response.Error;
                await LoadDropdownsAsync();
                return View("Index", model);
            }

            TempData["SuccessMessage"] = "Avance de efectivo realizado exitosamente.";
            return RedirectToAction("Index", "Client"); // Redirige al Home del Cliente
        }

        private async Task LoadDropdownsAsync()
        {
            var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var allCardsResponse = await _creditCardService.GetAllAsync("Activa", null);
            var clientCards = allCardsResponse.Data?.Where(c => c.ClientId.ToString() == clientId).ToList();

            var allAccountsResponse = await _savingsAccountService.GetAllAsync("Activa", null);
            var clientAccounts = allAccountsResponse.Data?.Where(a => a.ClientId.ToString() == clientId).ToList();

            // Llenamos los ViewBags con SelectList para los dropdowns
            ViewBag.Cards = new SelectList(clientCards, "Id", "MaskedCardNumber");
            ViewBag.Accounts = new SelectList(clientAccounts, "Id", "AccountNumber");
        }
    }
}