using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Deque.AxeCore.Playwright;
using FantasyCritic.Lib.Extensions;
using FantasyCritic.Lib.Utilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using NodaTime;
using NUnit.Framework;
using SkiaSharp;

namespace FantasyCritic.UiTests.Screenshots;

/// <summary>
/// Captures pages and their modals from two copies of the app on the same database: one serving the base build, one the
/// working tree's. Both sides load each page at each width one straight after the other, with the browser's clock fixed,
/// so the client build is the only difference between them.
/// </summary>
[Category("Screenshots")]
public abstract partial class ScreenshotTestBase : UiTestBase
{
    private static readonly ViewportSize[] Viewports =
    [
        new() { Width = 1600, Height = 900 },
        new() { Width = 800, Height = 900 },
        new() { Width = 375, Height = 812 },
    ];

    private static readonly int[] AxeWidths = [1600, 375];

    private const string Toggles = "[aria-haspopup='menu']:visible, [aria-haspopup='true']:visible, [aria-haspopup='dialog']:visible";

    private readonly ConcurrentDictionary<IBrowserContext, ConcurrentDictionary<IRequest, bool>> _inFlight = new();

    private static readonly ConcurrentDictionary<string, Task<byte[]>> JpegsAsPng = new();

    protected UiWebApplicationFactory BaseFactory { get; private set; } = null!;

    /// <summary>
    /// The moment both apps start from and the browser stays at: noon Eastern on this week's Monday, outside the public
    /// bidding window, as in the post-draft tests.
    /// </summary>
    protected Instant PinnedTime { get; private set; }

    protected override bool TraceContexts => false;

    protected sealed override UiWebApplicationFactory CreateFactory() => CreateFactory(UiRun.Dist);

    /// <summary>
    /// One side's copy of the app, for a fixture that needs both set up differently.
    /// </summary>
    protected virtual UiWebApplicationFactory CreateFactory(string dist) => new(dist);

    [OneTimeSetUp]
    public void StartBaseAppAndPinClocks()
    {
        ScreenshotRun.Start();
        BaseFactory = CreateFactory(ScreenshotRun.BaseDist);
        BaseFactory.Start();

        var today = SystemClock.Instance.GetCurrentInstant().ToEasternDate();
        var monday = today.With(DateAdjusters.PreviousOrSame(IsoDayOfWeek.Monday));
        PinnedTime = (monday + new LocalTime(12, 0)).InZoneStrictly(TimeExtensions.EasternTimeZone).ToInstant();
        foreach (var factory in new[] { Factory, BaseFactory })
        {
            ((AdjustableClock)factory.Services.GetRequiredService<NodaTime.IClock>()).SetInitialTime(PinnedTime);
        }
    }

    [OneTimeTearDown]
    public async Task WriteReportsAndStopBaseApp()
    {
        await ScreenshotRun.WriteReportsAsync();
        BaseFactory.Dispose();
    }

    protected override async Task PrepareContextAsync(IBrowserContext context)
    {
        // Cover art and the Google Fonts link come from other hosts; refusing them keeps both sides the same.
        await context.RouteAsync(IsOtherHost, route => route.AbortAsync());
        await context.RouteAsync(url => !IsOtherHost(url) && new Uri(url).AbsolutePath.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase), ServeJpegAsPngAsync);
        await context.Clock.SetFixedTimeAsync(PinnedTime.ToDateTimeUtc());
        // Headless Chrome hides its scrollbars but still keeps the space a scrollbar-gutter reserves for one, which would be an
        // empty strip down every capture. The site no longer sets one, but a base commit may.
        await context.AddInitScriptAsync(
            """
            const styles = new CSSStyleSheet();
            styles.replaceSync('html { scrollbar-gutter: auto !important; }');
            document.adoptedStyleSheets.push(styles);
            """);

