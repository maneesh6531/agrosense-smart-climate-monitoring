using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ClimateMonitoringSystem.Data;

public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        DatabaseConnectionHelper.LoadDotEnvIfPresent();
        var connectionString = DatabaseConnectionHelper.GetSupabaseConnectionString()
            ?? "Host=localhost;Port=5432;Database=agrosense_design;Username=postgres;Password=design_only_placeholder";

        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new ApplicationDbContext(optionsBuilder.Options);
    }
}
