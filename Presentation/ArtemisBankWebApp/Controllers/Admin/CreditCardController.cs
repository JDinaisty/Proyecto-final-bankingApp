using Application.Interfaces.Generics;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.CreditCardVM;
using Core.Application.DTOs.User;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ArtemisBankWebApp.Controllers.Admin
{
    [Authorize(Roles = "Administrador")]
    public class CreditCardController : Controller
    {
        private readonly ICreditCardService _creditCardService;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IGenericReadRepository<Loan> _loanReadRepo;

        public CreditCardController(
            ICreditCardService creditCardService,
            IUserQueriesService userQueriesService,
            IGenericReadRepository<Loan> loanReadRepo)
        {
            _creditCardService = creditCardService;
            _userQueriesService = userQueriesService;
            _loanReadRepo = loanReadRepo;
        }

        public async Task<IActionResult> Index(string identification = "", string status = "Activa", int page = 1)
        {
            var cards = await _creditCardService.GetAllAsync(status, identification);
            ViewBag.CurrentStatusFilter = status;
            ViewBag.CurrentIdentification = identification;
            return View(cards);
        }

        public async Task<IActionResult> Create()
        {
            await LoadCreateViewBagsAsync();
            return View(new CreditCardSaveViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreditCardSaveViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadCreateViewBagsAsync();
                return View(model);
            }

            try
            {
                var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var response = await _creditCardService.CreateAsync(model, adminId!);

                if (response.HasError)
                {
                    ModelState.AddModelError(string.Empty, response.Error ?? "Error desconocido.");
                    await LoadCreateViewBagsAsync();
                    return View(model);
                }

                TempData["SuccessMessage"] = "Tarjeta de crédito asignada correctamente. Correo de notificación enviado.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                await LoadCreateViewBagsAsync();
                return View(model);
            }
        }

        public async Task<IActionResult> Details(Guid id)
        {
            var cardDetails = await _creditCardService.GetDetailsByIdAsync(id);
            if (cardDetails == null || cardDetails.HasError) return NotFound();
            return View(cardDetails);
        }

        public IActionResult Edit(Guid id)
        {
            var vm = new CreditCardUpdateLimitViewModel { Id = id };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, CreditCardUpdateLimitViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var response = await _creditCardService.UpdateLimitAsync(id, model);
                if (response.HasError)
                {
                    ModelState.AddModelError(string.Empty, response.Error ?? "Error desconocido.");
                    return View(model);
                }

                TempData["SuccessMessage"] = "Límite actualizado y correo enviado exitosamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(Guid cardId)
        {
            try
            {
                var response = await _creditCardService.CancelAsync(cardId);
                if (response.HasError)
                {
                    TempData["ErrorMessage"] = response.Error;
                }
                else
                {
                    TempData["SuccessMessage"] = "Tarjeta cancelada exitosamente.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        // Método auxiliar para recargar los ViewBags si el ModelState falla en el POST
        private async Task LoadCreateViewBagsAsync()
        {
            // 1. Obtener clientes activos desde Identity
            var allUsersResponse = await _userQueriesService.GetAllAsync(null);
            var activeClients = new List<UserReadDto>();
            if (!allUsersResponse.HasError && allUsersResponse.Data != null)
            {
                activeClients = allUsersResponse.Data
                                .Where(u => u.Role == "Cliente" && u.IsActive)
                                .ToList();
            }

            // 2. Traer todas las tarjetas activas y préstamos activos del sistema
            var allCardsResponse = await _creditCardService.GetAllAsync("Activa", null);
            var allLoans = await _loanReadRepo.GetAllAsync();
            var activeLoans = allLoans?.Where(l => l.Status == "Activo").ToList() ?? new List<Loan>();

            decimal grandTotalSystemDebt = 0m;
            int activeClientsCount = activeClients.Count;

            // 3. Construir la lista de clientes con su deuda real calculada por ID
            var clientsToView = activeClients.Select(c => {
                // Sumar la deuda de las tarjetas de este cliente específico
                decimal cardDebt = allCardsResponse.Data?
                    .Where(card => card.ClientId == c.id.ToString())
                    .Sum(card => card.CurrentDebt) ?? 0m;

                // Sumar la deuda de los préstamos de este cliente específico
                decimal loanDebt = activeLoans
                    .Where(loan => loan.ClientId == c.id)
                    .Sum(loan => loan.PendingAmount);

                decimal clientTotalDebt = cardDebt + loanDebt;
                grandTotalSystemDebt += clientTotalDebt;

                return new
                {
                    Id = c.id,
                    Identification = c.Identification,
                    FirstName = c.FirstName,
                    LastName = c.LastName,
                    Email = c.Email,
                    TotalDebt = clientTotalDebt // <--- Deuda exacta por cliente
                };
            }).ToList();

            // 4. Calcular el Monto Promedio de Deuda por Cliente (Deuda Total / Cantidad de Clientes Activos)
            decimal promedioDeudaSistema = activeClientsCount > 0 ? (grandTotalSystemDebt / activeClientsCount) : 0m;

            ViewBag.ActiveClients = clientsToView;
            ViewBag.AverageDebt = promedioDeudaSistema;
        }
    }
}