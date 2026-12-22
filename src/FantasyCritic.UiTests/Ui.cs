using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;

namespace FantasyCritic.UiTests;

/// <summary>
/// Locators and actions shared by the UI tests. Anything that has to know how bootstrap-vue draws something lives
/// here, so a change of UI library is fixed in one place.
/// </summary>
public static class Ui
{
    public static ILocator Heading(IPage page, string name, int? level = null) =>
        page.GetByRole(AriaRole.Heading, new() { Name = name, Exact = true, Level = level });

    /// <summary>
    /// The open popover. Both bootstrap-vue and bootstrap-vue-next give popovers the tooltip role.
    /// </summary>
    public static ILocator Popover(IPage page) => page.GetByRole(AriaRole.Tooltip);

    public static ILocator BodyRows(ILocator table) => table.Locator("tbody tr");

    /// <summary>
    /// Drags with real mouse moves, in steps, onto the top of the target, which is what a Sortable list (vue-draggable-plus) needs.
    /// </summary>
    public static async Task DragAsync(IPage page, ILocator source, ILocator target)
    {
        // Mouse coordinates are the viewport's, so a list further down a scrolling modal has to be scrolled to first.
        // Hovering scrolls to it, and waits for it to stop moving if the modal is still sliding in.
        await source.HoverAsync();
        var from = await source.BoundingBoxAsync() ?? throw new InvalidOperationException("The drag source isn't visible.");
        var to = await target.BoundingBoxAsync() ?? throw new InvalidOperationException("The drop target isn't visible.");

        await page.Mouse.MoveAsync(from.X + (from.Width / 2), from.Y + (from.Height / 2));
        await page.Mouse.DownAsync();
        await page.Mouse.MoveAsync(from.X + (from.Width / 2), from.Y + (from.Height / 2) - 5, new() { Steps = 5 });
        await page.Mouse.MoveAsync(to.X + (to.Width / 2), to.Y + 2, new() { Steps = 20 });

        // Sortable ignores the mouse for 30ms after it reorders a list on the way, so it needs another move after that to
        // see where the mouse ended up.
        await page.WaitForTimeoutAsync(100);
        await page.Mouse.MoveAsync(to.X + (to.Width / 2) + 1, to.Y + 3);
        await page.Mouse.UpAsync();
    }

    /// <summary>
    /// Selects the first option whose text contains the given text, for selects whose option labels decorate a name.
    /// Waits for that option first, as SelectOptionAsync would, since a modal's select may not have its options yet.
    /// </summary>
    public static async Task SelectOptionContainingAsync(ILocator select, string text)
    {
        await Assertions.Expect(select.Locator("option", new() { HasText = text }).First).ToBeAttachedAsync();
        var labels = await select.Locator("option").AllTextContentsAsync();
        var index = labels.ToList().FindIndex(label => label.Contains(text, StringComparison.Ordinal));
        if (index < 0)
        {
            throw new InvalidOperationException($"No option contains '{text}': {string.Join(" | ", labels)}");
        }

        await select.SelectOptionAsync(new SelectOptionValue { Index = index });
    }

    public static ILocator Dialog(IPage page, string title) => page.GetByRole(AriaRole.Dialog, new() { Name = title });

