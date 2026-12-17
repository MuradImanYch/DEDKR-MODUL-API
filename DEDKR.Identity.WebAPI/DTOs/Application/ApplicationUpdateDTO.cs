using System.ComponentModel.DataAnnotations;

namespace DEDKR.Identity.WebAPI.DTOs.Application
{
    public class ApplicationUpdateDTO
    {
        [Required]
        [MaxLength(255)]
        public string Name { get; set; } = null!;

        public string? Description { get; set; }

        [Required]
        [Url]
        [MaxLength(2048)]
        public string BaseUrl { get; set; } = null!;

        [Url]
        [MaxLength(2048)]
        public string? IconUrl { get; set; }

        [Url]
        [MaxLength(2048)]
        public string? LogoUrl { get; set; }

        [Range(0, int.MaxValue)]
        public int DisplayOrder { get; set; }

        public bool IsEnabled { get; set; }

        public bool IsVisible { get; set; }

        public bool IsUnderMaintenance { get; set; }

        [Range(1, long.MaxValue)]
        public long Version { get; set; }
    }
}
