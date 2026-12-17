using DEDKR.Identity.WebAPI.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DEDKR.Identity.WebAPI.Data.Configurations
{
    public sealed class ApplicationConfiguration
        : IEntityTypeConfiguration<Application>
    {
        public void Configure(EntityTypeBuilder<Application> builder)
        {
            builder.HasIndex(entity => entity.Code)
                .IsUnique();

            builder.HasIndex(entity => entity.ClientId)
                .IsUnique();

            builder.HasIndex(entity => entity.KeycloakClientId)
                .IsUnique();

            builder.HasIndex(entity => entity.SynchronizationStatus);

            builder.Property(entity => entity.Version)
                .IsConcurrencyToken();

            builder.Property(entity => entity.SynchronizationStatus)
                .HasConversion<int>();
        }
    }
}
