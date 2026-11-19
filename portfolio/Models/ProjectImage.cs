using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

public class ProjectImage
{
    public long ImageId { get; set; }
    public long ProjectId { get; set; }

    [Required(ErrorMessage = "Image URL is required.")]
    [StringLength(400, ErrorMessage = "Image URL can be at most 400 characters.")]
    [RegularExpression(@"^https?://[^\s]+$", ErrorMessage = "Image URL must start with http:// or https:// and contain no spaces.")]
    public string ImageUrl { get; set; } = "";

    [StringLength(200, ErrorMessage = "Caption can be at most 200 characters.")]
    public string? Caption { get; set; }
}