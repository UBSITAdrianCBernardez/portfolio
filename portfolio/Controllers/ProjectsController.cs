using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Npgsql;
using portfolio.Data;
using portfolio.Models;

namespace portfolio.Controllers;

public class ProjectsController(ProjectRepository projects, CourseRepository courses) : Controller
{
    private readonly ProjectRepository _projects = projects;
    private readonly CourseRepository _courses = courses;

    private static readonly Regex ImageUrlRegex = new(
        @"^https?://[^\s]+$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private bool IsEditor => HttpContext.Session.GetString("RoleMode") == "Editor";

    private async Task PopulateCoursesDropdownAsync(long? selectedId = null)
    {
        var courseList = await _courses.GetAllAsync();
        ViewBag.Courses = new SelectList(courseList, "CourseId", "CourseTitle", selectedId);
    }

    private bool TryParseAndValidateImageUrls(string? rawText, out List<string> validUrls)
    {
        validUrls = [];
        if (string.IsNullOrWhiteSpace(rawText))
            return true;

        var lines = rawText
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Trim())
            .Where(l => l.Length > 0)
            .ToList();

        var seenUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var line in lines)
        {
            if (!ImageUrlRegex.IsMatch(line))
            {
                ModelState.AddModelError(nameof(ProjectFormViewModel.ImageUrlsText),
                    $"Invalid image URL \"{line}\". Each line must be a valid http:// or https:// URL.");
                return false;
            }

            if (!seenUrls.Add(line))
            {
                ModelState.AddModelError(nameof(ProjectFormViewModel.ImageUrlsText),
                    $"Duplicate image URL \"{line}\". Every image URL must be unique.");
                return false;
            }

            validUrls.Add(line);
        }

        return true;
    }

    public async Task<IActionResult> Index(long? courseId = null)
    {
        ViewBag.IsEditor = IsEditor;
        ViewBag.SelectedCourseId = courseId;
        await PopulateCoursesDropdownAsync(courseId);

        var list = await _projects.GetAllAsync(courseId);
        return View(list);
    }

    public async Task<IActionResult> Details(long? id)
    {
        if (id is null) return NotFound();

        ViewBag.IsEditor = IsEditor;
        var project = await _projects.GetByIdAsync(id.Value);
        if (project is null) return NotFound();

        return View(project);
    }

    public async Task<IActionResult> Create(long? courseId = null)
    {
        if (!IsEditor) return StatusCode(StatusCodes.Status403Forbidden);

        await PopulateCoursesDropdownAsync(courseId);
        return View(new ProjectFormViewModel { CourseId = courseId ?? 0 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProjectFormViewModel form)
    {
        if (!IsEditor) return StatusCode(StatusCodes.Status403Forbidden);

        var urlsValid = TryParseAndValidateImageUrls(form.ImageUrlsText, out var imageUrls);
        if (!ModelState.IsValid || !urlsValid)
        {
            await PopulateCoursesDropdownAsync(form.CourseId);
            return View(form);
        }

        try
        {
            var newId = await _projects.CreateWithImagesAsync(form, imageUrls);
            return RedirectToAction(nameof(Details), new { id = newId });
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            ModelState.AddModelError("", "A duplicate project title or duplicate image URL prevented saving. Nothing was saved.");
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            ModelState.AddModelError(nameof(ProjectFormViewModel.CourseId), "Selected course does not exist.");
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.CheckViolation)
        {
            ModelState.AddModelError("", "One or more fields failed a database check rule. Nothing was saved.");
        }

        await PopulateCoursesDropdownAsync(form.CourseId);
        return View(form);
    }

    public async Task<IActionResult> Edit(long? id)
    {
        if (!IsEditor) return StatusCode(StatusCodes.Status403Forbidden);
        if (id is null) return NotFound();

        var project = await _projects.GetByIdAsync(id.Value);
        if (project is null) return NotFound();

        var form = new ProjectFormViewModel
        {
            ProjectId = project.ProjectId,
            CourseId = project.CourseId,
            Title = project.Title,
            Summary = project.Summary,
            VideoUrl = project.VideoUrl,
            RepoUrl = project.RepoUrl,
            ImageUrlsText = string.Join(Environment.NewLine, project.Images.Select(i => i.ImageUrl))
        };

        await PopulateCoursesDropdownAsync(project.CourseId);
        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, ProjectFormViewModel form)
    {
        if (!IsEditor) return StatusCode(StatusCodes.Status403Forbidden);
        if (id != form.ProjectId) return NotFound();

        var urlsValid = TryParseAndValidateImageUrls(form.ImageUrlsText, out var imageUrls);
        if (!ModelState.IsValid || !urlsValid)
        {
            await PopulateCoursesDropdownAsync(form.CourseId);
            return View(form);
        }

        try
        {
            await _projects.UpdateWithImagesAsync(form, imageUrls);
            return RedirectToAction(nameof(Details), new { id = form.ProjectId });
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            ModelState.AddModelError("", "A duplicate title or duplicate image URL prevented updating. Changes were rolled back.");
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            ModelState.AddModelError(nameof(ProjectFormViewModel.CourseId), "Selected course does not exist.");
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.CheckViolation)
        {
            ModelState.AddModelError("", "One or more fields failed a database check rule. Changes were rolled back.");
        }

        await PopulateCoursesDropdownAsync(form.CourseId);
        return View(form);
    }

    public async Task<IActionResult> Delete(long? id)
    {
        if (!IsEditor) return StatusCode(StatusCodes.Status403Forbidden);
        if (id is null) return NotFound();

        var project = await _projects.GetByIdAsync(id.Value);
        if (project is null) return NotFound();

        return View(project);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(long id)
    {
        if (!IsEditor) return StatusCode(StatusCodes.Status403Forbidden);

        var project = await _projects.GetByIdAsync(id);
        if (project is null) return NotFound();

        try
        {
            await _projects.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            ViewBag.Error = "Cannot delete this project because related records restrict deletion.";
            return View("Delete", project);
        }
    }
}