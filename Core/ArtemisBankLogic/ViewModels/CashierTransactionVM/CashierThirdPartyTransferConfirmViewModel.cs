using System;

namespace ArtemisBankLogic.ViewModels.CashierTransactionVM
{
    public class CashierThirdPartyTransferConfirmViewModel
    {
        public Guid SourceAccountId { get; set; }
        public Guid DestinationAccountId { get; set; }
        public string SourceOwnerName { get; set; } = string.Empty;
        public string SourceAccountNumber { get; set; } = string.Empty;
        public string DestinationOwnerName { get; set; } = string.Empty;
        public string DestinationAccountNumber { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string SourceOwnerEmail { get; set; } = string.Empty;
        public string DestinationOwnerEmail { get; set; } = string.Empty;
    }
}