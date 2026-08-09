using ArtemisBankLogic.ViewModels.DashboardVM;

namespace Core.Application.Interfaces.Services
{
    // Responsable de calcular los indicadores del Dashboard
    public interface IDashboardService
    {
        Task<AdminDashboardViewModel> GetAdminDashboardAsync();
    }
}