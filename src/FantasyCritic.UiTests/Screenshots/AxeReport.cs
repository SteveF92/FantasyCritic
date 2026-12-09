using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace FantasyCritic.UiTests.Screenshots;

/// <summary>
/// The axe scan as Markdown: totals, then violations by rule, then by page. Colour contrast is counted on its own, since
/// fixing it means choosing new colours.
/// </summary>
public static class AxeReport
{
    public const string ColourContrastRule = "color-contrast";

    public static string ToMarkdown(IReadOnlyList<AxeFinding> findings, IReadOnlyList<string> scanned)
    {
        var markdown = new StringBuilder();
        var structural = findings.Where(f => f.RuleID != ColourContrastRule).ToList();
        var contrast = findings.Where(f => f.RuleID == ColourContrastRule).ToList();

        markdown.AppendLine("# Accessibility scan");
        markdown.AppendLine();
        markdown.AppendLine($"axe's WCAG 2.1 A and AA rules, on the working tree's build: {scanned.Count} scans of pages and modals.");
        markdown.AppendLine();
        markdown.AppendLine("| | Rules broken | Scans with a violation | Elements |");
        markdown.AppendLine("|---|---|---|---|");
        markdown.AppendLine($"| Without colour contrast | {structural.Select(f => f.RuleID).Distinct().Count()} | {structural.Select(f => f.Where).Distinct().Count()} | {structural.Sum(f => f.Nodes)} |");
        markdown.AppendLine($"| Colour contrast | {(contrast.Count > 0 ? 1 : 0)} | {contrast.Select(f => f.Where).Distinct().Count()} | {contrast.Sum(f => f.Nodes)} |");
        markdown.AppendLine();

        markdown.AppendLine("## By rule");
        markdown.AppendLine();
        markdown.AppendLine("| Rule | Impact | What it checks | Scans | Elements |");
        markdown.AppendLine("|---|---|---|---|---|");
        foreach (var rule in findings.GroupBy(f => f.RuleID).OrderBy(g => g.Key == ColourContrastRule).ThenByDescending(g => g.Select(f => f.Where).Distinct().Count()).ThenBy(g => g.Key))
        {
            var first = rule.First();
            markdown.AppendLine($"| [{rule.Key}]({first.HelpUrl}) | {first.Impact} | {Cell(first.Help)} | {rule.Select(f => f.Where).Distinct().Count()} | {rule.Sum(f => f.Nodes)} |");
        }

        markdown.AppendLine();
        markdown.AppendLine("## By page");
        markdown.AppendLine();
        foreach (var page in findings.GroupBy(f => f.Where).OrderBy(g => g.Key))
        {
            markdown.AppendLine($"### {page.Key}");
            markdown.AppendLine();
            foreach (var finding in page.OrderBy(f => f.RuleID == ColourContrastRule).ThenBy(f => f.RuleID))
            {
                var targets = string.Join(", ", finding.Targets.Take(3).Select(t => $"`{t.Replace("`", "'")}`"));
                var more = finding.Targets.Count > 3 ? $" and {finding.Targets.Count - 3} more" : "";
                markdown.AppendLine($"- **{finding.RuleID}** ({finding.Nodes}): {targets}{more}");
            }

            markdown.AppendLine();
        }

        var clean = scanned.Except(findings.Select(f => f.Where)).OrderBy(s => s).ToList();
        markdown.AppendLine($"## Clean ({clean.Count})");
        markdown.AppendLine();
        foreach (var where in clean)
        {
            markdown.AppendLine($"- {where}");
        }

        return markdown.ToString();
    }

    private static string Cell(string text) => text.Replace("|", "\\|");
}
