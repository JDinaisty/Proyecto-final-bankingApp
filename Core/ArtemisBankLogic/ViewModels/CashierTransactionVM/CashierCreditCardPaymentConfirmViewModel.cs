using System;

namespace ArtemisBankLogic.ViewModels.CashierTransactionVM
{
    public class CashierCreditCardPaymentConfirmViewModel
    {
        public Guid SourceAccountId { get; set; }
        public Guid CreditCardId { get; set; }
        public string SourceOwnerName { get; set; } = string.Empty;
        public string SourceAccountNumber { get; set; } = string.Empty;
        public string CardOwnerName { get; set; } = string.Empty;
        public string CardLastFourDigits { get; set; } = string.Empty;
        public decimal EnteredAmount { get; set; }
        public decimal EffectiveAmount { get; set; }
        public string SourceOwnerEmail { get; set; } = string.Empty;
        public string CardOwnerEmail { get; set; } = string.Empty;
    }
}