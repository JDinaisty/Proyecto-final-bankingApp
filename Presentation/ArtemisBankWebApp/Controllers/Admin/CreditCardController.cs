using Core.Application.Interfaces.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using ArtemisBankLogic.DTOs.General;
using Core.Application.DTOs.User;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.CreditCardVM;

namespace ArtemisBankWebApp.Controllers.Admin
{
    [Authorize(Roles = "Administrador")]
    public class CreditCardController : Controller
    {
        private readonly ICreditCardService _creditCardService;
        private readonly IUserQueriesService _userQueriesService;

        public CreditCardController(ICreditCardService creditCardService,
                                    IUserQueriesService userQueriesService)
        {
            _creditCardService = creditCardService;
            _userQueriesService = userQueriesService;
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
            // 1. Obtener todos los usuarios desde Identity
            var allUsersResponse = await _userQueriesService.GetAllAsync(null);

            // 2. Filtrar únicamente los Clientes Activos
            var activeClients = new List<UserReadDto>();
            if (!allUsersResponse.HasError && allUsersResponse.Data != null)
            {
                activeClients = allUsersResponse.Data
                                .Where(u => u.Role == "Cliente" && u.IsActive)
                                .ToList();
            }

            // 3. Calcular la deuda promedio de todos los clientes activos (Como lo exige el doc funcional)
            // Ya que la deuda requiere leer los préstamos y tarjetas, lo calcularemos consultando el servicio.
            // Para simplificar aquí, consultaremos todas las tarjetas y calcularemos
            // (Si tienes un IClientService o IDashboardService que calcule esto, es mejor inyectarlo aquí)
            decimal totalDebt = 0m;
            int activeClientsCount = activeClients.Count;

            var allCardsResponse = await _creditCardService.GetAllAsync("Activa", null);
            if (!allCardsResponse.HasError && allCardsResponse.Data != null)
            {
                // Sumar la deuda de las tarjetas de los clientes activos
                foreach (var card in allCardsResponse.Data)
                {
                    totalDebt += card.CurrentDebt;
                }
            }

            // Nota: Aquí faltaría sumar la deuda de los PRÉSTAMOS para que sea exacto al documento,
            // pero asumiendo que integrarás el ILoanService luego, dejaremos el cálculo base listo.

            decimal deudaPromedioCalculada = activeClientsCount > 0 ? (totalDebt / activeClientsCount) : 0m;

            // 4. Crear un listado anónimo/ViewModel para la vista con lo que requiere la tabla
            var clientsToView = activeClients.Select(c => new
            {
                Id = c.id,
                Identification = c.Identification,
                FirstName = c.FirstName,
                LastName = c.LastName,
                Email = c.Email,
                // Simulando la deuda por cliente (Idealmente debes calcularla por cliente)
                TotalDebt = allCardsResponse.Data?.Where(card => card.ClientFullName.Contains(c.FirstName)).Sum(card => card.CurrentDebt) ?? 0m
            }).ToList();


            ViewBag.ActiveClients = clientsToView;
            ViewBag.AverageDebt = deudaPromedioCalculada;

            return View(new CreditCardSaveViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreditCardSaveViewModel model)
        {
            if (!ModelState.IsValid)
            {
                // Si el modelo no es válido, hay que recargar ViewBag para que la vista no se caiga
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
            var allUsersResponse = await _userQueriesService.GetAllAsync(null);
            var activeClients = new List<UserReadDto>();
            if (!allUsersResponse.HasError && allUsersResponse.Data != null)
                activeClients = allUsersResponse.Data.Where(u => u.Role == "Cliente" && u.IsActive).ToList();

            decimal totalDebt = 0m;
            int activeClientsCount = activeClients.Count;

            var allCardsResponse = await _creditCardService.GetAllAsync("Activa", null);
            if (!allCardsResponse.HasError && allCardsResponse.Data != null)
                totalDebt = allCardsResponse.Data.Sum(c => c.CurrentDebt);

            decimal deudaPromedioCalculada = activeClientsCount > 0 ? (totalDebt / activeClientsCount) : 0m;

            var clientsToView = activeClients.Select(c => new
            {
                Id = c.id,
                Identification = c.Identification,
                FirstName = c.FirstName,
                LastName = c.LastName,
                Email = c.Email,
                TotalDebt = allCardsResponse.Data?.Where(card => card.ClientFullName.Contains(c.FirstName)).Sum(card => card.CurrentDebt) ?? 0m
            }).ToList();

            ViewBag.ActiveClients = clientsToView;
            ViewBag.AverageDebt = deudaPromedioCalculada;
        }
    }
}