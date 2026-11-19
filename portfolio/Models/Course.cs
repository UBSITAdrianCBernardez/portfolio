using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

public class Course
{
    public long CourseId { get; set; }

    [Required(ErrorMessage = "Course code is required.")]
    [StringLength(20, ErrorMessage = "Course code can be at most 20 characters.")]
    [RegularExpression(@"^[A-Z0-9-]{3,20}$", ErrorMessage = "Use uppercase letters, numbers, or hyphens (e.g., DBMWEB1).")]
    public string CourseCode { get; set; } = "";

    [Required(ErrorMessage = "Course title is required.")]
    [StringLength(150, ErrorMessage = "Course title can be at most 150 characters.")]
    public string CourseTitle { get; set; } = "";

    [Required(ErrorMessage = "Term taken is required.")]
    [StringLength(30, ErrorMessage = "Term taken can be at most 30 characters.")]
    public string TermTaken { get; set; } = "";

    public int ProjectCount { get; set; }
}