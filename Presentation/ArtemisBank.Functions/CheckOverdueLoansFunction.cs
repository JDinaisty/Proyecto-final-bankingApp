using System;
using System.Threading.Tasks;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using ArtemisBankLogic.Interfaces.Services.Admin;

namespace ArtemisBank.Functions
{
    public class CheckOverdueLoansFunction
    {
        private readonly ILogger<CheckOverdueLoansFunction> _logger;
        private readonly ILoanService _loanService;

        public CheckOverdueLoansFunction(ILogger<CheckOverdueLoansFunction> logger, ILoanService loanService)
        {
            _logger = logger;
            _loanService = loanService;
        }

        [Function("CheckOverdueLoans")]
        public async Task Run([TimerTrigger("0 0 0 * * *")] TimerInfo myTimer)
        {
            _logger.LogInformation($"Ejecutando proceso automático de cuotas atrasadas a las: {DateTime.Now}");

            try
            {
                await _loanService.ProcessOverdueLoansAsync();
                _logger.LogInformation("El proceso de revisión de cuotas atrasadas finalizó con éxito.");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error grave al procesar las cuotas atrasadas: {ex.Message}");
            }
        }
    }
}