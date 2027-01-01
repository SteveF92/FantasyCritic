using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using FantasyCritic.Lib.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Tests.Auth;

/// <summary>
/// Emailed links go to the configured site, whatever host the request that sent them claims to be for. Otherwise anyone could
/// have the site email a user a password reset link that hands its code to another site.
/// </summary>
[TestFixture]
public class EmailedLinkTests : IntegrationTestBase
{
    // With the www, since the site redirects any host without one.
    private const string ForgedHost = "www.attacker.example";

    [Test]
    public async Task ConfirmationAndPasswordResetLinks_IgnoreTheRequestsHost()
    {
        var (email, password, displayName) = NewUser();
        using var session = new ApiSession(Factory);
        session.ClaimHost(ForgedHost);

        await session.RegisterAsync(email, password, displayName);
        await session.RequestPasswordResetAsync(email);

        using (Assert.EnterMultipleScope())
        {
            AssertLinksToTheSite(email, "/Account/ConfirmEmail?");
            AssertLinksToTheSite(email, "/Account/ResetPassword?");
        }
    }

    [Test]
    public async Task LeagueInviteLinks_IgnoreTheRequestsHost()
    {
        var (email, password, displayName) = NewUser();
        var (existingUserEmail, existingUserPassword, existingUserDisplayName) = NewUser();
        var (newUserEmail, _, _) = NewUser();
        using var manager = new ApiSession(Factory);
        using var existingUser = new ApiSession(Factory);
        await manager.RegisterAsync(email, password, displayName);
        await existingUser.RegisterWithoutConfirmingAsync(existingUserEmail, existingUserPassword, existingUserDisplayName);
        var year = await LeagueTestHelpers.GetOpenYearAsync(manager);
        var leagueID = await LeagueTestHelpers.CreateLeagueAsync(manager, LeagueScenarios.Standard, year);

        manager.ClaimHost(ForgedHost);
        await manager.LeagueManager.InvitePlayerAsync(new CreateInviteRequest { LeagueID = leagueID, InviteEmail = existingUserEmail });
        await manager.LeagueManager.InvitePlayerAsync(new CreateInviteRequest { LeagueID = leagueID, InviteEmail = newUserEmail });

        using (Assert.EnterMultipleScope())
        {
            AssertLinksToTheSite(existingUserEmail, "");
            AssertLinksToTheSite(newUserEmail, "");
        }
    }

    private void AssertLinksToTheSite(string email, string path)
    {
        var baseAddress = Factory.Services.GetRequiredService<EnvironmentConfiguration>().BaseAddress;
        var emails = Factory.CapturingEmailSender.GetEmailsTo(email);
        var links = emails.SelectMany(x => Regex.Matches(x.HtmlMessage, "href=\"([^\"]*)\"")).Select(x => WebUtility.HtmlDecode(x.Groups[1].Value)).ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(links, Has.Some.StartsWith(baseAddress + path), $"The email should link to {path} on the site.");
            Assert.That(emails.Select(x => x.HtmlMessage), Has.None.Contains(ForgedHost));
        }
    }
}
