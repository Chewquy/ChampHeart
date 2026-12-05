using System.ComponentModel.DataAnnotations;
using ChampHeart.MVC.DTOs;

namespace ChampHeart.MVC.Models;

public class ResourceListViewModel
{
    [Display(Name = "Search for care")]
    public string? Search { get; set; }

    [Display(Name = "Type of care")]
    public string? Category { get; set; }

    [Display(Name = "Preferred date")]
    [DataType(DataType.Date)]
    public DateOnly? Date { get; set; }

    public List<string> Categories { get; set; } = new();

    // Retained for compatibility if another view/controller uses Resources.
    public List<ResourceResponseDTO> Resources { get; set; } = new();

    public List<ServiceCardViewModel> Services { get; set; } = new();
}

public class ServiceCardViewModel
{
    public string Category { get; set; } = string.Empty;
    public string Title => ServiceCatalog.Title(Category);
    public string Description => ServiceCatalog.Description(Category);
    public string Icon => ServiceCatalog.Icon(Category);
    public int ResourceCount { get; set; }
}
