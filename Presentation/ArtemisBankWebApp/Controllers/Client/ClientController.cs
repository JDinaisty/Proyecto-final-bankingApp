using Application.Interfaces.Generics;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace ArtemisBankWebApp.Controllers.Client
{
    [Authorize(Roles = "Cliente")]
    public class ClientController : Controller
    {
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericReadRepository<CreditCard> _cardReadRepo;
        private readonly IGenericReadRepository<Loan> _loanReadRepo;
        private readonly IUserQueriesService _userQueriesService;

        public ClientController(
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericReadRepository<CreditCard> cardReadRepo,
            IGenericReadRepository<Loan> loanReadRepo,
            IUserQueriesService userQueriesService)
        {
            _savingsReadRepo = savingsReadRepo;
            _cardReadRepo = cardReadRepo;
            _loanReadRepo = loanReadRepo;
            _userQueriesService = userQueriesService;
        }

        public async Task<IActionResult> Index()
        {
            var currentUser = await GetCurrentClientAsync();
            if (currentUser == null) return RedirectToAction("Login", "Account");

            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var allCards = await _cardReadRepo.GetAllAsync();
            var allLoans = await _loanReadRepo.GetAllAsync();

            ViewBag.ClientName = $"{currentUser.FirstName} {currentUser.LastName}";

            var accounts = allAccounts.Where(a => a.ClientId == currentUser.id && a.Status == "Activa").ToList();
            ViewBag.MyAccounts = accounts
                .OrderByDescending(a => a.Type == "Principal")
                .ThenByDescending(a => a.Balance)
                .ToList();

            ViewBag.MyCards = allCards.Where(c => c.ClientId == currentUser.id && c.Status == "Activa").ToList();
            ViewBag.MyLoans = allLoans.Where(l => l.ClientId == currentUser.id && l.Status == "Activo").ToList();

            return View();
        }

        // ==========================================
        // ACCIONES DE DETALLES PARA EL CLIENTE
        // ==========================================

        public async Task<IActionResult> AccountDetails(Guid id)
        {
            var currentUser = await GetCurrentClientAsync();
            if (currentUser == null) return RedirectToAction("Login", "Account");

            // Incluimos las transacciones para que la vista las muestre
            var account = await _savingsReadRepo.GetFirstOrDefaultAsync(a => a.Id == id && a.ClientId == currentUser.id, "Transactions");

            if (account == null)
            {
                return NotFound();
            }

            return View(account);
        }

        public async Task<IActionResult> LoanDetails(Guid id)
        {
            var currentUser = await GetCurrentClientAsync();
            if (currentUser == null) return RedirectToAction("Login", "Account");

            // Incluimos las cuotas de amortización del préstamo
            var loan = await _loanReadRepo.GetFirstOrDefaultAsync(l => l.Id == id && l.ClientId == currentUser.id, "AmortizationQuotas");

            if (loan == null)
            {
                return NotFound();
            }

            return View(loan);
        }

        public async Task<IActionResult> CardDetails(Guid id)
        {
            var currentUser = await GetCurrentClientAsync();
            if (currentUser == null) return RedirectToAction("Login", "Account");

            // Incluimos los consumos de la tarjeta de crédito
            var card = await _cardReadRepo.GetFirstOrDefaultAsync(c => c.Id == id && c.ClientId == currentUser.id, "Consumptions");

            if (card == null)
            {
                return NotFound();
            }

            return View(card);
        }

        // Método auxiliar privado para reutilizar la consulta del usuario actual
        private async Task<Core.Application.DTOs.User.UserReadDto?> GetCurrentClientAsync()
        {
            var users = await _userQueriesService.GetUsersByRoleAsync("Cliente", true);
            return users.Data?.FirstOrDefault(u => u.UserName == User.Identity.Name);
        }
    }
}