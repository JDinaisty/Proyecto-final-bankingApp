using ArtemisBankLogic.ViewModels.DashboardVM;
using Core.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading.Tasks;

namespace ArtemisBankWebApp.Controllers.Cashier
{
    // REGLA: Solo los usuarios con rol Cajero podrán acceder a esta pantalla
    [Authorize(Roles = "Cajero")]
    public class CashierController : Controller
    {
        private readonly IDashboardService _dashboardService;

        public CashierController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        public async Task<IActionResult> Index()
        {
            // Extraemos el ID del cajero que inició sesión en este momento
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login", "Account");
            }

            // Consultamos sus indicadores operativos del día
            var dashboardData = await _dashboardService.GetCashierDashboardAsync(userId);

            return View(dashboardData);
        }
    }
}