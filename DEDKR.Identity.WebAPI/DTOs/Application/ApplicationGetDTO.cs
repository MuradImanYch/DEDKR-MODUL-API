using DEDKR.Identity.WebAPI.Enums;

namespace DEDKR.Identity.WebAPI.DTOs.Application
{
    public class ApplicationGetDTO
    {
        public Guid Uid { get; set; }

        public Guid? KeycloakClientId { get; set; }

        public string Name { get; set; } = null!;

        public string Code { get; set; } = null!;

        public string ClientId { get; set; } = null!;

        public string? Description { get; set; }

        public string BaseUrl { get; set; } = null!;

        public string? IconUrl { get; set; }

        public string? LogoUrl { get; set; }

        public int DisplayOrder { get; set; }

        public bool IsEnabled { get; set; }

        public bool IsVisible { get; set; }

        public bool IsUnderMaintenance { get; set; }

        public SynchronizationStatus SynchronizationStatus
        {
            get; set;
        }

        public DateTimeOffset? LastSynchronizedAt
        {
            get; set;
        }

        public string? SynchronizationError { get; set; }

        public long Version { get; set; }

        public long SynchronizedVersion { get; set; }
    }
}
