using ArtemisBankLogic.DTOs.General;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ArtemisBankLogic.DTOs.Transaction
{
    public class CreditCardPaymentWriteDto : WriteDto
    {
        public required string SourceAccountNumber { get; set; }
        public required string CreditCardNumber { get; set; } // Identificador completo en API
        public required decimal Amount { get; set; }
    }
}
