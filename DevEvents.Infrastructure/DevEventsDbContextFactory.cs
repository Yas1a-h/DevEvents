using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DevEvents.Infrastructure
{
    public class DevEventsDbContextFactory : IDesignTimeDbContextFactory<DevEventsDbContext>
    {
        public DevEventsDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<DevEventsDbContext>();

            optionsBuilder.UseNpgsql("Host=localhost;Database=devevents;Username=devevents;Password=Password123");

            return new DevEventsDbContext(optionsBuilder.Options);
        }
    }
}