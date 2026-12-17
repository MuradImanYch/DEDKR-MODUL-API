using DEDKR.Identity.WebAPI.Entities;
using Microsoft.EntityFrameworkCore;

namespace DEDKR.Identity.WebAPI.Data.Contexts
{
    public class IdentityDbContext(
       DbContextOptions<IdentityDbContext> options)
       : DbContext(options)
    {
        public DbSet<Application> Applications =>
            Set<Application>();

        public DbSet<OutboxMessage> OutboxMessages =>
            Set<OutboxMessage>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(IdentityDbContext).Assembly);
        }
    }
}
