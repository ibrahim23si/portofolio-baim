using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Portofolio.Data;
using Portofolio.Services;

namespace Portofolio.Pages.Projects;

public sealed class DetailModel(ContentReader content) : PageModel
{
    public Project Project { get; private set; } = null!;
    public SiteProfile Profile { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(string slug, CancellationToken ct)
    {
        var project = await content.FindProjectAsync(slug, ct);
        if (project is null)
        {
            return NotFound();
        }

        Project = project;
        Profile = await content.GetProfileAsync(ct);
        return Page();
    }
}
