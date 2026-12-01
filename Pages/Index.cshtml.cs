using Microsoft.AspNetCore.Mvc.RazorPages;
using Portofolio.Services;

namespace Portofolio.Pages;

public sealed class IndexModel(ContentReader content) : PageModel
{
    public HomeContent Home { get; private set; } = null!;

    public async Task OnGetAsync(CancellationToken ct) => Home = await content.GetHomeAsync(ct);
}