        var inFlight = _inFlight.GetOrAdd(context, _ => new ConcurrentDictionary<IRequest, bool>());
        context.Request += (_, request) =>
        {
            // The draft's SignalR connection stays open for as long as the page does.
            if (request.ResourceType is not ("websocket" or "eventsource") && !request.Url.Contains("/updatehub", StringComparison.OrdinalIgnoreCase))
            {
                inFlight[request] = true;
            }
        };
        context.RequestFinished += (_, request) => inFlight.TryRemove(request, out bool _);
        context.RequestFailed += (_, request) =>
        {
            inFlight.TryRemove(request, out bool _);
            if (!IsOtherHost(request.Url))
            {
                TestContext.Progress.WriteLine($"Request failed: {request.Method} {request.Url} ({request.ResourceType}): {request.Failure}");
            }
        };
    }

    /// <summary>
    /// Chrome decodes a JPEG drawn smaller than its size in more than one way, a few shades apart, so one load can differ
    /// from the next. The same image as a PNG is decoded one way.
    /// </summary>
    private static async Task ServeJpegAsPngAsync(IRoute route)
    {
        var png = await JpegsAsPng.GetOrAdd(route.Request.Url, async _ =>
        {
            var response = await route.FetchAsync();
            using var bitmap = SKBitmap.Decode(await response.BodyAsync()) ?? throw new InvalidOperationException($"{route.Request.Url} isn't a JPEG.");
            using var encoded = bitmap.Encode(SKEncodedImageFormat.Png, 100);
            return encoded.ToArray();
        });
        await route.FulfillAsync(new RouteFulfillOptions { BodyBytes = png, ContentType = "image/png", Status = 200 });
    }

    private static bool IsOtherHost(string url)
    {
        var uri = new Uri(url);
        return uri.Scheme is "http" or "https" && !uri.IsLoopback;
    }

    /// <summary>
    /// Captures the page at every width from both sides, then each modal it can open, and scans the working tree's side.
    /// </summary>
    /// <remarks>
    /// The six pages (three widths, two sides) work at the same time. Each page is still driven one step at a time.
    /// </remarks>
    /// <param name="masks">Parts of the page that show live values, such as a timing, covered on both sides.</param>
    /// <param name="dialogs">Modals the page opens from code, which can't be found through an opener's aria-controls.</param>
    /// <param name="states">Other states of the page, such as a stepper's later steps, each shot as a whole page.</param>
    protected async Task CaptureAsync(string group, string path, Guid? userID, Func<IPage, IEnumerable<ILocator>>? masks = null, IReadOnlyList<CodeOpenedDialog>? dialogs = null,
        IReadOnlyList<PageState>? states = null)
    {
        // Contexts are opened one at a time, since the base class keeps them in a list.
        var pages = new List<(ViewportSize Viewport, IPage Base, IPage Head)>();
        foreach (var viewport in Viewports)
        {
            pages.Add((viewport, await NewPageAsync(viewport, BaseFactory), await NewPageAsync(viewport, Factory)));
        }

        var target = userID is null ? path : $"/dev/sign-in-as?userId={userID}&returnUrl={Uri.EscapeDataString(path)}";
        await Task.WhenAll(pages.SelectMany(p => new[] { p.Base, p.Head }).Select(async page =>
        {
            await page.GotoAsync(target);
            await SettleAsync(page);
        }));

        await Task.WhenAll(pages.Select(p => CaptureWidthAsync(group, path, p.Viewport, p.Base, p.Head, masks, dialogs ?? [], states ?? [])));
    }

    private async Task CaptureWidthAsync(
        string group,
        string path,
        ViewportSize viewport,
        IPage basePage,
        IPage headPage,
        Func<IPage, IEnumerable<ILocator>>? masks,
        IReadOnlyList<CodeOpenedDialog> dialogs,
        IReadOnlyList<PageState> states)
    {
        var scan = AxeWidths.Contains(viewport.Width);
        var pageShots = await Task.WhenAll(FullPageAsync(basePage, masks), FullPageAsync(headPage, masks));
        await ScreenshotRun.RecordAsync(group, "page", viewport.Width, pageShots[0], pageShots[1]);
        if (scan)
        {
            await ScanAsync(group, "page", viewport.Width, headPage.Locator("body"));
        }

        var modals = await Task.WhenAll(FindModalsAsync(basePage), FindModalsAsync(headPage));
        var (baseModals, headModals) = (modals[0], modals[1]);
        foreach (var modalID in headModals.Keys.Concat(baseModals.Keys).Distinct())
        {
            var name = $"modal-{GuidPattern().Replace(modalID, "x")}";
            var baseShot = baseModals.TryGetValue(modalID, out var baseOpener)
                ? CaptureModalAsync(basePage, viewport, () => OpenModalAsync(basePage, baseOpener), path)
                : Task.FromResult<byte[]?>(null);
            var headShot = headModals.TryGetValue(modalID, out var headOpener)
                ? CaptureModalAsync(headPage, viewport, () => OpenModalAsync(headPage, headOpener), path, scan ? dialog => ScanAsync(group, name, viewport.Width, dialog) : null)
                : Task.FromResult<byte[]?>(null);
            await ScreenshotRun.RecordAsync(group, name, viewport.Width, await baseShot, await headShot);
        }

        foreach (var codeOpened in dialogs)
        {
            // Finding the other modals opens and closes every menu, so each of these starts from a fresh load.
            await Task.WhenAll(new[] { basePage, headPage }.Select(async page =>
            {
                await page.GotoAsync(path);
                await SettleAsync(page);
            }));

            var shots = await Task.WhenAll(
                CaptureModalAsync(basePage, viewport, () => OpenFromCodeAsync(basePage, codeOpened), path),
                CaptureModalAsync(headPage, viewport, () => OpenFromCodeAsync(headPage, codeOpened), path, scan ? dialog => ScanAsync(group, codeOpened.Name, viewport.Width, dialog) : null));
            await ScreenshotRun.RecordAsync(group, codeOpened.Name, viewport.Width, shots[0], shots[1]);
        }

        foreach (var state in states)
        {
            var shots = await Task.WhenAll(
                CaptureStateAsync(basePage, path, state, masks, missingAllowed: true),
                CaptureStateAsync(headPage, path, state, masks, missingAllowed: false));
            await ScreenshotRun.RecordAsync(group, state.Name, viewport.Width, shots[0], shots[1]);
            if (scan)
            {
                await ScanAsync(group, state.Name, viewport.Width, headPage.Locator("body"));
            }
        }
    }

    /// <summary>
    /// Loads the page afresh, reaches the state and shoots the whole page. The base build may not have the state yet, as
    /// when a page becomes a stepper; then its side is left out of the report rather than failing the run.
    /// </summary>
    private async Task<byte[]?> CaptureStateAsync(IPage page, string path, PageState state, Func<IPage, IEnumerable<ILocator>>? masks, bool missingAllowed)
    {
        await page.GotoAsync(path);
        await SettleAsync(page);
        try
        {
            await state.Reach(page);
        }
        catch (Exception) when (missingAllowed)
        {
            return null;
        }

        await SettleAsync(page);
        return await FullPageAsync(page, masks);
    }

    private static Task<byte[]> FullPageAsync(IPage page, Func<IPage, IEnumerable<ILocator>>? masks) => SteadyAsync(() => page.ScreenshotAsync(new PageScreenshotOptions
    {
        Mask = masks?.Invoke(page),
        FullPage = true,
        Animations = ScreenshotAnimations.Disabled,
        Caret = ScreenshotCaret.Hide,
        Scale = ScreenshotScale.Css,
    }));

    /// <summary>
    /// Takes the screenshot until two in a row match, as Playwright's own screenshot assertions do, in case Chrome paints
    /// part of the page again after the first.
    /// </summary>
    private static async Task<byte[]> SteadyAsync(Func<Task<byte[]>> capture)
    {
        var previous = await capture();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var next = await capture();
            if (next.AsSpan().SequenceEqual(previous))
            {
                return next;
            }

            previous = next;
        }

        return previous;
    }

    /// <summary>
    /// Waits for the page's requests to finish, its spinners to go, and its images and fonts to load. A local image that
    /// fails to load fails the capture, rather than showing up as a difference.
    /// </summary>
    private async Task SettleAsync(IPage page)
    {
        var inFlight = _inFlight[page.Context];
        var stopwatch = Stopwatch.StartNew();
        var quietSince = TimeSpan.Zero;
        while (true)
        {
            var spinners = await page.Locator(".fa-spin:visible, .spinner-border:visible, .spinner-grow:visible").CountAsync();
            if (!inFlight.IsEmpty || spinners > 0)
            {
                quietSince = stopwatch.Elapsed;
            }
            else if (stopwatch.Elapsed - quietSince > TimeSpan.FromMilliseconds(400))
            {
                break;
            }

            if (stopwatch.Elapsed > TimeSpan.FromSeconds(20))
            {
                var pending = string.Join(", ", inFlight.Keys.Select(request => request.Url));
                throw new TimeoutException($"{page.Url} didn't settle in 20 seconds. Requests in flight: {(pending.Length > 0 ? pending : "none")}; spinners: {spinners}.");
            }

            await Task.Delay(50);
        }

        await page.WaitForFunctionAsync("() => [...document.images].every(image => image.complete)", null, new PageWaitForFunctionOptions { Timeout = 10000 });
        var broken = await page.EvaluateAsync<string[]>("() => [...document.images].filter(image => image.naturalWidth === 0 && image.src.startsWith(location.origin)).map(image => image.src)");
        if (broken.Length > 0)
        {
            throw new InvalidOperationException($"{page.Url} has images that didn't load: {string.Join(", ", broken)}");
        }

        await page.EvaluateAsync("() => document.fonts.ready.then(() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve))))");
    }

    private sealed record ModalOpener(string ModalID, int Toggle);

    /// <summary>
    /// A modal the page opens from code (a <c>useConfirm()</c> dialog, a modal shown through its ref), named for the
    /// report, and the clicks that open it.
    /// </summary>
    protected sealed record CodeOpenedDialog(string Name, Func<IPage, Task> Open);

    /// <summary>
    /// A state of the page that only clicks reach, named for the report, and the clicks that reach it from a fresh load.
    /// </summary>
    protected sealed record PageState(string Name, Func<IPage, Task> Reach);

    /// <summary>
    /// The modals the page can open, found through the aria-controls that v-b-modal sets on whatever opens one, including
    /// items in dropdown menus and drawers (the League page's actions below lg). Keyed by modal id, in page order.
    /// </summary>
    private static async Task<Dictionary<string, ModalOpener>> FindModalsAsync(IPage page)
    {
        var found = new Dictionary<string, ModalOpener>();
        await ExpandDisclosuresAsync(page);
        foreach (var id in await VisibleOpenersAsync(page))
        {
            found.TryAdd(id, new ModalOpener(id, -1));
        }

        var toggles = page.Locator(Toggles);
        var toggleCount = await toggles.CountAsync();
        for (var toggle = 0; toggle < toggleCount; toggle++)
        {
            await toggles.Nth(toggle).ClickAsync();
            await page.WaitForTimeoutAsync(150);
            await ExpandDisclosuresAsync(page);
            foreach (var id in await VisibleOpenersAsync(page))
            {
                found.TryAdd(id, new ModalOpener(id, toggle));
            }

            await CloseToggledAsync(page, toggles.Nth(toggle));
        }

        return found;
    }

    /// <summary>
    /// Escape closes a menu at once, but a drawer (the League page's sheet below lg) only once focus is inside it, which
    /// it moves there only when it's finished opening. So while the toggle still says it's expanded, Escape again.
    /// </summary>
    private static async Task CloseToggledAsync(IPage page, ILocator toggle)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            await page.Keyboard.PressAsync("Escape");
            await page.WaitForTimeoutAsync(150);
            if (await toggle.GetAttributeAsync("aria-expanded") != "true")
            {
                return;
            }
        }

        throw new InvalidOperationException("A toggle's menu or drawer didn't close on Escape.");
    }

    /// <summary>
    /// Opens every closed disclosure in view, such as the League sidebar's groups, so the modal openers inside it show:
    /// a button that says it's collapsed and controls something that isn't a dialog, a drawer or a menu. Rounds, for
    /// groups inside groups. The site's header is left alone, so the phone's nav stays closed.
    /// </summary>
    /// <remarks>
    /// Vue ignores an event stamped no later than its handler was attached, and the stamp is Date.now, which the
    /// pinned clock holds still. So once a handler further up has stamped a click (the sidebar's capture-phase one),
    /// the button's own handler skips it. The click is sent already stamped as late as can be.
    /// </remarks>
    private static async Task ExpandDisclosuresAsync(IPage page)
    {
        for (var round = 0; round < 5; round++)
        {
            var opened = await page.EvaluateAsync<int>("""
                () => {
                  let opened = 0;
                  for (const button of document.querySelectorAll('button[aria-expanded="false"][aria-controls]:not([aria-haspopup])')) {
                    if (button.closest('header') || !button.checkVisibility({ checkOpacity: true, checkVisibilityCSS: true })) continue;
                    const controlled = document.getElementById(button.getAttribute('aria-controls'));
                    if (!controlled || controlled.getAttribute('role') === 'dialog' || controlled.classList.contains('modal')
                      || [...controlled.classList].some(name => name.startsWith('offcanvas'))) continue;
                    const click = new MouseEvent('click', { bubbles: true, cancelable: true, view: window });
                    click._vts = Number.MAX_SAFE_INTEGER;
                    button.dispatchEvent(click);
                    opened++;
                  }
                  return opened;
                }
                """);
            if (opened == 0)
            {
                return;
            }

            await page.WaitForTimeoutAsync(400);
        }
    }

    private static async Task<IReadOnlyList<string>> VisibleOpenersAsync(IPage page)
    {
        var ids = await page.EvaluateAsync<string[]>("""
            () => {
              // A drawer is a dialog too while it's not in place, but it's opened as a toggle, not captured as a modal.
              const isDialog = id => {
                const element = document.getElementById(id);
                return element !== null
                  && (element.getAttribute('role') === 'dialog' || element.classList.contains('modal'))
                  && ![...element.classList].some(name => name.startsWith('offcanvas'));
              };
              const ids = [];
              for (const opener of document.querySelectorAll('[aria-controls]')) {
                if (!opener.checkVisibility({ checkOpacity: true, checkVisibilityCSS: true })) continue;
                for (const id of opener.getAttribute('aria-controls').split(/\s+/)) {
                  if (id && isDialog(id) && !ids.includes(id)) ids.push(id);
                }
              }
              return ids;
            }
            """);
        return ids;
    }

    private static async Task<ILocator> OpenModalAsync(IPage page, ModalOpener opener)
    {
        if (opener.Toggle >= 0)
        {
            await page.Locator(Toggles).Nth(opener.Toggle).ClickAsync();
            await page.WaitForTimeoutAsync(150);
        }

        // A drawer's contents start afresh each time it opens, its groups closed again.
        await ExpandDisclosuresAsync(page);
        await page.Locator($"[aria-controls~='{opener.ModalID}']").Filter(new LocatorFilterOptions { Visible = true }).First.ClickAsync();
        return page.Locator($"[id='{opener.ModalID}']");
    }

    private static async Task<ILocator> OpenFromCodeAsync(IPage page, CodeOpenedDialog dialog)
    {
        await dialog.Open(page);
        return page.GetByRole(AriaRole.Dialog).Last;
    }

    /// <summary>
    /// Opens the modal, captures its content box (making the viewport tall enough to hold it), and closes it again.
    /// A full-screen modal's box is the viewport's height, its body scrolling inside it, so the viewport also grows by
    /// however far the body scrolls, which shows the whole body.
    /// </summary>
    private async Task<byte[]?> CaptureModalAsync(IPage page, ViewportSize viewport, Func<Task<ILocator>> open, string path, Func<ILocator, Task>? whileOpen = null)
    {
        var dialog = await open();
        var content = dialog.Locator(".modal-content");
        await content.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 5000 });
        await SettleAsync(page);

        var box = await content.BoundingBoxAsync() ?? throw new InvalidOperationException($"A modal on {path} has no box.");
        var bodyOverflow = await content.EvaluateAsync<double>(
            "content => { const body = content.querySelector('.modal-body'); return body ? body.scrollHeight - body.clientHeight : 0; }");
        var neededHeight = (int)Math.Ceiling(box.Y + box.Height + bodyOverflow + 40);
        if (neededHeight > viewport.Height)
        {
            await page.SetViewportSizeAsync(viewport.Width, neededHeight);
            await SettleAsync(page);
        }

        var shot = await SteadyAsync(() => content.ScreenshotAsync(new LocatorScreenshotOptions
        {
            Animations = ScreenshotAnimations.Disabled,
            Caret = ScreenshotCaret.Hide,
            Scale = ScreenshotScale.Css,
        }));

        if (whileOpen is not null)
        {
            await whileOpen(dialog);
        }

        if (neededHeight > viewport.Height)
        {
            await page.SetViewportSizeAsync(viewport.Width, viewport.Height);
        }

        await page.Keyboard.PressAsync("Escape");
        try
        {
            await content.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 3000 });
        }
        catch (TimeoutException)
        {
            // Some modals don't close on Escape; a fresh page is the sure way back.
            await page.GotoAsync(path);
        }

        await SettleAsync(page);
        return shot;
    }

    private static async Task ScanAsync(string group, string name, int width, ILocator scope)
    {
        var result = await scope.RunAxe(Accessibility.WcagAA);
        var findings = result.Violations.Select(violation => new AxeFinding(
            group,
            name,
            width,
            violation.Id,
            violation.Impact ?? "",
            violation.Help,
            violation.HelpUrl,
            violation.Nodes.Length,
            violation.Nodes.Select(node => node.Target?.ToString() ?? "").ToList()));
        ScreenshotRun.RecordAxe(group, name, width, findings);
    }

    [GeneratedRegex("[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}")]
    private static partial Regex GuidPattern();
}
