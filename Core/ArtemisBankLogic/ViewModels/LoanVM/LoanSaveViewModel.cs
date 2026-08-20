using System.ComponentModel.DataAnnotations;

namespace ArtemisBankLogic.ViewModels.LoanVM
{
    public class LoanSaveViewModel
    {
        [Required(ErrorMessage = "Debe seleccionar un cliente para continuar.")]
        public Guid ClientId { get; set; }

        [Required(ErrorMessage = "El plazo del préstamo es requerido.")]
        [Display(Name = "Plazo del préstamo (meses)")]
        public int TermInMonths { get; set; }

        [Required(ErrorMessage = "El monto a prestar es requerido.")]
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "El monto a prestar debe ser mayor que cero.")]
        [Display(Name = "Monto a prestar")]
        public decimal CapitalAmount { get; set; }

        [Required(ErrorMessage = "La tasa de interés anual es requerida.")]
        [Range(0.01, 100.00, ErrorMessage = "La tasa de interés debe ser un porcentaje positivo entre 0.01% y 100%.")]
        [Display(Name = "Tasa de interés anual (%)")]
        public decimal AnnualInterestRate { get; set; }

        public bool ConfirmHighRisk { get; set; }
    }
}
