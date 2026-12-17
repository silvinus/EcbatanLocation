using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using EcbatanLocation.Infrastructure.Identity;
using EcbatanLocation.Infrastructure.Persistence;

namespace EcbatanLocation.Application.Tests;

public sealed class SeedPasswordTests : IDisposable
{
    private static readonly string[] SeededEmails =
    [
        "lea@ecbatanelocation.fr",
        "sarah@ecbatanelocation.fr",
        "jean@ecbatanelocation.fr",
        "christophe@ecbatanelocation.fr",
        "sylvain@ecbatanelocation.fr"
    ];

    private readonly string _dbPath = $"seed_test_{Guid.NewGuid():N}.db";

    [Fact]
    public async Task Seeded_accounts_use_the_configured_password()
    {
        const string configured = "Configured42";
        await using var factory = CreateFactory(configured);

        Assert.All(await CheckPasswordAsync(factory, configured), Assert.True);
    }

    [Fact]
    public async Task Seeded_accounts_reject_the_former_default_when_nothing_is_configured()
    {
        await using var factory = CreateFactory("");

        Assert.All(await CheckPasswordAsync(factory, "Password123!"), Assert.False);
    }

    private WebApplicationFactory<Program> CreateFactory(string initialPassword) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("DatabaseProvider", "Sqlite");
            builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={_dbPath}");
            builder.UseSetting(DbInitializer.InitialPasswordKey, initialPassword);
        });

    private static async Task<List<bool>> CheckPasswordAsync(WebApplicationFactory<Program> factory, string password)
    {
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var results = new List<bool>();
        foreach (var email in SeededEmails)
        {
            var user = await userManager.FindByEmailAsync(email);
            Assert.NotNull(user);
            results.Add(await userManager.CheckPasswordAsync(user, password));
        }

        return results;
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(_dbPath))
            File.Delete(_dbPath);
    }
}
