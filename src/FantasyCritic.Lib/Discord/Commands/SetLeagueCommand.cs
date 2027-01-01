using System.Text.RegularExpressions;
using Discord;
using Discord.Interactions;
using DiscordDotNetUtilities.Interfaces;
using FantasyCritic.Lib.DependencyInjection;
using FantasyCritic.Lib.Discord.Handlers;
using FantasyCritic.Lib.Discord.UrlBuilders;
using FantasyCritic.Lib.Discord.Utilities;
using FantasyCritic.Lib.Extensions;
using FantasyCritic.Lib.Interfaces;
using JetBrains.Annotations;
using Serilog;

namespace FantasyCritic.Lib.Discord.Commands;

public class SetLeagueCommand : InteractionModuleBase<SocketInteractionContext>
{
    private static readonly ILogger Logger = Log.ForContext<SetLeagueCommand>();

    private readonly IDiscordRepo _discordRepo;
    private readonly IClock _clock;
    private readonly IDiscordFormatter _discordFormatter;
    private readonly IFantasyCriticRepo _fantasyCriticRepo;
    private readonly IConferenceRepo _conferenceRepo;
    private readonly IReadOnlyFantasyCriticUserStore _userStore;
    private readonly EnvironmentConfiguration _environmentConfiguration;
    private readonly RoleHandler _roleHandler;

    public SetLeagueCommand(IDiscordRepo discordRepo,
        IClock clock,
        IDiscordFormatter discordFormatter,
        IFantasyCriticRepo fantasyCriticRepo,
        IConferenceRepo conferenceRepo,
        IReadOnlyFantasyCriticUserStore userStore,
        EnvironmentConfiguration environmentConfiguration,
        RoleHandler roleHandler)
    {
        _discordRepo = discordRepo;
        _clock = clock;
        _discordFormatter = discordFormatter;
        _fantasyCriticRepo = fantasyCriticRepo;
        _conferenceRepo = conferenceRepo;
        _userStore = userStore;
        _environmentConfiguration = environmentConfiguration;
        _roleHandler = roleHandler;
    }

