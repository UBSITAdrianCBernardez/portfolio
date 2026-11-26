using Microsoft.AspNetCore.Mvc;
using Npgsql;
using portfolio.Data;
using portfolio.Models;

namespace portfolio.Controllers;

public class CoursesController(CourseRepository courses, ProjectRepository projects) : Controller
{
    private readonly CourseRepository _courses = courses;
    private readonly ProjectRepository _projects = projects;

    private bool IsEditor => HttpContext.Session.GetString("RoleMode") == "Editor";

    public async Task<IActionResult> Index()
    {
        ViewBag.IsEditor = IsEditor;
        var list = await _courses.GetAllAsync();
        return View(list);
    }

    public async Task<IActionResult> Details(long? id)
    {
        if (id is null) return NotFound();

        ViewBag.IsEditor = IsEditor;
        var course = await _courses.GetByIdAsync(id.Value);
        if (course is null) return NotFound();

        ViewBag.CourseProjects = await _projects.GetAllAsync(id.Value);
        return View(course);
    }

    public IActionResult Create()
    {
        if (!IsEditor) return StatusCode(StatusCodes.Status403Forbidden);
        return View(new Course());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Course course)
    {
        if (!IsEditor) return StatusCode(StatusCodes.Status403Forbidden);

        if (!ModelState.IsValid)
            return View(course);

        try
        {
            await _courses.AddAsync(course);
            return RedirectToAction(nameof(Index));
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            ModelState.AddModelError(nameof(Course.CourseCode), "A course with this code already exists.");
            return View(course);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.CheckViolation)
        {
            ModelState.AddModelError("", "Course values failed a database check rule.");
            return View(course);
        }
    }

    public async Task<IActionResult> Edit(long? id)
    {
        if (!IsEditor) return StatusCode(StatusCodes.Status403Forbidden);
        if (id is null) return NotFound();

        var course = await _courses.GetByIdAsync(id.Value);
        if (course is null) return NotFound();

        return View(course);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, Course course)
    {
        if (!IsEditor) return StatusCode(StatusCodes.Status403Forbidden);
        if (id != course.CourseId) return NotFound();

        if (!ModelState.IsValid)
            return View(course);

        try
        {
            await _courses.UpdateAsync(course);
            return RedirectToAction(nameof(Index));
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            ModelState.AddModelError(nameof(Course.CourseCode), "Another course already uses this code.");
            return View(course);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.CheckViolation)
        {
            ModelState.AddModelError("", "Course values failed a database check rule.");
            return View(course);
        }
    }

    public async Task<IActionResult> Delete(long? id)
    {
        if (!IsEditor) return StatusCode(StatusCodes.Status403Forbidden);
        if (id is null) return NotFound();

        var course = await _courses.GetByIdAsync(id.Value);
        if (course is null) return NotFound();

        return View(course);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(long id)
    {
        if (!IsEditor) return StatusCode(StatusCodes.Status403Forbidden);

        var course = await _courses.GetByIdAsync(id);
        if (course is null) return NotFound();

        try
        {
            await _courses.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            ViewBag.Error = "Cannot delete this course because projects are still linked to it.";
            return View("Delete", course);
        }
    }
}