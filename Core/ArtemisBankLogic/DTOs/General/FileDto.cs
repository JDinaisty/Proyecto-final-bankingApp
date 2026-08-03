namespace ArtemisBankLogic.DTOs.General
{
    /// <summary>
    /// Objeto puro de dominio/aplicación para transportar archivos 
    /// sin depender de IFormFile ni frameworks web.
    /// </summary>
    public class FileDto
    {
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long Length { get; set; }

        // El contenido real del archivo
        public Stream Content { get; set; } = Stream.Null;
    }
}