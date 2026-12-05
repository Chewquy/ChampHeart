namespace ChampHeart.MVC.Models;

// Patient-friendly labels only. The API keeps the original resource categories.
public static class ServiceCatalog
{
    public static string Title(string category) => category switch
    {
        "General Consultation" => "General Medical Care",
        "Nursing" => "Nursing Care",
        "Mental Health" => "Mental Health & Counselling",
        "Physiotherapy" => "Physiotherapy",
        "Nutrition" => "Nutrition & Wellness",
        _ => category
    };

    public static string Description(string category) => category switch
    {
        "General Consultation" => "Checkups, everyday health concerns and medical advice.",
        "Nursing" => "Health assessments, routine care and follow-up support.",
        "Mental Health" => "Confidential support for stress, anxiety and wellbeing.",
        "Physiotherapy" => "Support for movement, injury recovery and rehabilitation.",
        "Nutrition" => "Personalized guidance on food, eating habits and nutrition.",
        _ => "Explore available appointments with our campus health team."
    };

    public static string Icon(string category) => category switch
    {
        "General Consultation" => "🩺",
        "Nursing" => "🩹",
        "Mental Health" => "💬",
        "Physiotherapy" => "🏃",
        "Nutrition" => "🥗",
        _ => "♥"
    };
}