    [UsedImplicitly]
    [SlashCommand("set-league", "Sets the league to be associated with the current channel.")]
    public async Task SetLeague(
        [Summary("league_url_id", "The League ID or the URL for your league.")] string leagueIdParam,
        [Summary("year", "The year of the league to track. If not specified, the current year will be used.")] int? year = null,
        [Summary("bot_admin_role", "The role that is permitted to administer the bot.")] IRole? botAdminRole = null
        )
    {
        await DeferAsync();
        Logger.Information("Attempting to set up channel {ChannelID} to track league {LeagueID}", Context.Channel.Id, leagueIdParam);

        var existingLeagueChannel = await _discordRepo.GetMinimalLeagueChannel(Context.Guild.Id, Context.Channel.Id);
        if (existingLeagueChannel != null &&
            !_roleHandler.CanAdministrate(Context.Guild, Context.User, existingLeagueChannel))
        {
            await FollowupAsync(embed: _discordFormatter.BuildErrorEmbedWithUserFooter(
                "Cannot Manage The Bot",
                "You do not have permission to adjust bot configurations.",
                Context.User));
            return;
        }

        var dateToCheck = _clock.GetGameEffectiveDate();

        string leagueId;

        const string pattern = @"(?:https?://)?(?:www\.)?(fantasycritic\.games|localhost:\d+)/league/([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})/(\d{4})";

        var match = Regex.Match(leagueIdParam, pattern);

        if (match.Success)
        {
            leagueId = match.Groups[2].Value.ToLower().Trim();
            var yearValue = match.Groups[3].Value.ToLower().Trim();

            // if they've specified a year, use that year instead. otherwise, pull it from the URL.
            if (year == null)
            {
                int.TryParse(yearValue, out var yearInt);
                year = yearInt;
            }
        }
        else
        {
            leagueId = leagueIdParam.ToLower().Trim();
        }

        if (string.IsNullOrEmpty(leagueId))
        {
            await FollowupAsync(embed: _discordFormatter.BuildErrorEmbedWithUserFooter(
                "Error Setting League",
                "A league ID or URL is required.",
                Context.User));
            return;
        }

        if (!Guid.TryParse(leagueId, out var leagueGuid))
        {
            await FollowupAsync(embed: _discordFormatter.BuildErrorEmbedWithUserFooter(
                "Error Setting League",
                $"`{leagueId}` is not a valid league ID.",
                Context.User));
            return;
        }

        var league = await _fantasyCriticRepo.GetLeague(leagueGuid);
        if (league == null)
        {
            await FollowupAsync(embed: _discordFormatter.BuildErrorEmbedWithUserFooter(
                "Error Setting League",
                $"No league was found for the league with an ID of `{leagueId}`.",
                Context.User));
            return;
        }

        if (!league.PublicLeague)
        {
            const string responseMessage = "You do not have access to this league. To link a private league, you must be a member of the league, and you must link your Fantasy Critic and Discord accounts.";
            if (Context.User is null)
            {
                await FollowupAsync(embed: _discordFormatter.BuildErrorEmbed(
                    "Error Setting League",
                    responseMessage));
                return;
            }

            var discordUser = Context.User!;
            var fantasyCriticUser = await _userStore.FindByLoginAsync("Discord", discordUser.Id.ToString(), CancellationToken.None);
            if (fantasyCriticUser is null)
            {
                await FollowupAsync(embed: _discordFormatter.BuildErrorEmbedWithUserFooter(
                    "Error Setting League",
                    responseMessage,
                    Context.User));
                return;
            }

            var usersInLeague = (await _fantasyCriticRepo.GetUsersInLeague(league.LeagueID)).ToList();

            // if this is a conference, the manager may not be in the private league, so allow them to also set up the league
            var isConferenceManager = false;
            if (league.ConferenceID != null)
            {
                var conference = await _conferenceRepo.GetConference(league.ConferenceID.Value);
                if (conference != null)
                {
                    isConferenceManager = conference.ConferenceManager.UserID == fantasyCriticUser.UserID;
                }
            }

            if (!isConferenceManager && !usersInLeague.Contains(fantasyCriticUser))
            {
                await FollowupAsync(embed: _discordFormatter.BuildErrorEmbedWithUserFooter(
                    "Error Setting League",
                    responseMessage,
                    Context.User));
                return;
            }
        }

        try
        {
            await _discordRepo.SetLeagueChannel(new Guid(leagueId), Context.Guild.Id, Context.Channel.Id, year, botAdminRole?.Id);
        }
        catch (Exception ex)
        {
            if (ex.Message.ToLower().Contains("duplicate"))
            {
                await FollowupAsync(embed: _discordFormatter.BuildErrorEmbedWithUserFooter(
                    "Error Saving Channel Configuration",
                    "This channel is already registered to this league.",
                    Context.User));
                return;
            }
            await FollowupAsync(embed: _discordFormatter.BuildErrorEmbedWithUserFooter(
                "Error Saving Channel Configuration",
                "There was an error saving this league configuration.",
                Context.User));
            return;
        }

        //Resolve the year the same way the other commands will, so the name and the link are for the same year.
        var supportedYears = await _fantasyCriticRepo.GetSupportedYears();
        var leagueChannel = await _discordRepo.GetLeagueChannel(Context.Guild.Id, Context.Channel.Id, supportedYears, year);
        var leagueUrlBuilder =
            new LeagueUrlBuilder(_environmentConfiguration.BaseAddress, league.LeagueID, leagueChannel?.LeagueYear.Year ?? dateToCheck.Year);
        var leagueLinkWithName = leagueUrlBuilder.BuildUrl(leagueChannel?.LeagueYear.DisplayName ?? league.LeagueName);

        var hasPermissionToSendMessages = Context.Channel.HasPermissionToSendMessagesInChannel(Context.Client.CurrentUser.Id);
        var permissionToSendMessagesText = hasPermissionToSendMessages
            ? "✅ The bot permissions are set up correctly to send league updates in this channel."
            : "❌ **WARNING:** The bot does NOT have permissions to send messages in this channel and you will not be able to receive league updates." +
              "\nPlease give the bot the **Send Messages** permission in this channel to receive league updates (Note: you won't need to run this command again).";

        var messageText = $"Channel configured for League {leagueLinkWithName}.\n{permissionToSendMessagesText}";

        await FollowupAsync(embed: _discordFormatter.BuildRegularEmbedWithUserFooter(
            "Channel League Configuration Saved",
            messageText,
            Context.User,
            null,
            leagueUrlBuilder.GetOnlyUrl()));
    }
}
