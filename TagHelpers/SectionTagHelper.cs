using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Portofolio.TagHelpers;

/// <summary>
/// Pembungkus bersama tiap section: <c>&lt;portfolio-section id="about" title="Tentang Saya"&gt;</c>.
/// </summary>
[HtmlTargetElement("portfolio-section")]
public sealed class SectionTagHelper : TagHelper
{
    public required string Id { get; set; }
    public required string Title { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "section";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("id", Id);
        output.Attributes.SetAttribute("class", "scroll-mt-20 border-t border-line py-20");
        // Animasi masuk saat scroll (wwwroot/js/reveal.js); tanpa JS section tetap terlihat.
        output.Attributes.SetAttribute("data-reveal", "");

        var heading = new TagBuilder("h2");
        heading.AddCssClass("mb-8 text-sm font-semibold uppercase tracking-widest text-accent");
        heading.InnerHtml.Append(Title);
        output.PreContent.AppendHtml(heading);
    }
}
