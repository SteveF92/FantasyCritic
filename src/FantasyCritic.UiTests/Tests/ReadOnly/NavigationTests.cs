using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace FantasyCritic.UiTests.Tests.ReadOnly;

/// <summary>
/// The router's redirects and history, and the top nav bar logged out, logged in and on a phone.
/// </summary>
public sealed class NavigationTests : UiTestBase
{
    // Signed in, so that Go back home ends on the home page: the welcome page sends a signed-in user there.
    [Test]
    public async Task UnknownPathShowsNotFound()
    {
        var user = await NewUserAsync();
        var page = await NewSignedInPageAsync(user, "/no-such-page");

        await Expect(page).ToHaveURLAsync(new Regex("/no-such-page$"));
        await Expect(Ui.Heading(page, "Woops!")).ToBeVisibleAsync();
        await Ui.LinkButton(page, "Go back home").ClickAsync();
        await Expect(Ui.Heading(page, $"Welcome {user.DisplayName}!")).ToBeVisibleAsync();
    }

    [Test]
    public async Task LoggedOutUnknownPathShowsNotFound()
    {
        var page = await NewPageAsync();
        await page.GotoAsync("/no-such-page");

        await Expect(Ui.Heading(page, "Woops!")).ToBeVisibleAsync();
    }

    // The old router took a URL in any case.
    [TestCase("/publicLeagues")]
    [TestCase("/publicleagues")]
    public async Task OldCamelCaseUrlGoesToItsKebabCaseUrl(string path)
    {
        var page = await NewPageAsync();
        await page.GotoAsync($"{path}?from=bookmark");

        await Expect(page).ToHaveURLAsync(new Regex("/public-leagues\\?from=bookmark$"));
        await Expect(Ui.Heading(page, "Public Leagues")).ToBeVisibleAsync();
    }

    [Test]
    public async Task LoggedOutPrivatePageGoesToLogin()
    {
        var page = await NewPageAsync();
        await page.GotoAsync("/home");

        await Expect(page).ToHaveURLAsync(new Regex("/Account/Login", RegexOptions.IgnoreCase));
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Log in", Exact = true })).ToBeVisibleAsync();
    }

    [Test]
    public async Task BackAndForwardMoveThroughSpaHistory()
    {
        var page = await NewPageAsync();
        await page.GotoAsync("/about");
        await Expect(Ui.Heading(page, "About")).ToBeVisibleAsync();

        await page.GetByRole(AriaRole.Navigation).GetByRole(AriaRole.Link, new() { Name = "FAQ" }).ClickAsync();
        await Expect(Ui.Heading(page, "Frequently Asked Questions")).ToBeVisibleAsync();

        await page.GoBackAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/about$"));
        await Expect(Ui.Heading(page, "About")).ToBeVisibleAsync();

        await page.GoForwardAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/faq$"));
        await Expect(Ui.Heading(page, "Frequently Asked Questions")).ToBeVisibleAsync();
    }

    [Test]
    public async Task BackFromALinkWithinThePageGoesBackToTheLinks()
    {
        var page = await NewPageAsync();
        await page.GotoAsync("/faq");
        var link = page.GetByRole(AriaRole.Link, new() { Name = "Winning", Exact = true });
        await link.ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/faq#"));
        await Expect(link).Not.ToBeInViewportAsync();

        await page.GoBackAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/faq$"));
        await Expect(link).ToBeInViewportAsync();
    }

    [Test]
    public async Task AFailedStartSaysSoAndCanBeTriedAgain()
    {
        var page = await NewPageAsync();
        const string basicData = "**/api/CombinedData/BasicData";
        await page.RouteAsync(basicData, route => route.AbortAsync());
        await page.GotoAsync("/about");
        await Expect(page.GetByRole(AriaRole.Main).GetByRole(AriaRole.Alert)).ToBeVisibleAsync();
        ForgetProblems();

        await page.UnrouteAsync(basicData);
        await page.GetByRole(AriaRole.Navigation).GetByRole(AriaRole.Link, new() { Name = "FAQ" }).ClickAsync();
        await Expect(Ui.Heading(page, "Frequently Asked Questions")).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Main).GetByRole(AriaRole.Alert)).ToHaveCountAsync(0);
    }

    [Test]
    public async Task LoggedOutNavOffersLogInAndSignUp()
    {
        var page = await NewPageAsync();
        await page.GotoAsync("/about");
        var nav = page.GetByRole(AriaRole.Navigation);

        await Expect(Ui.LinkButton(nav, "Log In")).ToHaveAttributeAsync("href", "/Account/Login");
        await Expect(Ui.LinkButton(nav, "Sign Up")).ToHaveAttributeAsync("href", "/Account/Register");

        await nav.GetByRole(AriaRole.Link, new() { Name = "Games" }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/games$"));
        await Expect(Ui.Heading(page, "Master Games List")).ToBeVisibleAsync();
    }

    [Test]
    public async Task SignedInNavHasUserMenu()
    {
        var user = await NewUserAsync();
        var page = await NewSignedInPageAsync(user, "/about");
        var nav = page.GetByRole(AriaRole.Navigation);

        await Expect(Ui.LinkButton(nav, "Log In")).ToHaveCountAsync(0);
        var manageAccount = page.GetByRole(AriaRole.Menuitem, new() { Name = "Manage Account" });
        await Expect(manageAccount).ToBeHiddenAsync();

        await nav.GetByRole(AriaRole.Button, new() { Name = user.DisplayName }).ClickAsync();
        await Expect(manageAccount).ToBeVisibleAsync();
        await Expect(manageAccount).ToHaveAttributeAsync("href", "/Account/Manage");
        await Expect(page.GetByRole(AriaRole.Menuitem, new() { Name = "Log Off" })).ToHaveAttributeAsync("href", "/Account/Logout");
    }

    [Test]
    public async Task PhoneNavOpensFromTheToggler()
    {
        var page = await NewPageAsync(new ViewportSize { Width = 375, Height = 812 });
        await page.GotoAsync("/about");
        var howToPlay = page.GetByRole(AriaRole.Navigation).GetByRole(AriaRole.Link, new() { Name = "How to Play" });
        var toggler = page.GetByRole(AriaRole.Button, new() { Name = "Toggle navigation" });

        await Expect(howToPlay).ToBeHiddenAsync();
        await toggler.ClickAsync();
        await Expect(howToPlay).ToBeVisibleAsync();

        await toggler.ClickAsync();
        await Expect(howToPlay).ToBeHiddenAsync();

        await toggler.ClickAsync();
        await howToPlay.ClickAsync();
        await Expect(Ui.Heading(page, "How to Play")).ToBeVisibleAsync();
    }
}
