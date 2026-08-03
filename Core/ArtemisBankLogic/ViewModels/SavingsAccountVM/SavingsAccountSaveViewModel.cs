using System.ComponentModel.DataAnnotations;

namespace ArtemisBankLogic.ViewModels.SavingsAccountVM
{
    public class SavingsAccountSaveViewModel
    {
        [Required(ErrorMessage = "Debe seleccionar un cliente para continuar.")]
        [Display(Name = "Cliente")]
        public Guid ClientId { get; set; }

        [Required(ErrorMessage = "El balance inicial es requerido.")]
        [Range(0, (double)decimal.MaxValue, ErrorMessage = "El balance inicial no puede ser negativo.")]
        [Display(Name = "Balance inicial")]
        public decimal InitialBalance { get; set; }
    }
}
