namespace Application.Interfaces.Generics;

public interface IStatusService<TResponse>
{
    Task<TResponse> ActivateAsync(Guid id);
    Task<TResponse> DeactivateAsync(Guid id);
}
