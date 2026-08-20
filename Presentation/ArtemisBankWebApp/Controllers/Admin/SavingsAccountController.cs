using Application.Interfaces.Generics;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.SavingsAccountVM;
using AutoMapper;
using Core.Application.Interfaces.Identiti;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ArtemisBankWebApp.Controllers.Admin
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
        private readonly IMapper _mapper;

        public SavingsAccountController(
            ISavingsAccountService savingsService,
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericReadRepository<Transaction> transactionReadRepo,
            IGenericReadRepository<Loan> loanReadRepo,
            IGenericReadRepository<CreditCard> creditCardReadRepo,
            IUserQueriesService userQueriesService,
            IMapper mapper)
        {
            _savingsService = savingsService;
            _savingsReadRepo = savingsReadRepo;
            _transactionReadRepo = transactionReadRepo;
            _loanReadRepo = loanReadRepo;
            _creditCardReadRepo = creditCardReadRepo;
            _userQueriesService = userQueriesService;
            _mapper = mapper;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string identification, string status = "Activas", string type = "Todas", int page = 1)
        {
            int pageSize = 20;
            var accounts = await _savingsReadRepo.GetAllAsync();
            var clients = await _userQueriesService.GetUsersByRoleAsync("Cliente", true);
            var inactiveClients = await _userQueriesService.GetUsersByRoleAsync("Cliente", false);
            var allClients = clients.Data.Concat(inactiveClients.Data).ToList();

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
                    accounts = accounts.Where(a => a.ClientId.ToString().ToLower() == searchClient.id.ToString().ToLower()).ToList();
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

            var viewModels = _mapper.Map<List<SavingsAccountViewModel>>(pagedAccounts);

            foreach (var vm in viewModels)
            {
                vm.ClientFullName = GetClientFullName(allClients, vm.ClientId);
            }

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(sortedAccounts.Count / (double)pageSize);
            ViewBag.CurrentStatus = status;
            ViewBag.CurrentType = type;
            ViewBag.Identification = identification;

            return View(viewModels);
        }

        [HttpGet]
        public async Task<IActionResult> Create(string identification)
        {
            await LoadClientsToViewBag(identification);
            return View(new SavingsAccountSaveViewModel());
        }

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

        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var accounts = await _savingsReadRepo.GetAllAsync();
            var account = accounts.FirstOrDefault(a => a.Id == id);

            if (account == null) return NotFound();

            var clients = await _userQueriesService.GetUsersByRoleAsync("Cliente", true);
            var inactiveClients = await _userQueriesService.GetUsersByRoleAsync("Cliente", false);
            var allClients = clients.Data.Concat(inactiveClients.Data).ToList();

            var accountVm = _mapper.Map<SavingsAccountViewModel>(account);
            accountVm.ClientFullName = GetClientFullName(allClients, account.ClientId);

            ViewBag.AccountInfo = accountVm;

            var allTransactions = await _transactionReadRepo.GetAllAsync();
            var accountTransactionsEntities = allTransactions
                .Where(t => t.SavingsAccountId == id)
                .OrderByDescending(t => t.TransactionDate)
                .ToList();

            var accountTransactions = _mapper.Map<List<TransactionHistoryViewModel>>(accountTransactionsEntities);

            return View(accountTransactions);
        }

        [HttpGet]
        public async Task<IActionResult> Cancel(Guid id)
        {
            var accounts = await _savingsReadRepo.GetAllAsync();
            var account = accounts.FirstOrDefault(a => a.Id == id);

            if (account == null || account.Type == "Principal" || account.Status == "Cancelada")
            {
                return RedirectToAction(nameof(Index));
            }

            var vm = _mapper.Map<SavingsAccountViewModel>(account);

            return View(vm);
        }

        [HttpPost, ActionName("Cancel")]
        public async Task<IActionResult> CancelConfirmed(Guid id)
        {
            var response = await _savingsService.CancelAccountAsync(id);

            if (response.HasError)
            {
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

            var eligible = activeClients.Data;

            if (!string.IsNullOrEmpty(identification))
            {
                eligible = eligible.Where(c => c.Identification == identification).ToList();
            }

            ViewBag.EligibleClients = eligible.Select(c => new
            {
                id = c.id,
                Identification = c.Identification ?? "N/A",
                FullName = $"{c.FirstName} {c.LastName}",
                Email = c.Email,
                TotalDebt = loans.Where(l => l.ClientId.ToString().ToLower() == c.id.ToString().ToLower() && l.Status == "Activo").Sum(l => l.PendingAmount) +
                            cards.Where(card => card.ClientId.ToString().ToLower() == c.id.ToString().ToLower() && card.Status == "Activa").Sum(card => card.CurrentDebt)
            }).ToList();

            ViewBag.SearchId = identification;
        }

        private string GetClientFullName(IEnumerable<dynamic> clients, Guid clientId)
        {
            var client = clients.FirstOrDefault(c => c.id.ToString().ToLower() == clientId.ToString().ToLower());
            return client != null ? $"{client.FirstName} {client.LastName}" : "Desconocido";
        }
    }
}