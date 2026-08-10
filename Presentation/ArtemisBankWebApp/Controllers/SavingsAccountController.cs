using Application.Interfaces.Generics;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.ViewModels.SavingsAccountVM;
using Core.Application.Interfaces.Identiti;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ArtemisBankWebApp.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class SavingsAccountController : Controller
    {
        private readonly ISavingsAccountService _savingsService;
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericReadRepository<Transaction> _transactionReadRepo;
        private readonly IGenericReadRepository<Loan> _loanReadRepo;
        private readonly IGenericReadRepository<CreditCard> _creditCardReadRepo;
        private readonly IUserQueriesService _userQueriesService;

        public SavingsAccountController(
            ISavingsAccountService savingsService,
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericReadRepository<Transaction> transactionReadRepo,
            IGenericReadRepository<Loan> loanReadRepo,
            IGenericReadRepository<CreditCard> creditCardReadRepo,
            IUserQueriesService userQueriesService)
        {
            _savingsService = savingsService;
            _savingsReadRepo = savingsReadRepo;
            _transactionReadRepo = transactionReadRepo;
            _loanReadRepo = loanReadRepo;
            _creditCardReadRepo = creditCardReadRepo;
            _userQueriesService = userQueriesService;
        }

        // --- 1. LISTADO PRINCIPAL ---
        [HttpGet]
        public async Task<IActionResult> Index(string identification, string status = "Activas", string type = "Todas", int page = 1)
        {
            int pageSize = 20;
            var accounts = await _savingsReadRepo.GetAllAsync();
            var clients = await _userQueriesService.GetUsersByRoleAsync("Cliente", true);
            var inactiveClients = await _userQueriesService.GetUsersByRoleAsync("Cliente", false);
            var allClients = clients.Concat(inactiveClients).ToList();

            if (!string.IsNullOrEmpty(identification))
            {
                var searchClient = allClients.FirstOrDefault(c => c.Identification == identification);
                if (searchClient == null)
                {
                    ViewBag.Error = "No existe un cliente registrado con esta cédula.";
                    accounts = new List<SavingsAccount>();
                }
                else
                {
                    // CORREGIDO: searchClient.Id ya es un Guid
                    accounts = accounts.Where(a => a.ClientId == searchClient.Id).ToList();
                    if (!accounts.Any())
                        ViewBag.Error = "Este cliente no tiene cuentas de ahorro registradas.";
                }
            }

            if (status == "Activas") accounts = accounts.Where(a => a.Status == "Activa").ToList();
            else if (status == "Canceladas") accounts = accounts.Where(a => a.Status == "Cancelada").ToList();

            if (type == "Principal") accounts = accounts.Where(a => a.Type == "Principal").ToList();
            else if (type == "Secundaria") accounts = accounts.Where(a => a.Type == "Secundaria").ToList();

            var sortedAccounts = accounts
                .OrderBy(a => a.Status == "Cancelada")
                .ThenByDescending(a => a.Id)
                .ToList();

            var pagedAccounts = sortedAccounts.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            var viewModels = pagedAccounts.Select(a => new SavingsAccountViewModel
            {
                Id = a.Id,
                AccountNumber = a.AccountNumber,
                ClientId = a.ClientId,
                ClientFullName = GetClientFullName(allClients, a.ClientId),
                Balance = a.Balance,
                Type = a.Type,
                Status = a.Status
            }).ToList();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(sortedAccounts.Count / (double)pageSize);
            ViewBag.CurrentStatus = status;
            ViewBag.CurrentType = type;
            ViewBag.Identification = identification;

            return View(viewModels);
        }

        // --- 2. ASIGNAR CUENTA SECUNDARIA (GET) ---
        [HttpGet]
        public async Task<IActionResult> Create(string identification)
        {
            await LoadClientsToViewBag(identification);
            return View(new SavingsAccountSaveViewModel());
        }

        // --- 3. ASIGNAR CUENTA SECUNDARIA (POST) ---
        [HttpPost]
        public async Task<IActionResult> Create(SavingsAccountSaveViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                await LoadClientsToViewBag();
                return View(vm);
            }

            string adminName = User.Identity?.Name ?? "Administrador";
            var response = await _savingsService.AssignSecondaryAccountAsync(vm, adminName);

            if (response.HasError)
            {
                ModelState.AddModelError(string.Empty, response.Error ?? "Error al asignar la cuenta.");
                await LoadClientsToViewBag();
                return View(vm);
            }

            return RedirectToAction(nameof(Index));
        }

        // --- 4. VER DETALLES (TRANSACCIONES) ---
        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var accounts = await _savingsReadRepo.GetAllAsync();
            var account = accounts.FirstOrDefault(a => a.Id == id);

            if (account == null) return NotFound();

            var clients = await _userQueriesService.GetUsersByRoleAsync("Cliente", true);
            var inactiveClients = await _userQueriesService.GetUsersByRoleAsync("Cliente", false);
            var allClients = clients.Concat(inactiveClients).ToList();

            ViewBag.AccountInfo = new SavingsAccountViewModel
            {
                AccountNumber = account.AccountNumber,
                ClientFullName = GetClientFullName(allClients, account.ClientId),
                Balance = account.Balance,
                Type = account.Type,
                Status = account.Status
            };

            var allTransactions = await _transactionReadRepo.GetAllAsync();
            var accountTransactions = allTransactions
                .Where(t => t.SavingsAccountId == id)
                .OrderByDescending(t => t.TransactionDate)
                .Select(t => new TransactionHistoryViewModel
                {
                    Id = t.Id,
                    Date = t.TransactionDate,
                    Amount = t.Amount,
                    TransactionType = t.TransactionType,
                    Beneficiary = t.Beneficiary,
                    Origin = t.Origin,
                    Status = t.Status
                }).ToList();

            return View(accountTransactions);
        }

        // --- 5. CANCELAR CUENTA (GET) ---
        [HttpGet]
        public async Task<IActionResult> Cancel(Guid id)
        {
            var accounts = await _savingsReadRepo.GetAllAsync();
            var account = accounts.FirstOrDefault(a => a.Id == id);

            if (account == null || account.Type == "Principal" || account.Status == "Cancelada")
            {
                return RedirectToAction(nameof(Index));
            }

            // CORREGIDO: Mapeamos a ViewModel para no romper la Onion Architecture
            var vm = new SavingsAccountViewModel
            {
                Id = account.Id,
                AccountNumber = account.AccountNumber
            };

            return View(vm);
        }

        // --- 6. CANCELAR CUENTA (POST) ---
        [HttpPost, ActionName("Cancel")]
        public async Task<IActionResult> CancelConfirmed(Guid id)
        {
            var response = await _savingsService.CancelAccountAsync(id);

            if (response.HasError)
            {
                // CORREGIDO: Evitamos el warning de nulos (CS8625)
                TempData["ErrorMessage"] = response.Error ?? "Error desconocido al cancelar la cuenta.";
                return RedirectToAction("Cancel", new { id = id });
            }

            return RedirectToAction(nameof(Index));
        }

        // --- Métodos auxiliares ---
        private async Task LoadClientsToViewBag(string identification = null)
        {
            var activeClients = await _userQueriesService.GetUsersByRoleAsync("Cliente", true);
            var loans = await _loanReadRepo.GetAllAsync();
            var cards = await _creditCardReadRepo.GetAllAsync();

            var eligible = activeClients;

            if (!string.IsNullOrEmpty(identification))
            {
                eligible = eligible.Where(c => c.Identification == identification).ToList();
            }

            // CORREGIDO: c.Id ya es un Guid en todos los filtros
            ViewBag.EligibleClients = eligible.Select(c => new
            {
                Id = c.Id,
                Identification = c.Identification ?? "N/A",
                FullName = $"{c.FirstName} {c.LastName}",
                Email = c.Email,
                TotalDebt = loans.Where(l => l.ClientId == c.Id && l.Status == "Activo").Sum(l => l.PendingAmount) +
                            cards.Where(card => card.ClientId == c.Id && card.Status == "Activa").Sum(card => card.CurrentDebt)
            }).ToList();

            ViewBag.SearchId = identification;
        }

        private string GetClientFullName(IEnumerable<dynamic> clients, Guid clientId)
        {
            // CORREGIDO: c.Id ya es un Guid
            var client = clients.FirstOrDefault(c => c.Id == clientId);
            return client != null ? $"{client.FirstName} {client.LastName}" : "Desconocido";
        }
    }
}