using System.ComponentModel.DataAnnotations;
using ChampHeart.MVC.DTOs;

namespace ChampHeart.MVC.Models;

public class ResourceListViewModel
{
    // Filter values from the search form
    [Display(Name = "Search by name")]
    public string? Search { get; set; }

    public string? Category { get; set; }

    [Display(Name = "Available on")]
    [DataType(DataType.Date)]
    public DateOnly? Date { get; set; }

    public List<string> Categories { get; set; } = new List<string>();

    public List<ResourceResponseDTO> Resources { get; set; } = new List<ResourceResponseDTO>();
}
