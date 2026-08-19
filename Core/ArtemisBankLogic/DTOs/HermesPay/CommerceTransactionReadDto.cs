using System;

namespace Core.Application.DTOs.HermesPay
{
    public class CommerceTransactionReadDto
    {
        public string Id { get; set; } = string.Empty;
        public string TransactionDate { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string CardLastFourDigits { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }
}