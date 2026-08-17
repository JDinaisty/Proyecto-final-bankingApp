using System;
using System.Security.Claims;
using System.Threading.Tasks;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.ViewModels.ClientTransactionVM;
using Core.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Presentation.WebApp.Controllers
{
    [Authorize(Roles = "Cliente")]
    public class CashAdvanceController : Controller
    {
        private readonly ICashAdvanceService _cashAdvanceService;
        private readonly ICreditCardService _creditCardService; // Para llenar los selectores (decomentar cuando exista)
        //private readonly ISavingsAccountService _savingsAccountService; // Para llenar los selectores (decomentar cuando exista)

        public CashAdvanceController(
            ICashAdvanceService cashAdvanceService,
            ICreditCardService creditCardService)
            // ISavingsAccountService savingsAccountService)
        {
            _cashAdvanceService = cashAdvanceService;
            _creditCardService = creditCardService;
            // _savingsAccountService = savingsAccountService;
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
                // Si el error fue por correo, el proceso fue exitoso de todas formas.
                // En nuestra lógica de servicio, atrapamos el error del correo internamente,
                // así que si llega aquí con HasError = true, significa que falló financieramente o por validación.
                TempData["ErrorMessage"] = response.Error;
                await LoadDropdownsAsync();
                return View("Index", model);
            }

            TempData["SuccessMessage"] = "Avance de efectivo realizado exitosamente.";
            return RedirectToAction("Index", "Home"); // Redirige al Home del Cliente
        }

        private async Task LoadDropdownsAsync()
        {
            var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            // TODO: Implementar métodos en tus servicios de lectura para traer los productos propios del cliente
            // y llenar los ViewBag para renderizar los SelectLists en la vista.
            
            var clientCards = await _creditCardService.GetAllAsync(clientId);
            // var clientAccounts = await _savingsAccountService.GetAllByClientIdAsync(clientId);
            
            //ViewBag.Cards = new SelectList(clientCards, "Id", "MaskedCardNumber");
            // ViewBag.Accounts = new SelectList(clientAccounts, "Id", "AccountNumber");
        }
    }
}