    /// <summary>
    /// Clicks a League page sidebar action, the button or link with exactly this name, opening the sidebar and the
    /// group it's in first if they're closed. Some actions share their text with buttons elsewhere on the page (Draft
    /// Game), so it's found within the sidebar: what the sidebar's toggle controls. Desktop widths only, where the
    /// toggle shows; on a phone the sidebar is a sheet. The role tells apart a modal's button and a page's link that share
    /// their text, as a manager's two League Options do.
    /// </summary>
    public static async Task ClickSidebarActionAsync(IPage page, string text, AriaRole? role = null)
    {
        var toggle = page.GetByRole(AriaRole.Button, new() { Name = "Hide Sidebar", Exact = true })
            .Or(page.GetByRole(AriaRole.Button, new() { Name = "Show Sidebar", Exact = true }))
            .Filter(new() { Visible = true });
        var sidebarID = await toggle.GetAttributeAsync("aria-controls") ?? throw new InvalidOperationException("The sidebar's toggle controls nothing.");
        var sidebar = page.Locator($"[id='{sidebarID}']");

        // Hidden too, since a closed group keeps its items in the page.
        ILocator WithRole(AriaRole itsRole) => sidebar.GetByRole(itsRole, new() { Name = text, Exact = true, IncludeHidden = true });
        var action = role is null ? WithRole(AriaRole.Button).Or(WithRole(AriaRole.Link)) : WithRole(role.Value);
        await Assertions.Expect(action).ToHaveCountAsync(1);

        // The closed things around it, innermost first: a group, or the collapsed sidebar itself.
        while (await action.EvaluateAsync<string?>(
                   """
                   element => {
                     for (let around = element.parentElement; around; around = around.parentElement) {
                       const openers = around.id ? [...document.querySelectorAll(`[aria-controls="${around.id}"][aria-expanded="false"]`)] : [];
                       if (openers.some(opener => opener.checkVisibility())) {
                         return around.id;
                       }
                     }
                     return null;
                   }
                   """) is { } closedID)
        {
            await page.Locator($"[aria-controls='{closedID}'][aria-expanded='false']").Filter(new() { Visible = true }).ClickAsync();
            await Assertions.Expect(page.Locator($"[aria-controls='{closedID}'][aria-expanded='false']").Filter(new() { Visible = true })).ToHaveCountAsync(0);
        }

        await action.ClickAsync();
    }

    /// <summary>
    /// A button by its exact text.
    /// </summary>
    public static ILocator ButtonElement(ILocator scope, string text) =>
        scope.Locator("button").Filter(new() { HasTextRegex = new Regex($"^\\s*{Regex.Escape(text)}\\s*$") });

    /// <summary>
    /// A link drawn as a button: a b-button with an href or a route. bootstrap-vue gives it the link role and
    /// bootstrap-vue-next the button role, but either way it is an anchor, so it is found as one by its exact text.
    /// </summary>
    public static ILocator LinkButton(ILocator scope, string text) =>
        scope.Locator("a").Filter(new() { HasTextRegex = new Regex($"^\\s*{Regex.Escape(text)}\\s*$") });

    public static ILocator LinkButton(IPage page, string text) => LinkButton(page.Locator("body"), text);

    /// <summary>
    /// The current step of a form in steps, such as Create League's.
    /// </summary>
    public static ILocator CurrentStep(IPage page) => page.Locator("[aria-current=step]");

    /// <summary>
    /// The answers to what rules a renewed league or conference starts from, asked on Basics.
    /// </summary>
    public const string SameRules = "The same rules the league used last year.";
    public const string FreshStart = "Take me through the options from a fresh start.";

    public static Task ChooseRulesAsync(IPage page, string option) =>
        page.GetByRole(AriaRole.Group, new() { Name = "What rules do you want to use as a starting point?" }).GetByText(option, new() { Exact = true }).ClickAsync();

    public static ILocator NextStep(IPage page) => page.GetByRole(AriaRole.Button, new() { Name = "Next Step", Exact = true });

    public static async Task NextStepAsync(IPage page, string expectedStep)
    {
        await NextStep(page).ClickAsync();
        await Assertions.Expect(CurrentStep(page)).ToContainTextAsync(expectedStep);
    }

    /// <summary>
    /// Presses Next Step until <paramref name="step"/> is the current step.
    /// </summary>
    public static async Task GoToStepAsync(IPage page, string step)
    {
        for (var i = 0; i < 6 && !(await CurrentStep(page).InnerTextAsync()).Contains(step); i++)
        {
            var before = await CurrentStep(page).InnerTextAsync();
            await NextStep(page).ClickAsync();
            await Assertions.Expect(CurrentStep(page)).Not.ToHaveTextAsync(before);
        }

        await Assertions.Expect(CurrentStep(page)).ToContainTextAsync(step);
    }

