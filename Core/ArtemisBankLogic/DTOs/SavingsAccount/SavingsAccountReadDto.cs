using ArtemisBankLogic.DTOs.General;
using System;

namespace Core.Application.DTOs.SavingsAccounts
{
    public record SavingsAccountReadDto(
        Guid id,
        string AccountNumber,
        Guid ClientId,
        string ClientFullName,
        string Identification,
        decimal Balance,
        string Type,
        string Status,
        DateTime CreatedAt
    ) : ReadDto(id)
    {
        // CONSTRUCTOR VACÍO ADAPTADO PARA AUTOMAPPER
        public SavingsAccountReadDto() : this(
            Guid.Empty,          // id
            string.Empty,        // AccountNumber
            Guid.Empty,          // ClientId
            string.Empty,        // ClientFullName
            string.Empty,        // Identification
            0m,                  // Balance
            string.Empty,        // Type
            string.Empty,        // Status
            DateTime.MinValue    // CreatedAt
        )
        {
        }
    }
}
