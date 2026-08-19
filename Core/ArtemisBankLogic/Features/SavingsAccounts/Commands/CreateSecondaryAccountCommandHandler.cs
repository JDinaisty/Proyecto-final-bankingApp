using MediatR;
using Application.Interfaces.Generics;
using Core.Domain.Entities;
using ArtemisBankLogic.DTOs.General;
using Core.Application.Interfaces.Identity;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace ArtemisBankLogic.Features.SavingsAccounts.Commands
{
    public class CreateSecondaryAccountCommandHandler : IRequestHandler<CreateSecondaryAccountCommand, ResponseDto<object>>
    {
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericWriteRepository<SavingsAccount> _savingsWriteRepo;
        private readonly IGenericReadRepository<Loan> _loanReadRepo;
        private readonly IGenericWriteRepository<Transaction> _transactionWriteRepo;
        private readonly IUserQueriesService _userQueriesService;

        public CreateSecondaryAccountCommandHandler(
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericWriteRepository<SavingsAccount> savingsWriteRepo,
            IGenericReadRepository<Loan> loanReadRepo,
            IGenericWriteRepository<Transaction> transactionWriteRepo,
            IUserQueriesService userQueriesService)
        {
            _savingsReadRepo = savingsReadRepo;
            _savingsWriteRepo = savingsWriteRepo;
            _loanReadRepo = loanReadRepo;
            _transactionWriteRepo = transactionWriteRepo;
            _userQueriesService = userQueriesService;
        }

        public async Task<ResponseDto<object>> Handle(CreateSecondaryAccountCommand request, CancellationToken cancellationToken)
        {
            var response = new ResponseDto<object> { HasError = false };

            // 1. Validar que el cliente exista y esté activo
            var userResponse = await _userQueriesService.GetByIdAsync(request.ClientId);
            var user = userResponse?.Data;

            if (user == null || !user.IsActive)
            {
                response.HasError = true;
                response.Error = "NOT_FOUND"; // Etiqueta para devolver 404 en el controller
                return response;
            }

            // 2. Validar que tenga una cuenta principal activa
            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var hasMainAccount = allAccounts.Any(a => a.ClientId == request.ClientId && a.Type == "Principal" && a.Status == "Activa");

            if (!hasMainAccount)
            {
                response.HasError = true;
                response.Error = "El cliente debe tener una cuenta de ahorro principal activa antes de asignarle una cuenta secundaria.";
                return response;
            }

            // 3. Generar número de cuenta único (no debe existir en cuentas ni préstamos)
            var allLoans = await _loanReadRepo.GetAllAsync();
            string newAccountNumber = GenerateUniqueAccountNumber(allAccounts.Select(a => a.AccountNumber), allLoans.Select(l => l.LoanNumber));

            // 4. Crear la cuenta
            var newAccount = new SavingsAccount
            {
                AccountNumber = newAccountNumber,
                ClientId = request.ClientId,
                Balance = request.InitialBalance,
                Type = "Secundaria",
                Status = "Activa"
                // Nota: Asegúrate de tener AdminUserId en SavingsAccount si lo pide tu BD, de lo contrario lo obviamos.
            };

            await _savingsWriteRepo.CreateAsync(newAccount);

            // 5. Registrar transacción inicial si el balance es > 0
            if (request.InitialBalance > 0)
            {
                var trans = new Transaction
                {
                    TransactionDate = DateTime.UtcNow,
                    Amount = request.InitialBalance,
                    TransactionType = "CRÉDITO",
                    Origin = "ASIGNACIÓN INICIAL",
                    Beneficiary = newAccount.AccountNumber,
                    Status = "APROBADA",
                    SavingsAccountId = newAccount.Id
                };
                await _transactionWriteRepo.CreateAsync(trans);
            }

            // 6. Devolver los datos para el JSON 201 Created
            response.Data = new
            {
                id = newAccount.Id,
                accountNumber = newAccount.AccountNumber,
                clientId = newAccount.ClientId,
                clientFullName = $"{user.FirstName} {user.LastName}",
                balance = newAccount.Balance,
                type = newAccount.Type,
                status = newAccount.Status,
                createdAt = DateTime.UtcNow
            };

            return response;
        }

        private string GenerateUniqueAccountNumber(IEnumerable<string> existingAccounts, IEnumerable<string> existingLoans)
        {
            var random = new Random();
            string number;
            do
            {
                number = random.Next(100000000, 999999999).ToString();
            } while (existingAccounts.Contains(number) || existingLoans.Contains(number));
            return number;
        }
    }
}