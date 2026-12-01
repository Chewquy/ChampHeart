using System.ComponentModel.DataAnnotations;
using ChampHeart.MVC.DTOs;

namespace ChampHeart.MVC.Models;

public class ResourceDetailsViewModel
{
    public ResourceResponseDTO Resource { get; set; } = new ResourceResponseDTO();

    [Display(Name = "Appointment date")]
    [DataType(DataType.Date)]
    public DateOnly Date { get; set; }

    public List<AvailabilitySlotDTO> Slots { get; set; } = new List<AvailabilitySlotDTO>();
}
