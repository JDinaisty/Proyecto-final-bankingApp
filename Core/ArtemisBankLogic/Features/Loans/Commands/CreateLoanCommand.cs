using MediatR;
using ArtemisBankLogic.DTOs.General;
using System;

namespace ArtemisBankLogic.Features.Loans.Commands
{
    // Esta clase define lo que vamos a devolver al controlador (incluyendo datos para el error 409)
    public class CreateLoanResponse : ResponseDto
    {
        public bool IsHighRiskConflict { get; set; }
        public object? RiskData { get; set; }
        public object? LoanData { get; set; }
    }

    // Esta clase es la que viaja con la información (Implementa IRequest)
    public class CreateLoanCommand : IRequest<CreateLoanResponse>
    {
        public Guid ClientId { get; set; }
        public decimal CapitalAmount { get; set; }
        public int TermInMonths { get; set; }
        public decimal AnnualInterestRate { get; set; }
        public bool ConfirmHighRisk { get; set; }
        public string AdminUserId { get; set; } = string.Empty;
    }
}