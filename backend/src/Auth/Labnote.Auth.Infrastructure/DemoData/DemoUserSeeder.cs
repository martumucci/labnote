using Labnote.Auth.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Labnote.Auth.Infrastructure.DemoData;

/// <summary>
/// Creates the demo users for development. Their passwords are public, so this only runs when the host
/// asks for it. A user that already exists is left exactly as it is.
/// </summary>
public static class DemoUserSeeder
{
    // The ids are fixed because the Tasks API seeds its demo tasks for these same two users:
    // they must match DemoTaskSeeder there.
    private static readonly DemoUser[] Users =
    [
        new(new Guid("6f1d2c3a-8b47-4e59-9a10-5c2e7d8f0a01"), "ada.demo@example.com", "Ada-Demo-2026!"),
        new(new Guid("6f1d2c3a-8b47-4e59-9a10-5c2e7d8f0a02"), "grace.demo@example.com", "Grace-Demo-2026!"),
    ];

    public static async Task SeedDemoUsersAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DemoUserSeeder));

        foreach (var demoUser in Users)
        {
            var normalizedEmail = userManager.NormalizeEmail(demoUser.Email);
            var exists = await userManager.Users.AnyAsync(
                user => user.Id == demoUser.Id || user.NormalizedEmail == normalizedEmail,
                cancellationToken);

            if (exists)
            {
                logger.LogInformation("Demo user {Email} already exists; left unchanged", demoUser.Email);
                continue;
            }

            // Created the way a registration creates a user, so the password goes through the same policy.
            var user = new ApplicationUser { Id = demoUser.Id, UserName = demoUser.Email, Email = demoUser.Email };
            var result = await userManager.CreateAsync(user, demoUser.Password);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Demo user {demoUser.Email} could not be created: " +
                    string.Join(" ", result.Errors.Select(error => error.Description)));
            }

            logger.LogInformation("Demo user {Email} created", demoUser.Email);
        }
    }

    private sealed record DemoUser(Guid Id, string Email, string Password);
}
