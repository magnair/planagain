using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Backend.Data;
using Backend.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Backend.IntegrationTests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = Guid.NewGuid().ToString();

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove ALL DbContext-related registrations (Npgsql provider + options)
            services.RemoveAll(typeof(DbContextOptions<KanbanDbContext>));
            services.RemoveAll(typeof(KanbanDbContext));
            var dbDescriptors = services
                .Where(d => d.ServiceType.FullName?.Contains("EntityFrameworkCore") == true ||
                            d.ServiceType.FullName?.Contains("Npgsql") == true ||
                            d.ImplementationType?.FullName?.Contains("Npgsql") == true)
                .ToList();
            foreach (var d in dbDescriptors) services.Remove(d);

            // Add InMemory database
            services.AddDbContext<KanbanDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));

            // Remove Google auth to avoid needing ClientId/ClientSecret
            var googleDescriptors = services
                .Where(d => d.ServiceType.FullName?.Contains("Google") == true ||
                            d.ImplementationType?.FullName?.Contains("Google") == true)
                .ToList();
            foreach (var d in googleDescriptors) services.Remove(d);

            // Replace authentication with a test scheme
            services.PostConfigure<AuthenticationOptions>(options =>
            {
                options.DefaultAuthenticateScheme = "TestScheme";
                options.DefaultChallengeScheme = "TestScheme";
            });
            services.AddAuthentication()
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("TestScheme", _ => { });
        });

        builder.UseEnvironment("Testing");
    }

    public HttpClient CreateAuthenticatedClient(Guid userId, string email = "test@test.com", string name = "Test User")
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-UserId", userId.ToString());
        client.DefaultRequestHeaders.Add("X-Test-Email", email);
        client.DefaultRequestHeaders.Add("X-Test-Name", name);
        return client;
    }

    public void SeedDatabase(Action<KanbanDbContext> seedAction)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<KanbanDbContext>();
        seedAction(db);
        db.SaveChanges();
    }
}

public class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Test-UserId", out var userIdHeader))
            return Task.FromResult(AuthenticateResult.Fail("No test user ID provided"));

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userIdHeader.ToString()),
            new(ClaimTypes.Email, Request.Headers["X-Test-Email"].ToString()),
            new(ClaimTypes.Name, Request.Headers["X-Test-Name"].ToString())
        };

        var identity = new ClaimsIdentity(claims, "TestScheme");
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, "TestScheme");

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

public static class HttpContentExtensions
{
    private static readonly JsonSerializerOptions JsonOpts = CustomWebApplicationFactory.JsonOptions;

    public static async Task<T?> ReadJsonAsync<T>(this HttpContent content) =>
        await content.ReadFromJsonAsync<T>(JsonOpts);
}
