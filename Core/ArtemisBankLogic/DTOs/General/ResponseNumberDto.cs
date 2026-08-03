namespace ArtemisBankLogic.DTOs.General
{
    public class ResponseNumberDto
    {
        public required string Phone { get; set; }
        public bool HasError { get; set; }
        public string? Error { get; set; }
    }
}
