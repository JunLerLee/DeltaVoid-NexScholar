
using Microsoft.AspNetCore.Identity;
using NexScholar.Web.Models;
using NexScholar.Web.Security;

namespace NexScholar.Web.Data;


// Initializes the default user roles and development test accounts for the NexScholar application.

public static class IdentitySeeder
{
    // Creates the four default application roles if they do not already exist in the database.
    public static async Task SeedRolesAsync(
        IServiceProvider services)
    {
        // Create a service scope to access RoleManager.
        using var scope = services.CreateScope();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        // Define the four supported user roles.
        string[] roles =
         {
            AppRoles.Administrator,
            AppRoles.Organiser,
            AppRoles.Trainer,
            AppRoles.Participant
        };

        foreach (var role in roles)
        {
            // Prevent duplicate roles during application startup.
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(
                    new IdentityRole(role));

                EnsureSucceeded(result);
            }
        }
    }

    // Creates a demo account for each user role to support local development and role-based access testing.

    public static async Task SeedDemoUsersAsync(
     IServiceProvider services,
     IConfiguration configuration)
    {
        // Create a service scope for dependency resolution.
        using var scope = services.CreateScope();

        var logger = scope.ServiceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("IdentitySeeder");

        // Resolve UserManager to manage Identity user accounts.
        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        // Define the default demo accounts and their assigned roles.
        var demoUsers = new[]
        {
            new
            {
                FullName = "Demo Administrator",
                Email = "admin@nexscholar.com",
                Role = AppRoles.Administrator
            },
            new
            {
                FullName = "Demo Organiser",
                Email = "organiser@nexscholar.com",
                Role = AppRoles.Organiser
            },
            new
            {
                FullName = "Demo Trainer",
                Email = "trainer@nexscholar.com",
                Role = AppRoles.Trainer
            },
            new
            {
                FullName = "Demo Participant",
                Email = "participant@nexscholar.com",
                Role = AppRoles.Participant
            }
        };



        foreach (var demo in demoUsers)
        {

            // Retrieve the configured password for each demo account.
            var password = configuration[$"{demo.Email}:Password"];

            // Skip the account if its password is not configured.
            if (string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning(
                    "Demo account seeding skipped for {Email}: password not configured.",
                    demo.Email);

                continue;
            }

            // Check whether the demo account already exists.
            var existingUser = await userManager
                .FindByNameAsync(demo.Email);

            if (existingUser != null)
            {
                // Verify that the existing account has the expected role.
                // Do not automatically grant additional permissions.
                if (!await userManager.IsInRoleAsync(
                    existingUser, demo.Role))
                {
                    throw new InvalidOperationException(
                        $"Demo account role mismatch: {demo.Email}");
                }

                logger.LogInformation(
                    "Demo account already exists: {Email}",
                    demo.Email);

                continue;
            }

            // Initialize a new demo user.
            var user = new ApplicationUser
            {
                FullName = demo.FullName,
                UserName = demo.Email,
                Email = demo.Email,

                // Bypass email verification for local demo accounts.
                EmailConfirmed = true,

                // Enable account lockout support.
                LockoutEnabled = true
            };

            // Create the user and securely hash the password
            // using ASP.NET Core Identity.
            var createResult = await userManager
                .CreateAsync(user, password);

            EnsureSucceeded(createResult);

            // Assign the corresponding role to the new user.
            var roleResult = await userManager
                .AddToRoleAsync(user, demo.Role);

            EnsureSucceeded(roleResult);

            // Record successful account creation for debugging.
            logger.LogInformation(
                "Demo account created: {Email} ({Role})",
                demo.Email, demo.Role);
        }
    }

  
    /// Validates the result of an Identity operation and throws an exception if the operation fails.
    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            // Combine Identity validation errors into a single exception message.
            throw new InvalidOperationException(
                string.Join(", ",
                    result.Errors.Select(e => e.Description)));
        }
    }
}
