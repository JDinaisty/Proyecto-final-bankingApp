namespace ArtemisBankLogic.DTOs.General
{
    /// <summary>
    /// DTO base para respuestas estandarizadas.
    /// </summary>
    public class ResponseDto
    {
        public required bool HasError { get; set; }
        public string? Error { get; set; }
    }

    /// <summary>
    /// DTO genérico para devolver datos junto con la bandera de error.
    /// </summary>
    /// <typeparam name="T">Tipo de dato que se retornará (ej. List<UserReadDto>)</typeparam>
    public class ResponseDto<T> : ResponseDto
    {
        public T? Data { get; set; }
        public object FirstName { get; internal set; }
    }
}