using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using PianoBeauty.Infrastructure.Persistence;

namespace PianoBeauty.API;

public sealed class PianoBeautyDbContextFactory : IDesignTimeDbContextFactory<PianoBeautyDbContext>
{
    public PianoBeautyDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Server=localhost;Database=pmims;User=pmims;";

        var options = new DbContextOptionsBuilder<PianoBeautyDbContext>()
            .UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 0)))
            .Options;

        return new PianoBeautyDbContext(options);
    }
}
