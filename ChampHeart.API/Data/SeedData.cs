
using ChampHeart.API.Models;
using Microsoft.EntityFrameworkCore;

namespace ChampHeart.API.Data;

public static class SeedData
{
    public static async Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        // Create roles and configured demo accounts.
        await IdentitySeeder.SeedAsync(services, configuration);

        var context = services
            .GetRequiredService<ApplicationDbContext>();

        await SeedResourcesAsync(context);
    }

    private static async Task SeedResourcesAsync(
        ApplicationDbContext context)
    {
        var groups = new (
            string Category,
            string Prefix,
            string Description)[]
        {
            (
                "General Consultation",
                "Consultation Room",
                "Room for general medical consultations."
            ),
            (
                "Nursing",
                "Nursing Room",
                "Room for nursing services and routine care."
            ),
            (
                "Mental Health",
                "Counselling Room",
                "Private room for mental health consultations."
            ),
            (
                "Physiotherapy",
                "Physiotherapy Room",
                "Room for physical rehabilitation appointments."
            ),
            (
                "Nutrition",
                "Nutrition Room",
                "Room for nutrition and dietary consultations."
            )
        };

        var existingNames = await context.Resources
            .AsNoTracking()
            .Select(r => r.Name)
            .ToListAsync();

        var names = new HashSet<string>(
            existingNames,
            StringComparer.OrdinalIgnoreCase);

        var missing = new List<Resource>();

        foreach (var group in groups)
        {
            for (int number = 1; number <= 5; number++)
            {
                var name = $"{group.Prefix} {number}";

                // Avoid inserting duplicate resources.
                if (!names.Add(name))
                    continue;

                missing.Add(new Resource
                {
                    Name = name,
                    Category = group.Category,
                    Description = group.Description,
                    Capacity = 1,
                    IsActive = true
                });
            }
        }

        if (missing.Count == 0)
            return;

        await context.Resources.AddRangeAsync(missing);
        await context.SaveChangesAsync();
    }
}
