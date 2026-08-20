using Application.Interfaces.Generics;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
            // 1. Identificar al cliente logueado
            var users = await _userQueriesService.GetUsersByRoleAsync("Cliente", true);
            var currentUser = users.Data.FirstOrDefault(u => u.UserName == User.Identity.Name);

            if (currentUser == null) return RedirectToAction("Login", "Account");

            // 2. Traer todos sus productos activos
            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var allCards = await _cardReadRepo.GetAllAsync();
            var allLoans = await _loanReadRepo.GetAllAsync();

            ViewBag.ClientName = $"{currentUser.FirstName} {currentUser.LastName}";
            ViewBag.MyAccounts = allAccounts.Where(a => a.ClientId == currentUser.id && a.Status == "Activa").ToList();
            ViewBag.MyCards = allCards.Where(c => c.ClientId == currentUser.id && c.Status == "Activa").ToList();
            ViewBag.MyLoans = allLoans.Where(l => l.ClientId == currentUser.id && l.Status == "Activo").ToList();

            return View();
        }
    }
}