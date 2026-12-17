using System.ComponentModel.DataAnnotations;

namespace DEDKR.Identity.WebAPI.DTOs.Application
{
    public class ApplicationStoreDTO
    {
        [Required(ErrorMessage = "Tətbiqin adı mütləq daxil edilməlidir.")]
        [MaxLength(255, ErrorMessage = "Tətbiqin adı 255 simvoldan çox ola bilməz.")]
        public string Name { get; set; } = null!;

        [Required(ErrorMessage = "Tətbiqin kodu mütləq daxil edilməlidir.")]
        [MaxLength(100)]
        [RegularExpression(
            @"^[a-z0-9]+(?:-[a-z0-9]+)*$",
            ErrorMessage = "Tətbiqin kodu düzgün formatda deyil.")]
        public string Code { get; set; } = null!;

        public string? Description { get; set; }

        [Required(ErrorMessage = "Client ID mütləq daxil edilməlidir.")]
        [MaxLength(255)]
        [RegularExpression(
            @"^[a-z0-9]+(?:-[a-z0-9]+)*$",
            ErrorMessage = "Client ID düzgün formatda deyil.")]
        public string ClientId { get; set; } = null!;

        [Required(ErrorMessage = "Tətbiqin URL ünvanı mütləq daxil edilməlidir.")]
        [Url(ErrorMessage = "Tətbiqin URL ünvanı düzgün deyil.")]
        [MaxLength(2048)]
        public string BaseUrl { get; set; } = null!;

        [Url(ErrorMessage = "İkon URL ünvanı düzgün deyil.")]
        [MaxLength(2048)]
        public string? IconUrl { get; set; }

        [Url(ErrorMessage = "Loqo URL ünvanı düzgün deyil.")]
        [MaxLength(2048)]
        public string? LogoUrl { get; set; }

        [Range(0, int.MaxValue,
            ErrorMessage = "Sıralama nömrəsi mənfi ola bilməz.")]
        public int DisplayOrder { get; set; }

        public bool IsEnabled { get; set; } = true;

        public bool IsVisible { get; set; } = true;

        public bool IsUnderMaintenance { get; set; }
    }
}