    /// <summary>
    /// A b-pagination page button. bootstrap-vue draws these as menuitemradio, checked on the current page;
    /// bootstrap-vue-next draws them as menuitem and marks the current page only with a class.
    /// </summary>
    public static ILocator PageButton(IPage page, int pageNumber)
    {
        var name = $"Go to page {pageNumber}";
        return page.GetByRole(AriaRole.Menuitemradio, new() { Name = name, Exact = true })
            .Or(page.GetByRole(AriaRole.Menuitem, new() { Name = name, Exact = true }));
    }

    /// <summary>
    /// For forms whose labels aren't tied to their inputs: the input straight after the label with this text.
    /// </summary>
    public static ILocator InputAfterLabel(ILocator scope, string label) => scope.Locator($"label:text-is(\"{label}\") ~ input").First;

    /// <summary>
    /// The trimmed text of one column's cells, in row order, found by the column's header text.
    /// </summary>
    public static Task<string[]> ColumnTextsAsync(ILocator table, string header) =>
        table.EvaluateAsync<string[]>(
            """
            (table, header) => {
              const headers = [...table.querySelectorAll('thead th')];
              const index = headers.findIndex(th => th.textContent.trim().startsWith(header));
              if (index < 0) {
                throw new Error(`No column headed ${header}`);
              }
              return [...table.querySelectorAll('tbody tr')].map(row => row.children[index].textContent.trim());
            }
            """,
            header);

    /// <summary>
    /// Answers requests matching the glob with JSON the test builds, so a page can be shown data the local database
    /// doesn't have. The builder can fetch the real response first with <see cref="FetchJsonAsync"/>.
    /// </summary>
    public static Task PlantJsonAsync(IPage page, string urlGlob, Func<IRoute, Task<JsonNode>> respond) =>
        page.RouteAsync(urlGlob, async route =>
        {
            var json = await respond(route);
            await route.FulfillAsync(new RouteFulfillOptions
            {
                Status = 200,
                ContentType = "application/json",
                Body = json.ToJsonString(),
            });
        });

    public static Task PlantJsonAsync(IPage page, Regex url, Func<IRoute, Task<JsonNode>> respond) =>
        page.RouteAsync(url, async route =>
        {
            var json = await respond(route);
            await route.FulfillAsync(new RouteFulfillOptions
            {
                Status = 200,
                ContentType = "application/json",
                Body = json.ToJsonString(),
            });
        });

    public static async Task<JsonNode> FetchJsonAsync(IRoute route, string? url = null)
    {
        var response = await route.FetchAsync(new RouteFetchOptions { Url = url });
        return JsonNode.Parse(await response.TextAsync()) ?? throw new InvalidOperationException($"{route.Request.Url} returned no JSON.");
    }

    public static async Task<JsonNode> GetJsonAsync(IPage page, string path)
    {
        var response = await page.APIRequest.GetAsync(path);
        if (!response.Ok)
        {
            throw new InvalidOperationException($"GET {path} returned {response.Status}.");
        }

        return JsonNode.Parse(await response.TextAsync()) ?? throw new InvalidOperationException($"{path} returned no JSON.");
    }

    /// <summary>
    /// How many pixels of the canvas are not transparent, so zero means the chart drew nothing.
    /// </summary>
    public static Task<int> DrawnPixelsAsync(ILocator canvas) =>
        canvas.EvaluateAsync<int>(
            """
            canvas => {
              const pixels = canvas.getContext('2d').getImageData(0, 0, canvas.width, canvas.height).data;
              let drawn = 0;
              for (let alpha = 3; alpha < pixels.length; alpha += 4) {
                if (pixels[alpha] > 0) {
                  drawn++;
                }
              }
              return drawn;
            }
            """);

    /// <summary>
    /// For conditions Playwright's assertions can't express, such as reading a canvas or the test's own state.
    /// </summary>
    public static async Task WaitUntilAsync(Func<Task<bool>> condition, string description, int timeoutMilliseconds = 5000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMilliseconds);
        while (!await condition())
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException($"Waited {timeoutMilliseconds} ms for {description}.");
            }

            await Task.Delay(50);
        }
    }

    public static IReadOnlyList<decimal> Numbers(IEnumerable<string> texts) => texts.Select(text => decimal.Parse(text, CultureInfo.InvariantCulture)).ToList();
}
