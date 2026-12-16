using System.ComponentModel.DataAnnotations;
using GoodBad.Web.Models;

namespace GoodBad.Web.ViewModels;

public class ListCreateViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Listen skal have et navn.")]
    [MaxLength(160)]
    [Display(Name = "Listens navn")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    [Display(Name = "Beskrivelse")]
    public string? Description { get; set; }

    [Display(Name = "Kategori")]
    public int? CategoryId { get; set; }

    [Display(Name = "Type liste")]
    public ListIntent Intent { get; set; } = ListIntent.General;
}
