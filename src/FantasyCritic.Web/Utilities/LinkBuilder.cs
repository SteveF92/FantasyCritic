using System.Text.Encodings.Web;
using FantasyCritic.Lib.Identity;

namespace FantasyCritic.Web.Utilities;

/// <summary>
/// Builds the account links that are emailed to users. The address must be the configured one: a request can claim to be for
/// any host, which would send the link's code to someone else's site.
/// </summary>
public static class LinkBuilder
{
    public static async Task<string> GetConfirmEmailLink(FantasyCriticUserManager userManager, FantasyCriticUser user, string baseAddress)
    {
        var code = await userManager.GenerateEmailConfirmationTokenAsync(user);
        var encodedCode = UrlEncoder.Default.Encode(code);
        var link = $"{baseAddress}/Account/ConfirmEmail?userId={user.Id}&code={encodedCode}";
        return link;
    }

    public static async Task<string> GetForgotPasswordLink(FantasyCriticUserManager userManager, FantasyCriticUser user, string baseAddress)
    {
        var code = await userManager.GeneratePasswordResetTokenAsync(user);
        var encodedCode = UrlEncoder.Default.Encode(code);
        var link = $"{baseAddress}/Account/ResetPassword?code={encodedCode}";
        return link;
    }

    public static async Task<string> GetChangeEmailLink(FantasyCriticUserManager userManager, FantasyCriticUser user, string newEmail, string baseAddress)
    {
        var code = await userManager.GenerateChangeEmailTokenAsync(user, newEmail);
        var encodedCode = UrlEncoder.Default.Encode(code);
        var encodedNewEmail = UrlEncoder.Default.Encode(newEmail);
        var link = $"{baseAddress}/Account/ConfirmEmailChange?userId={user.Id}&email={encodedNewEmail}&code={encodedCode}";
        return link;
    }
}
