using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;

namespace FantasyCritic.UiTests.Screenshots;

/// <summary>
/// The HTML report: what changed, most changed pixels first; what exists on one side only; what differs only faintly;
/// then what's the same.
/// </summary>
public static class ScreenshotReport
{
    public static string ToHtml(IReadOnlyList<Capture> captures, string baseDescription)
    {
        var changed = captures.Where(c => c.Comparison is { ChangedPixels: > 0 }).OrderByDescending(c => c.Comparison!.ChangedPixels).ThenBy(c => c.Title).ToList();
        var faint = captures.Where(c => c.Comparison is { IsFaintOnly: true }).OrderByDescending(c => c.Comparison!.FaintPixels).ThenBy(c => c.Title).ToList();
        var oneSide = captures.Where(c => !c.InBase || !c.InHead).OrderBy(c => c.Title).ToList();
        var same = captures.Where(c => c.Comparison is { IsSame: true }).OrderBy(c => c.Title).ToList();

        var html = new StringBuilder();
        html.AppendLine("<!DOCTYPE html>");
        html.AppendLine("<html lang=\"en\"><head><meta charset=\"utf-8\"><title>Screenshot comparison</title><style>");
        html.AppendLine("""
            body { font-family: system-ui, sans-serif; margin: 1.5rem; color: #222; }
            h1 { font-size: 1.4rem; } h2 { font-size: 1.15rem; margin-top: 2rem; } h3 { font-size: 1rem; margin: 1.5rem 0 0.5rem; }
            .capture { border-top: 1px solid #ccc; padding-top: 0.5rem; }
            .images { display: flex; gap: 0.75rem; align-items: flex-start; }
            .images figure { margin: 0; flex: 1 1 0; min-width: 0; }
            .images figcaption { font-size: 0.85rem; margin-bottom: 0.25rem; }
            .images img { max-width: 100%; border: 1px solid #999; }
            ul.names { columns: 3; font-size: 0.85rem; }
            """);
        html.AppendLine("</style></head><body>");
        html.AppendLine("<h1>Screenshot comparison</h1>");
        html.AppendLine($"<p>Base: {Encode(baseDescription)}. Working tree: this checkout.</p>");
        html.AppendLine($"<p>{changed.Count} changed, {oneSide.Count} on one side only, {faint.Count} with faint differences only, {same.Count} the same.</p>");

        html.AppendLine($"<h2>Changed ({changed.Count})</h2>");
        if (changed.Count == 0)
        {
            html.AppendLine("<p>None.</p>");
        }

        foreach (var capture in changed)
        {
            var comparison = capture.Comparison!;
            html.AppendLine("<section class=\"capture\">");
            var faintPixels = comparison.FaintPixels > 0 ? $" (and {comparison.FaintPixels:N0} faint)" : "";
            html.AppendLine($"<h3>{Encode(capture.Title)}: {comparison.ChangedPixels:N0} pixels{faintPixels} of {comparison.Width}×{comparison.Height}</h3>");
            AppendImages(html, capture);
            html.AppendLine("</section>");
        }

        html.AppendLine($"<h2>On one side only ({oneSide.Count})</h2>");
        if (oneSide.Count == 0)
        {
            html.AppendLine("<p>None.</p>");
        }

        foreach (var capture in oneSide)
        {
            var side = capture.InBase ? "base" : "head";
            html.AppendLine("<section class=\"capture\">");
            html.AppendLine($"<h3>{Encode(capture.Title)}: only in {(capture.InBase ? "the base" : "the working tree")}</h3>");
            html.AppendLine("<div class=\"images\">");
            AppendFigure(html, capture.InBase ? "Base" : "Working tree", $"{side}/{capture.FileName}");
            html.AppendLine("</div></section>");
        }

        html.AppendLine($"<h2>Faint differences only ({faint.Count})</h2>");
        html.AppendLine($"<p>Every differing pixel is within {PixelComparison.FaintLimit} shades on each channel: Chrome's drawing noise, not a CSS change. They're amber in the diff.</p>");
        foreach (var capture in faint)
        {
            html.AppendLine("<details class=\"capture\">");
            html.AppendLine($"<summary>{Encode(capture.Title)}: {capture.Comparison!.FaintPixels:N0} faint pixels</summary>");
            AppendImages(html, capture);
            html.AppendLine("</details>");
        }

        html.AppendLine($"<h2>The same ({same.Count})</h2>");
        html.AppendLine("<ul class=\"names\">");
        foreach (var capture in same)
        {
            html.AppendLine($"<li><a href=\"head/{capture.FileName}\">{Encode(capture.Title)}</a></li>");
        }

        html.AppendLine("</ul></body></html>");
        return html.ToString();
    }

    private static void AppendImages(StringBuilder html, Capture capture)
    {
        html.AppendLine("<div class=\"images\">");
        AppendFigure(html, "Base", $"base/{capture.FileName}");
        AppendFigure(html, "Working tree", $"head/{capture.FileName}");
        AppendFigure(html, "Changed pixels", $"diff/{capture.FileName}");
        html.AppendLine("</div>");
    }

    private static void AppendFigure(StringBuilder html, string caption, string source) =>
        html.AppendLine($"<figure><figcaption>{Encode(caption)}</figcaption><a href=\"{source}\"><img loading=\"lazy\" src=\"{source}\" alt=\"{Encode(caption)}\"></a></figure>");

    private static string Encode(string text) => WebUtility.HtmlEncode(text);
}
