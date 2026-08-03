namespace ArtemisBankLogic.DTOs.General
{
    public class ResponseDto
    {
        public required bool HasError { get; set; }
        public string Error { get; set; }
    }
}
