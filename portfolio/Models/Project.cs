namespace portfolio.Models;

public class Project
{
    public long ProjectId { get; set; }
    public long CourseId { get; set; }
    public string CourseCode { get; set; } = "";
    public string CourseTitle { get; set; } = "";
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    public string? VideoUrl { get; set; }
    public string? RepoUrl { get; set; }
    public List<ProjectImage> Images { get; set; } = [];
}