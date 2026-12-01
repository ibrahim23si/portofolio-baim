using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Portofolio.Data.Static;

namespace Portofolio.Pages.Projects;

public sealed class DetailModel : PageModel
{
    public Project Project { get; private set; } = null!;

    public IActionResult OnGet(string slug)
    {
        var project = SiteContent.FindProject(slug);
        if (project is null)
        {
            return NotFound();
        }

        Project = project;
        return Page();
    }
}
