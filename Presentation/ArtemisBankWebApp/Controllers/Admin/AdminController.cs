using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Application.Interfaces.Services;
using System.Threading.Tasks;

namespace ArtemisBankWebApp.Controllers.Admin
{
    // Protegemos el controlador para que SOLO el Administrador tenga acceso
    [Authorize(Roles = "Administrador")]
    public class AdminController : Controller
    {
        private readonly IDashboardService _dashboardService;

        // Inyectamos el servicio
        public AdminController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        // Esta acción cargará el Home del Administrador
        public async Task<IActionResult> Index()
        {
            // Obtenemos los indicadores desde la capa de lógica
            var viewModel = await _dashboardService.GetAdminDashboardAsync();

            return View(viewModel);
        }
    }
}