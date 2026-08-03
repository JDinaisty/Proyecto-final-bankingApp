using ArtemisBankLogic.DTOs.General;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ArtemisBankLogic.DTOs.Loan
{
    public class LoanWriteDto : WriteDto
    {
        public required Guid ClientId { get; set; }
        public required decimal CapitalAmount { get; set; }
        public required int TermInMonths { get; set; }
        public required decimal AnnualInterestRate { get; set; }
        public bool ConfirmHighRisk { get; set; } = false;
    }
}
