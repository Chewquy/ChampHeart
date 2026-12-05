using System.ComponentModel.DataAnnotations;

namespace ChampHeart.MVC.Models;

public class ServiceDetailsViewModel
{
    public string Category { get; set; } = string.Empty;
    public string Title => ServiceCatalog.Title(Category);
    public string Description => ServiceCatalog.Description(Category);
    public string Icon => ServiceCatalog.Icon(Category);

    [Display(Name = "Appointment date")]
    [DataType(DataType.Date)]
    public DateOnly Date { get; set; }

    public List<ServiceSlotViewModel> Slots { get; set; } = new();
    public int ResourceCount { get; set; }
    public bool HadAvailabilityErrors { get; set; }
}

public class ServiceSlotViewModel
{
    public DateTime StartTimeUtc { get; set; }
    public DateTime EndTimeUtc { get; set; }
    public bool IsAvailable { get; set; }

    // Internal allocation. Do not display to students.
    public int? ResourceId { get; set; }
}
