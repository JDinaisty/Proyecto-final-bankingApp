using Application.Interfaces.Generics;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.LoanVM;
using AutoMapper;
using Core.Application.Interfaces.Identity;
using Core.Application.Interfaces.Services;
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
    public class LoanController : Controller
    {
        private readonly ILoanService _loanService;
        private readonly IGenericReadRepository<Loan> _loanReadRepo;
        private readonly IGenericReadRepository<CreditCard> _creditCardReadRepo;
        private readonly IGenericReadRepository<AmortizationQuota> _quotaReadRepo; // <-- NUEVO: Repositorio de Cuotas
        private readonly IUserQueriesService _userQueriesService;
        private readonly IMapper _mapper;

        public LoanController(
            ILoanService loanService,
            IGenericReadRepository<Loan> loanReadRepo,
            IGenericReadRepository<CreditCard> creditCardReadRepo,
            IGenericReadRepository<AmortizationQuota> quotaReadRepo, // <-- NUEVO
            IUserQueriesService userQueriesService,
            IMapper mapper)
        {
            _loanService = loanService;
            _loanReadRepo = loanReadRepo;
            _creditCardReadRepo = creditCardReadRepo;
            _quotaReadRepo = quotaReadRepo; // <-- NUEVO
            _userQueriesService = userQueriesService;
            _mapper = mapper;
        }

        // --- 1. PANTALLA INICIAL (LISTADO) ---
        [HttpGet]
        public async Task<IActionResult> Index(string? identification, string status = "Activos", int page = 1)
        {
            int pageSize = 20;
            var loans = await _loanReadRepo.GetAllAsync();

            var activeClients = await _userQueriesService.GetUsersByRoleAsync("Cliente", true);
            var inactiveClients = await _userQueriesService.GetUsersByRoleAsync("Cliente", false);
            var allClients = activeClients.Data.Concat(inactiveClients.Data).ToList();

            if (status == "Activos")
                loans = loans.Where(l => l.Status == "Activo").ToList();
            else if (status == "Completados")
                loans = loans.Where(l => l.Status == "Completado").ToList();

            if (!string.IsNullOrEmpty(identification))
            {
                var searchClient = allClients.FirstOrDefault(c => c.Identification == identification);

                if (searchClient == null)
                {
                    ViewBag.Error = "No existe un cliente registrado con esta cédula.";
                    loans = new List<Loan>();
                }
                else
                {
                    loans = loans.Where(l => l.ClientId.ToString().ToLower() == searchClient.id.ToString().ToLower()).ToList();
                    if (!loans.Any())
                        ViewBag.Error = "Este cliente no tiene préstamos registrados.";
                }
            }

            var sortedLoans = loans.OrderByDescending(l => l.Id).ToList();
            var pagedLoans = sortedLoans.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            var viewModels = _mapper.Map<List<LoanViewModel>>(pagedLoans);

            // NUEVO: Traemos todas las cuotas de la base de datos
            var allQuotas = await _quotaReadRepo.GetAllAsync();

            foreach (var vm in viewModels)
            {
                // Asignamos el nombre
                var clientObj = allClients.FirstOrDefault(c => c.id.ToString().ToLower() == vm.ClientId.ToString().ToLower());
                vm.ClientFullName = clientObj != null ? $"{clientObj.FirstName} {clientObj.LastName}" : "Desconocido";

                // NUEVO: Filtramos y contamos las cuotas exactas de este préstamo
                var loanQuotas = allQuotas.Where(q => q.LoanId == vm.Id).ToList();
                vm.TotalInstallments = loanQuotas.Count;
                vm.PaidInstallments = loanQuotas.Count(q => q.PaymentStatus == "Pagada");
                vm.ClientPaymentStatus = loanQuotas.Any(q => q.IsLate) ? "En mora" : "Al día";
            }

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(sortedLoans.Count / (double)pageSize);
            ViewBag.CurrentStatus = status;
            ViewBag.Identification = identification;

            return View(viewModels);
        }

        // --- 2. ASIGNAR PRÉSTAMO (GET) ---
        [HttpGet]
        public async Task<IActionResult> Create(string? identification)
        {
            await LoadClientsToViewBag(identification);
            return View(new LoanSaveViewModel());
        }

        // --- 3. ASIGNAR PRÉSTAMO (POST) ---
        [HttpPost]
        public async Task<IActionResult> Create(LoanSaveViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                await LoadClientsToViewBag();
                return View(vm);
            }

            string adminName = User.Identity?.Name ?? "Administrador";
            var response = await _loanService.AssignLoanAsync(vm, adminName);

            if (response.HasError)
            {
                if (response.Error != null && response.Error.Contains("alto riesgo"))
                {
                    ViewBag.WarningMessage = response.Error;
                    ViewBag.ShowConfirmRisk = true;
                    await LoadClientsToViewBag();
                    return View(vm);
                }

                ModelState.AddModelError(string.Empty, response.Error ?? "Error desconocido al procesar.");
                await LoadClientsToViewBag();
                return View(vm);
            }

            return RedirectToAction(nameof(Index));
        }

        // --- 4. VER DETALLES / TABLA DE AMORTIZACIÓN ---
        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var loans = await _loanReadRepo.GetAllAsync();
            var loan = loans.FirstOrDefault(l => l.Id == id);

            if (loan == null) return NotFound();

            var vm = _mapper.Map<LoanViewModel>(loan);

            var activeClients = await _userQueriesService.GetUsersByRoleAsync("Cliente", true);
            var inactiveClients = await _userQueriesService.GetUsersByRoleAsync("Cliente", false);
            var allClients = activeClients.Data.Concat(inactiveClients.Data).ToList();

            var clientObj = allClients.FirstOrDefault(c => c.id .ToString().ToLower() == vm.ClientId.ToString().ToLower());
            vm.ClientFullName = clientObj != null ? $"{clientObj.FirstName} {clientObj.LastName}" : "Desconocido";

            // NUEVO: Buscamos las cuotas directamente con el repositorio
            var allQuotas = await _quotaReadRepo.GetAllAsync();
            var loanQuotasEntities = allQuotas.Where(q => q.LoanId == id).OrderBy(q => q.InstallmentNumber).ToList();

            if (loanQuotasEntities.Any())
            {
                ViewBag.AmortizationTable = _mapper.Map<List<AmortizationQuotaViewModel>>(loanQuotasEntities);
            }
            else
            {
                ViewBag.AmortizationTable = new List<AmortizationQuotaViewModel>();
            }

            return View(vm);
        }

        // --- 5. EDITAR TASA DE INTERÉS (GET) ---
        [HttpGet]
        public async Task<IActionResult> Edit(Guid id)
        {
            var loans = await _loanReadRepo.GetAllAsync();
            var loan = loans.FirstOrDefault(l => l.Id == id);

            if (loan == null || loan.Status != "Activo") return RedirectToAction(nameof(Index));

            var vm = new LoanUpdateRateViewModel
            {
                Id = loan.Id,
                AnnualInterestRate = loan.AnnualInterestRate
            };
            return View(vm);
        }

        // --- 6. EDITAR TASA DE INTERÉS (POST) ---
        [HttpPost]
        public async Task<IActionResult> Edit(LoanUpdateRateViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var response = await _loanService.UpdateInterestRateAsync(vm.Id, vm.AnnualInterestRate);

            if (response.HasError)
            {
                ModelState.AddModelError(string.Empty, response.Error ?? "No se pudo actualizar la tasa.");
                return View(vm);
            }

            return RedirectToAction(nameof(Index));
        }

        // --- METODO DE AYUDA ---
        private async Task LoadClientsToViewBag(string? identification = null)
        {
            var activeClients = await _userQueriesService.GetUsersByRoleAsync("Cliente", true);
            var loans = await _loanReadRepo.GetAllAsync();
            var cards = await _creditCardReadRepo.GetAllAsync();

            decimal totalSystemDebt = loans.Where(l => l.Status == "Activo").Sum(l => l.PendingAmount) +
                                      cards.Where(c => c.Status == "Activa").Sum(c => c.CurrentDebt);

            ViewBag.AverageSystemDebt = activeClients.Data.Any() ? totalSystemDebt / activeClients.Data.Count : 0;

            var eligible = activeClients.Data.Where(c => !loans.Any(l => l.ClientId.ToString().ToLower() == c.id.ToString().ToLower() && l.Status == "Activo")).ToList();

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
    }
}