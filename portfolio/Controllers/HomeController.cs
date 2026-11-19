using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using portfolio.Models;

namespace portfolio.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => RedirectToAction("Index", "Courses");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ToggleMode(string? returnUrl = null)
    {
        var current = HttpContext.Session.GetString("RoleMode") == "Editor";
        HttpContext.Session.SetString("RoleMode", current ? "Viewer" : "Editor");

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Courses");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}