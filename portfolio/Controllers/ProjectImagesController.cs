using Microsoft.AspNetCore.Mvc;
using Npgsql;
using portfolio.Data;
using portfolio.Models;

namespace portfolio.Controllers;

public class ProjectImagesController(ProjectImageRepository images, ProjectRepository projects) : Controller
{
    private readonly ProjectImageRepository _images = images;
    private readonly ProjectRepository _projects = projects;

    private bool IsEditor => HttpContext.Session.GetString("RoleMode") == "Editor";

    public async Task<IActionResult> Edit(long? id)
    {
        if (!IsEditor) return Forbid();
        if (id is null) return NotFound();

        var img = await _images.GetByIdAsync(id.Value);
        if (img is null) return NotFound();

        return View(img);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, ProjectImage image)
    {
        if (!IsEditor) return Forbid();
        if (id != image.ImageId) return NotFound();

        if (!ModelState.IsValid)
            return View(image);

        try
        {
            await _images.UpdateAsync(image);
            return RedirectToAction("Details", "Projects", new { id = image.ProjectId });
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            ModelState.AddModelError(nameof(ProjectImage.ImageUrl), "This project already has that image URL.");
            return View(image);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.CheckViolation)
        {
            ModelState.AddModelError("", "Image URL failed database check constraints.");
            return View(image);
        }
    }

    public async Task<IActionResult> Delete(long? id)
    {
        if (!IsEditor) return Forbid();
        if (id is null) return NotFound();

        var img = await _images.GetByIdAsync(id.Value);
        if (img is null) return NotFound();

        var project = await _projects.GetByIdAsync(img.ProjectId);
        ViewBag.ProjectTitle = project?.Title ?? "Project";
        return View(img);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(long id)
    {
        if (!IsEditor) return Forbid();

        var img = await _images.GetByIdAsync(id);
        if (img is null) return NotFound();

        try
        {
            await _images.DeleteAsync(id);
            return RedirectToAction("Details", "Projects", new { id = img.ProjectId });
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            ViewBag.Error = "Cannot delete this image due to a foreign key constraint.";
            return View("Delete", img);
        }
    }
}