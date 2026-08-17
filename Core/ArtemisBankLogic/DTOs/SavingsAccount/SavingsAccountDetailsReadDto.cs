using ArtemisBankLogic.DTOs.Transaction;

namespace Core.Application.DTOs.SavingsAccounts
{
    public class SavingsAccountDetailsReadDto
    {
        public Guid Id { get; set; }
        public string AccountNumber { get; set; } = string.Empty;
        public Guid ClientId { get; set; }

        // Campos calculados/mapeados
        public string ClientFullName { get; set; } = string.Empty;
        public string Identification { get; set; } = string.Empty;

        public decimal Balance { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }

        // Historial de transacciones de esta cuenta
        public IReadOnlyList<TransactionReadDto> Transactions { get; set; } = new List<TransactionReadDto>();
    }
}