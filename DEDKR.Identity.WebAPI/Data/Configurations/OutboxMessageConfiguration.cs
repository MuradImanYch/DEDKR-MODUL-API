using DEDKR.Identity.WebAPI.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DEDKR.Identity.WebAPI.Data.Configurations
{
    public sealed class OutboxMessageConfiguration
        : IEntityTypeConfiguration<OutboxMessage>
    {
        public void Configure(EntityTypeBuilder<OutboxMessage> builder)
        {
            builder.HasIndex(entity => new
            {
                entity.ApplicationId,
                entity.ApplicationVersion
            })
            .IsUnique();

            builder.HasIndex(entity => new
            {
                entity.IsDeleted,
                entity.ProcessedAt,
                entity.NextRetryAt
            });

            builder.Property(entity => entity.Operation)
                .HasConversion<int>();

            builder.HasOne<Application>()
                .WithMany()
                .HasForeignKey(entity => entity.ApplicationId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
