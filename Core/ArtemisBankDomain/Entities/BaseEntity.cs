using System;

namespace Core.Domain.Entities
{
    /// <summary>
    /// Entidad base de la cual heredan todas las entidades del dominio.
    /// </summary>
    public abstract class BaseEntity
    {
        public Guid Id { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        public bool IsActive { get; set; } = true;
    }
}