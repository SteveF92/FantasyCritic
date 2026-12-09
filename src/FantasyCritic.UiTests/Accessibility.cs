using System.Linq;
using System.Threading.Tasks;
using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using NUnit.Framework;

namespace FantasyCritic.UiTests;

/// <summary>
/// axe's WCAG 2.1 A and AA rules: the screenshot compare's scan, and the UI tests' assertion on the pages the client
/// refresh's page pass has finished.
/// </summary>
public static class Accessibility
{
    public static readonly AxeRunOptions WcagAA = new()
    {
        RunOnly = new RunOnlyOptions { Type = "tag", Values = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa"] },
        ResultTypes = [ResultType.Violations],
    };

    public static async Task ExpectNoViolationsAsync(IPage page)
    {
        var result = await page.RunAxe(WcagAA);
        if (result.Violations.Length == 0)
        {
            return;
        }

        var violations = result.Violations.Select(violation =>
            $"{violation.Id} ({violation.Help}): {string.Join(", ", violation.Nodes.Select(node => node.Target?.ToString()))}");
        Assert.Fail($"axe found violations on {page.Url}:\n{string.Join("\n", violations)}");
    }
}
