using Application.Interfaces.Generics;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.ViewModels.LoanVM;
using Core.Application.Interfaces.Identity;
using Core.Application.Interfaces.Services;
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
    public class LoanController : Controller
    {
        private readonly ILoanService _loanService;
        private readonly IGenericReadRepository<Loan> _loanReadRepo;
        private readonly IGenericReadRepository<CreditCard> _creditCardReadRepo;
        private readonly IUserQueriesService _userQueriesService;

        public LoanController(
            ILoanService loanService,
            IGenericReadRepository<Loan> loanReadRepo,
            IGenericReadRepository<CreditCard> creditCardReadRepo,
            IUserQueriesService userQueriesService)
        {
            _loanService = loanService;
            _loanReadRepo = loanReadRepo;
            _creditCardReadRepo = creditCardReadRepo;
            _userQueriesService = userQueriesService;
        }

        // --- 1. PANTALLA INICIAL (LISTADO) ---
        [HttpGet]
        public async Task<IActionResult> Index(string identification, string status = "Activos", int page = 1)
        {
            int pageSize = 20;
            var loans = await _loanReadRepo.GetAllAsync();

            if (status == "Activos")
                loans = loans.Where(l => l.Status == "Activo").ToList();
            else if (status == "Completados")
                loans = loans.Where(l => l.Status == "Completado").ToList();

            if (!string.IsNullOrEmpty(identification))
            {
                var clients = await _userQueriesService.GetUsersByRoleAsync("Cliente", true);
                var client = clients.FirstOrDefault(c => c.Identification == identification);

                if (client == null)
                {
                    ViewBag.Error = "No existe un cliente registrado con esta cédula.";
                    loans = new List<Loan>();
                }
                else
                {
                    loans = loans.Where(l => l.ClientId == client.Id).ToList();
                    if (!loans.Any())
                        ViewBag.Error = "Este cliente no tiene préstamos registrados.";
                }
            }

            var sortedLoans = loans.OrderByDescending(l => l.Id).ToList();
            var pagedLoans = sortedLoans.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            var viewModels = pagedLoans.Select(l => new LoanViewModel
            {
                Id = l.Id,
                LoanNumber = l.LoanNumber,
                CapitalAmount = l.CapitalAmount,
                AnnualInterestRate = l.AnnualInterestRate,
                TermInMonths = l.TermInMonths,
                PendingAmount = l.PendingAmount,
                Status = l.Status,
                TotalInstallments = l.AmortizationQuotas?.Count ?? 0,
                PaidInstallments = l.AmortizationQuotas?.Count(q => q.PaymentStatus == "Pagada") ?? 0,
                ClientPaymentStatus = l.AmortizationQuotas != null && l.AmortizationQuotas.Any(q => q.IsLate) ? "En mora" : "Al día"
            }).ToList();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(sortedLoans.Count / (double)pageSize);
            ViewBag.CurrentStatus = status;
            ViewBag.Identification = identification;

            return View(viewModels);
        }

        // --- 2. ASIGNAR PRÉSTAMO (GET) ---
        [HttpGet]
        public async Task<IActionResult> Create(string identification)
        {
            // Pasamos la cédula para filtrar si el usuario usó el buscador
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

            var vm = new LoanViewModel
            {
                Id = loan.Id,
                LoanNumber = loan.LoanNumber,
                CapitalAmount = loan.CapitalAmount,
                AnnualInterestRate = loan.AnnualInterestRate,
                TermInMonths = loan.TermInMonths,
                Status = loan.Status
            };

            if (loan.AmortizationQuotas != null)
            {
                var quotasVm = loan.AmortizationQuotas.Select(q => new AmortizationQuotaViewModel
                {
                    InstallmentNumber = q.InstallmentNumber,
                    DueDate = q.DueDate,
                    InstallmentAmount = q.InstallmentAmount,
                    InterestAmount = q.InterestAmount,
                    CapitalAmount = q.CapitalAmount,
                    PendingInstallmentAmount = q.PendingInstallmentAmount,
                    PaymentStatus = q.PaymentStatus,
                    IsLate = q.IsLate
                }).OrderBy(q => q.InstallmentNumber).ToList();

                ViewBag.AmortizationTable = quotasVm;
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

        // --- METODO DE AYUDA: Carga clientes, buscador y promedios ---
        private async Task LoadClientsToViewBag(string identification = null)
        {
            var activeClients = await _userQueriesService.GetUsersByRoleAsync("Cliente", true);
            var loans = await _loanReadRepo.GetAllAsync();
            var cards = await _creditCardReadRepo.GetAllAsync();

            // 1. Calcular promedio de deuda del sistema
            decimal totalSystemDebt = loans.Where(l => l.Status == "Activo").Sum(l => l.PendingAmount) +
                                      cards.Where(c => c.Status == "Activa").Sum(c => c.CurrentDebt);

            ViewBag.AverageSystemDebt = activeClients.Any() ? totalSystemDebt / activeClients.Count : 0;

            // 2. Filtrar clientes que no tienen préstamos activos
            var eligible = activeClients.Where(c => !loans.Any(l => l.ClientId == c.Id && l.Status == "Activo")).ToList();

            // 3. Aplicar filtro de búsqueda por cédula si existe
            if (!string.IsNullOrEmpty(identification))
            {
                eligible = eligible.Where(c => c.Identification == identification).ToList();
            }

            // 4. Mapear datos exactos para la tabla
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
    }
}