namespace ChampHeart.MVC.Models;

// Friendly student-facing service names; the API still stores room/resource IDs.
public static class BookingPresentation
{
    public static string CategoryFromResourceName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return string.Empty;

        if (name.StartsWith("Consultation Room", StringComparison.OrdinalIgnoreCase))
            return "General Consultation";
        if (name.StartsWith("Nursing Room", StringComparison.OrdinalIgnoreCase))
            return "Nursing";
        if (name.StartsWith("Counselling Room", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("Counseling Room", StringComparison.OrdinalIgnoreCase))
            return "Mental Health";
        if (name.StartsWith("Physiotherapy Room", StringComparison.OrdinalIgnoreCase))
            return "Physiotherapy";
        if (name.StartsWith("Nutrition Room", StringComparison.OrdinalIgnoreCase))
            return "Nutrition";

        return string.Empty;
    }

    public static string ServiceTitle(string? resourceName)
    {
        var category = CategoryFromResourceName(resourceName);
        return string.IsNullOrEmpty(category)
            ? (string.IsNullOrWhiteSpace(resourceName) ? "Healthcare appointment" : resourceName)
            : ServiceCatalog.Title(category);
    }
}
