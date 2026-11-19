using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

public class ProjectFormViewModel
{
    public long ProjectId { get; set; }

    [Required(ErrorMessage = "Please select a course.")]
    [Range(1, long.MaxValue, ErrorMessage = "Please select a valid course.")]
    public long CourseId { get; set; }

    [Required(ErrorMessage = "Project title is required.")]
    [StringLength(150, ErrorMessage = "Title can be at most 150 characters.")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Project summary is required.")]
    [StringLength(1000, ErrorMessage = "Summary can be at most 1000 characters.")]
    public string Summary { get; set; } = "";

    [StringLength(300, ErrorMessage = "Video URL can be at most 300 characters.")]
    [RegularExpression(@"^(https?://(www\.)?(youtube\.com/(watch\?v=|shorts/)|youtu\.be/)[A-Za-z0-9_-]{11}.*)?$",
        ErrorMessage = "Enter a valid YouTube watch, short, or youtu.be URL.")]
    public string? VideoUrl { get; set; }

    [StringLength(300, ErrorMessage = "Repository URL can be at most 300 characters.")]
    [RegularExpression(@"^(https?://([\w.-]+)+(:[\d]+)?(/[\w./%-]*)?)?$",
        ErrorMessage = "Enter a valid http/https URL.")]
    public string? RepoUrl { get; set; }

    // One image URL per line
    public string ImageUrlsText { get; set; } = "";
}