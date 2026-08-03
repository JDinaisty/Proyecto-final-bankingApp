namespace ArtemisBankLogic.DTOs.General;

/// <summary>
/// Clase abstracta (record) base que representa los DTOs utilizados para lectura (Consultas).
/// Asegura que todo DTO de lectura tenga al menos un identificador.
/// </summary>
/// <param name="id">Id de la entidad que representa</param>
public abstract record ReadDto(Guid id);