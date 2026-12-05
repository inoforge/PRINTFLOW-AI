using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PrintFlow.Api.Models;

namespace PrintFlow.Api.Data;

public static class DatabaseSeeder
{
    private static readonly string[] Roles = ["Admin", "Manager", "Staff"];

    public static async Task SeedAsync(
        IServiceProvider services,
        IHostEnvironment environment,
        IConfiguration configuration,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        var database = services.GetRequiredService<PrintFlowDbContext>();
        await database.Database.MigrateAsync(cancellationToken);

        if (!await database.PricingConfigurations.AnyAsync(cancellationToken))
        {
            database.PricingConfigurations.Add(new PricingConfiguration());
            await database.SaveChangesAsync(cancellationToken);
        }

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var role in Roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole<Guid>(role));
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not create the development role '{role}': "
                        + string.Join("; ", result.Errors.Select(error => error.Description)));
                }
            }
        }

        if (!environment.IsDevelopment())
        {
            return;
        }

        var email = configuration["DEV_ADMIN_EMAIL"];
        var password = configuration["DEV_ADMIN_PASSWORD"];
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("No development administrator was seeded. Set DEV_ADMIN_EMAIL and DEV_ADMIN_PASSWORD.");
            return;
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Set both DEV_ADMIN_EMAIL and DEV_ADMIN_PASSWORD, or leave both unset.");
        }

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };
            var createResult = await userManager.CreateAsync(admin, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Could not create the development administrator: "
                    + string.Join("; ", createResult.Errors.Select(error => error.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            var roleResult = await userManager.AddToRoleAsync(admin, "Admin");
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Could not assign the development administrator role: "
                    + string.Join("; ", roleResult.Errors.Select(error => error.Description)));
            }
        }
    }
}
