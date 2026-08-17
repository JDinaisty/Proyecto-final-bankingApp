using Application.Interfaces.Generics;
using ArtemisBankLogic.Interfaces.Services.Client;
using ArtemisBankLogic.ViewModels.ClientTransactionVM;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace ArtemisBankWebApp.Controllers.Client
{
    [Authorize(Roles = "Cliente")]
    public class ClientTransactionController : Controller
    {
        private readonly IClientTransactionService _transactionService;
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericReadRepository<CreditCard> _cardReadRepo;
        private readonly IGenericReadRepository<Loan> _loanReadRepo;
        private readonly IGenericReadRepository<Beneficiary> _beneficiaryReadRepo;
        private readonly IUserQueriesService _userQueriesService;

        public ClientTransactionController(
            IClientTransactionService transactionService,
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericReadRepository<CreditCard> cardReadRepo,
            IGenericReadRepository<Loan> loanReadRepo,
            IGenericReadRepository<Beneficiary> beneficiaryReadRepo,
            IUserQueriesService userQueriesService)
        {
            _transactionService = transactionService;
            _savingsReadRepo = savingsReadRepo;
            _cardReadRepo = cardReadRepo;
            _loanReadRepo = loanReadRepo;
            _beneficiaryReadRepo = beneficiaryReadRepo;
            _userQueriesService = userQueriesService;
        }

        private async Task<Guid> GetClientIdAsync()
        {
            // Busca al usuario autenticado actual
            var users = await _userQueriesService.GetUsersByRoleAsync("Cliente", true);
            var currentUser = users.Data.FirstOrDefault(u => u.UserName == User.Identity.Name);
            return currentUser?.Id ?? Guid.Empty;
        }

        // ==========================================
        // 1. TRANSACCIÓN EXPRESS
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> Express()
        {
            await LoadActiveAccountsToViewBagAsync();
            return View(new TransactionExpressViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> Express(TransactionExpressViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                await LoadActiveAccountsToViewBagAsync();
                return View(vm);
            }

            Guid clientId = await GetClientIdAsync();
            var validation = await _transactionService.ValidateExpressTransferAsync(vm, clientId);

            if (validation.HasError)
            {
                ModelState.AddModelError(string.Empty, validation.Error);
                await LoadActiveAccountsToViewBagAsync();
                return View(vm);
            }

            // Pasamos a la pantalla de confirmación
            ViewBag.DestinationName = validation.Error; // Guardamos el nombre temporalmente aquí en el servicio
            return View("ConfirmExpress", vm);
        }

        [HttpPost]
        public async Task<IActionResult> ExecuteExpress(TransactionExpressViewModel vm)
        {
            Guid clientId = await GetClientIdAsync();
            var result = await _transactionService.ExpressTransferAsync(vm, clientId);

            if (result.HasError)
            {
                TempData["ErrorMessage"] = result.Error;
                return RedirectToAction(nameof(Express));
            }

            TempData["SuccessMessage"] = "Transacción realizada con éxito.";
            return RedirectToAction("Index", "Client"); // Redirige al Home del cliente
        }

        // ==========================================
        // 2. PAGO A TARJETA DE CRÉDITO
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> CreditCardPayment()
        {
            await LoadActiveAccountsToViewBagAsync();
            await LoadActiveCardsToViewBagAsync();
            return View(new CreditCardPaymentViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> CreditCardPayment(CreditCardPaymentViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                await LoadActiveAccountsToViewBagAsync();
                await LoadActiveCardsToViewBagAsync();
                return View(vm);
            }

            Guid clientId = await GetClientIdAsync();
            var result = await _transactionService.PayCreditCardAsync(vm, clientId);

            if (result.HasError)
            {
                ModelState.AddModelError(string.Empty, result.Error);
                await LoadActiveAccountsToViewBagAsync();
                await LoadActiveCardsToViewBagAsync();
                return View(vm);
            }

            TempData["SuccessMessage"] = "Pago a tarjeta de crédito procesado con éxito.";
            return RedirectToAction("Index", "Client");
        }

        // ==========================================
        // 3. PAGO A PRÉSTAMO
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> LoanPayment()
        {
            await LoadActiveAccountsToViewBagAsync();
            await LoadActiveLoansToViewBagAsync();
            return View(new LoanPaymentViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> LoanPayment(LoanPaymentViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                await LoadActiveAccountsToViewBagAsync();
                await LoadActiveLoansToViewBagAsync();
                return View(vm);
            }

            Guid clientId = await GetClientIdAsync();
            var result = await _transactionService.PayLoanAsync(vm, clientId);

            if (result.HasError)
            {
                ModelState.AddModelError(string.Empty, result.Error);
                await LoadActiveAccountsToViewBagAsync();
                await LoadActiveLoansToViewBagAsync();
                return View(vm);
            }

            TempData["SuccessMessage"] = "Pago de préstamo procesado con éxito.";
            return RedirectToAction("Index", "Client");
        }

        // ==========================================
        // 4. TRANSACCIÓN A BENEFICIARIOS
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> BeneficiaryTransfer()
        {
            Guid clientId = await GetClientIdAsync();
            var allBeneficiaries = await _beneficiaryReadRepo.GetAllAsync();
            var myBeneficiaries = allBeneficiaries.Where(b => b.ClientId == clientId).ToList();

            if (!myBeneficiaries.Any())
            {
                TempData["ErrorMessage"] = "No tiene beneficiarios registrados.";
                return RedirectToAction("Index", "Client");
            }

            await LoadActiveAccountsToViewBagAsync();
            ViewBag.Beneficiaries = new SelectList(myBeneficiaries, "Id", "FirstName");
            return View(new BeneficiaryTransactionViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> BeneficiaryTransfer(BeneficiaryTransactionViewModel vm)
        {
            Guid clientId = await GetClientIdAsync();
            var allBeneficiaries = await _beneficiaryReadRepo.GetAllAsync();
            var myBeneficiaries = allBeneficiaries.Where(b => b.ClientId == clientId).ToList();

            if (!ModelState.IsValid)
            {
                await LoadActiveAccountsToViewBagAsync();
                ViewBag.Beneficiaries = new SelectList(myBeneficiaries, "Id", "FirstName");
                return View(vm);
            }

            var validation = await _transactionService.ValidateBeneficiaryTransferAsync(vm, clientId);
            if (validation.HasError)
            {
                ModelState.AddModelError(string.Empty, validation.Error);
                await LoadActiveAccountsToViewBagAsync();
                ViewBag.Beneficiaries = new SelectList(myBeneficiaries, "Id", "FirstName");
                return View(vm);
            }

            // Parseamos la data devuelta por el validador (Nombre|Cuenta)
            var data = validation.Error.Split('|');
            ViewBag.BeneficiaryName = data[0];
            ViewBag.BeneficiaryAccount = data[1];

            return View("ConfirmBeneficiary", vm);
        }

        [HttpPost]
        public async Task<IActionResult> ExecuteBeneficiaryTransfer(BeneficiaryTransactionViewModel vm)
        {
            Guid clientId = await GetClientIdAsync();
            var result = await _transactionService.BeneficiaryTransferAsync(vm, clientId);

            if (result.HasError)
            {
                TempData["ErrorMessage"] = result.Error;
                return RedirectToAction(nameof(BeneficiaryTransfer));
            }

            TempData["SuccessMessage"] = "Transacción a beneficiario procesada con éxito.";
            return RedirectToAction("Index", "Client");
        }

        // --- MÉTODOS DE AYUDA PARA CARGAR DROPDOWNS ---
        private async Task LoadActiveAccountsToViewBagAsync()
        {
            Guid clientId = await GetClientIdAsync();
            var accounts = await _savingsReadRepo.GetAllAsync();
            var activeAccounts = accounts.Where(a => a.ClientId == clientId && a.Status == "Activa").ToList();

            ViewBag.SourceAccounts = new SelectList(activeAccounts, "Id", "AccountNumber");
        }

        private async Task LoadActiveCardsToViewBagAsync()
        {
            Guid clientId = await GetClientIdAsync();
            var cards = await _cardReadRepo.GetAllAsync();
            var activeCards = cards.Where(c => c.ClientId == clientId && c.Status == "Activa").ToList();

            ViewBag.DestinationCards = new SelectList(activeCards, "Id", "CardNumber");
        }

        private async Task LoadActiveLoansToViewBagAsync()
        {
            Guid clientId = await GetClientIdAsync();
            var loans = await _loanReadRepo.GetAllAsync();
            var activeLoans = loans.Where(l => l.ClientId == clientId && l.Status == "Activo").ToList();

            ViewBag.DestinationLoans = new SelectList(activeLoans, "Id", "LoanNumber");
        }
        // ==========================================
        // 5. TRANSFERENCIA ENTRE CUENTAS PROPIAS
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> Transfer()
        {
            Guid clientId = await GetClientIdAsync();
            var accounts = await _savingsReadRepo.GetAllAsync();
            var myActiveAccounts = accounts.Where(a => a.ClientId == clientId && a.Status == "Activa").ToList();

            if (myActiveAccounts.Count < 2)
            {
                TempData["ErrorMessage"] = "Debe tener al menos dos cuentas de ahorro activas para realizar una transferencia entre cuentas.";
                return RedirectToAction("Index", "Client");
            }

            ViewBag.MyAccounts = new SelectList(myActiveAccounts, "Id", "AccountNumber");
            return View(new TransferViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> Transfer(TransferViewModel vm)
        {
            Guid clientId = await GetClientIdAsync();
            var accounts = await _savingsReadRepo.GetAllAsync();
            var myActiveAccounts = accounts.Where(a => a.ClientId == clientId && a.Status == "Activa").ToList();

            if (!ModelState.IsValid)
            {
                ViewBag.MyAccounts = new SelectList(myActiveAccounts, "Id", "AccountNumber");
                return View(vm);
            }

            var validation = await _transactionService.ValidateOwnTransferAsync(vm, clientId);
            if (validation.HasError)
            {
                ModelState.AddModelError(string.Empty, validation.Error);
                ViewBag.MyAccounts = new SelectList(myActiveAccounts, "Id", "AccountNumber");
                return View(vm);
            }

            // Parseamos la data devuelta (SourceAccount|DestAccount) para la pantalla de confirmación
            var accountNumbers = validation.Error.Split('|');
            ViewBag.SourceAccountNumber = accountNumbers[0];
            ViewBag.DestAccountNumber = accountNumbers[1];

            return View("ConfirmTransfer", vm);
        }

        [HttpPost]
        public async Task<IActionResult> ExecuteTransfer(TransferViewModel vm)
        {
            Guid clientId = await GetClientIdAsync();
            var result = await _transactionService.OwnTransferAsync(vm, clientId);

            if (result.HasError)
            {
                TempData["ErrorMessage"] = result.Error;
                return RedirectToAction(nameof(Transfer));
            }

            TempData["SuccessMessage"] = "Transferencia entre cuentas realizada con éxito.";
            return RedirectToAction("Index", "Client");
        }
    }
}