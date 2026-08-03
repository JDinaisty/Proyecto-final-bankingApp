using System.ComponentModel.DataAnnotations;

namespace ArtemisBankLogic.ViewModels.LoanVM
{
    public class LoanUpdateRateViewModel
    {
        public Guid Id { get; set; }

        [Required(ErrorMessage = "La tasa de interés anual es requerida.")]
        [Range(0, (double)decimal.MaxValue, ErrorMessage = "La tasa de interés anual no puede ser negativa.")]
        [Display(Name = "Nueva tasa de interés anual (%)")]
        public decimal AnnualInterestRate { get; set; }
    }
}
