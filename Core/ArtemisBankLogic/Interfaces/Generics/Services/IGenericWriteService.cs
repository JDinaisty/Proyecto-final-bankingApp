using ArtemisBankLogic.DTOs.General;

namespace Application.Interfaces.Generics
{
    /// <summary>
    /// Define el contrato de escritura para los servicios, procesando DTOs y retornando respuestas.
    /// </summary>
    /// <typeparam name="TModel">DTO de Entrada (Write)</typeparam>
    /// <typeparam name="TResponse">DTO o tipo a retornar tras la operación (ej. ReadDto)</typeparam>
    public interface IGenericWriteService<TModel, TResponse> where TModel : WriteDto
    {
        Task<TResponse> CreateAsync(TModel dto);
        Task<TResponse> UpdateAsync(Guid id, TModel dto);
        // Opcionalmente se puede incluir un Delete genérico aquí, aunque en muchos diseños 
        // se coloca de forma explícita en las interfaces específicas para mayor control.
    }
}
