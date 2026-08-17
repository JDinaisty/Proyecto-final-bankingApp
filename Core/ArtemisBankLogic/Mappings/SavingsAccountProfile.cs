using ArtemisBankLogic.ViewModels.SavingsAccountVM;
using AutoMapper;
using Core.Application.DTOs.SavingsAccounts;
using Core.Domain.Entities;

namespace Core.Application.Mappings
{
    public class SavingsAccountProfile : Profile
    {
        public SavingsAccountProfile()
        {
            // Entidad -> Read DTO
            CreateMap<SavingsAccount, SavingsAccountReadDto>()
                .ForMember(dest => dest.ClientFullName, opt => opt.Ignore()) // Se llena en el servicio
                .ForMember(dest => dest.Identification, opt => opt.Ignore()); // Se llena en el servicio

            // ViewModels (Input) -> Write DTOs
            CreateMap<SavingsAccountSaveViewModel, SavingsAccountWriteDto>();

            // Read DTOs -> ViewModels (Para la UI)
            CreateMap<SavingsAccountReadDto, SavingsAccountViewModel>();

            // --- NUEVOS MAPEOS DIRECTOS PARA EL CONTROLADOR (UI) ---

            // Mapeo: Entidad -> ViewModel (Listado y Cancelar)
            CreateMap<SavingsAccount, SavingsAccountViewModel>()
                // Ignoramos el nombre del cliente porque lo buscamos en el Identity Service (Controlador)
                .ForMember(dest => dest.ClientFullName, opt => opt.Ignore());

            // Mapeo: Entidad -> ViewModel (Historial de transacciones)
            CreateMap<Transaction, TransactionHistoryViewModel>()
                // Le decimos que la propiedad 'Date' del ViewModel viene de 'TransactionDate' de la entidad
                .ForMember(dest => dest.Date, opt => opt.MapFrom(src => src.TransactionDate));

            CreateMap<SavingsAccount, SavingsAccountDetailsReadDto>()
                .ForMember(dest => dest.ClientFullName, opt => opt.Ignore())
                .ForMember(dest => dest.Identification, opt => opt.Ignore());
        }
    }
}