using ClaimsWorkbench.Core.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ClaimsWorkbench.Tests;

public class TestApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath =
        Path.Combine(Path.GetTempPath(), $"claims-api-{Guid.NewGuid():N}.json");

    public TestApiFactory()
    {
        // Program.cs reads Database:Path, so tests never touch the real App_Data file.
        Environment.SetEnvironmentVariable("Database__Path", _dbPath);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IRepairerNotifier>();
            services.AddSingleton<IRepairerNotifier>(new DownNotifier());
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        Environment.SetEnvironmentVariable("Database__Path", null);
        foreach (var file in new[] { _dbPath, _dbPath + ".tmp" })
            if (File.Exists(file)) File.Delete(file);
    }
}