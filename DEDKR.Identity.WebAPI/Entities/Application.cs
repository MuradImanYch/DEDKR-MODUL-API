using DEDKR.Identity.WebAPI.Common.Entities;
using DEDKR.Identity.WebAPI.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DEDKR.Identity.WebAPI.Entities
{
    [Table(name: "applications", Schema = "dbo")]
    public class Application : BaseEntity<Guid, DateTimeOffset>
    {

        [Required]
        [Column(name: "name", Order = 8, TypeName = "varchar(255)")]
        public string Name { get; set; } = null!;

        [Required]
        [Column(name: "code", Order = 9, TypeName = "varchar(100)")]
        public string Code { get; set; } = null!;

        [Column(name: "description", Order = 10, TypeName = "nvarchar(max)")]
        public string? Description { get; set; }


        [Column(name: "keycloak_client_id", Order = 11, TypeName = "uniqueidentifier")]
        public Guid? KeycloakClientId { get; set; }

        [Required]
        [Column(name: "client_id", Order = 12, TypeName = "varchar(255)")]
        public string ClientId { get; set; } = null!;

        [Required]
        [Column(name: "protocol", Order = 13, TypeName = "varchar(50)")]
        public string Protocol { get; set; } = "openid-connect";


        [Column(name: "root_url", Order = 14, TypeName = "varchar(2048)")]
        public string? RootUrl { get; set; }

        [Required]
        [Column(name: "base_url", Order = 15, TypeName = "varchar(2048)")]
        public string BaseUrl { get; set; } = null!;

        [Column(name: "admin_url", Order = 16, TypeName = "varchar(2048)")]
        public string? AdminUrl { get; set; }

        [Column(name: "redirect_uris", Order = 17, TypeName = "nvarchar(max)")]
        public string[] RedirectUris { get; set; } = [];

        [Column(name: "web_origins", Order = 18, TypeName = "nvarchar(max)")]
        public string[] WebOrigins { get; set; } = [];


        [Column(name: "is_enabled", Order = 19, TypeName = "bit")]
        public bool IsEnabled { get; set; } = true;

        [Column(name: "is_public_client", Order = 20, TypeName = "bit")]
        public bool IsPublicClient { get; set; } = true;

        [Column(name: "standard_flow_enabled", Order = 21, TypeName = "bit")]
        public bool StandardFlowEnabled { get; set; } = true;

        [Column(name: "direct_access_grants_enabled", Order = 22, TypeName = "bit")]
        public bool DirectAccessGrantsEnabled { get; set; }

        [Column(name: "implicit_flow_enabled", Order = 23, TypeName = "bit")]
        public bool ImplicitFlowEnabled { get; set; }

        [Column(name: "service_accounts_enabled", Order = 24, TypeName = "bit")]
        public bool ServiceAccountsEnabled { get; set; }

        [Column(name: "authorization_services_enabled", Order = 25, TypeName = "bit")]
        public bool AuthorizationServicesEnabled { get; set; }

        [Column(name: "attributes", Order = 26, TypeName = "nvarchar(max)")]
        public string Attributes { get; set; } = "{}";


        [Column(name: "icon_url", Order = 27, TypeName = "varchar(2048)")]
        public string? IconUrl { get; set; }

        [Column(name: "logo_url", Order = 28, TypeName = "varchar(2048)")]
        public string? LogoUrl { get; set; }

        [Column(name: "display_order", Order = 29, TypeName = "int")]
        public int DisplayOrder { get; set; }

        [Column(name: "is_visible", Order = 30, TypeName = "bit")]
        public bool IsVisible { get; set; } = true;

        [Column(name: "is_under_maintenance", Order = 31, TypeName = "bit")]
        public bool IsUnderMaintenance { get; set; }


        [Column(name: "synchronization_status", Order = 32, TypeName = "int")]
        public SynchronizationStatus SynchronizationStatus { get; set; }
            = SynchronizationStatus.Pending;

        [Column(name: "last_synchronized_at", Order = 33, TypeName = "datetimeoffset")]
        public DateTimeOffset? LastSynchronizedAt { get; set; }

        [Column(name: "synchronization_error", Order = 34, TypeName = "nvarchar(max)")]
        public string? SynchronizationError { get; set; }

        [Column(name: "version", Order = 35, TypeName = "bigint")]
        public long Version { get; set; } = 1;

        [Column(name: "synchronized_version", Order = 36, TypeName = "bigint")]
        public long SynchronizedVersion { get; set; }
    }
}
