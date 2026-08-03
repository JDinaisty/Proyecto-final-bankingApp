using System;

namespace Core.Application.DTOs.Filters
{
    public class PropertyFilterDto
    {
        public string? Code { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public int? Rooms { get; set; }
        public int? Bathrooms { get; set; }
        public Guid? PropertyTypeId { get; set; }
    }
}