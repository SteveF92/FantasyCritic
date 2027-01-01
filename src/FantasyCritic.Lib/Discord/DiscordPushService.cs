using Discord;
using Discord.WebSocket;
using DiscordDotNetUtilities;
using DiscordDotNetUtilities.Interfaces;
using FantasyCritic.Lib.Configuration;
using FantasyCritic.Lib.DependencyInjection;
using FantasyCritic.Lib.Discord.Models;
using FantasyCritic.Lib.Discord.UrlBuilders;
using FantasyCritic.Lib.Discord.Utilities;
using FantasyCritic.Lib.Domain.Combinations;
using FantasyCritic.Lib.Domain.Conferences;
using FantasyCritic.Lib.Domain.Draft;
using FantasyCritic.Lib.Domain.LeagueActions;
using FantasyCritic.Lib.Domain.Requests;
using FantasyCritic.Lib.Domain.Trades;
using FantasyCritic.Lib.Extensions;
using FantasyCritic.Lib.Identity;
using FantasyCritic.Lib.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Serilog.Events;

namespace FantasyCritic.Lib.Discord;

public class DiscordPushService
{
    private static readonly ILogger Logger = Log.ForContext<DiscordPushService>();

    private const int MaxAttempts = 4;
    private const int MaxMessageLength = 2000;
    private readonly string _botToken;
    private readonly IClock _clock;
    private readonly IServiceProvider _serviceProvider;
    private readonly IDiscordFormatter _discordFormatter;
    private readonly DiscordSocketClient _client;
    private bool _botIsReady;
    private readonly bool _enabled;
    private readonly string _baseAddress;

    public DiscordPushService(
        FantasyCriticDiscordConfiguration configuration,
        IClock clock,
        IServiceProvider serviceProvider,
        IDiscordFormatter discordFormatter)
    {
        _enabled = !string.IsNullOrEmpty(configuration.BotToken) && !MissingConfiguration.IsPlaceholder(configuration.BotToken);
        _botToken = configuration.BotToken;
        _baseAddress = configuration.BaseAddress;
        _clock = clock;
        _serviceProvider = serviceProvider;
        _discordFormatter = discordFormatter;
        DiscordSocketConfig socketConfig = new()
        {
            GatewayIntents = GatewayIntents.AllUnprivileged
        };
        _client = new DiscordSocketClient(socketConfig);
        _botIsReady = false;
    }

    private async Task<bool> StartBot()
    {
        if (!_enabled)
        {
            return false;
        }

        if (_botIsReady)
        {
            return true;
        }
        _client.Ready += Client_Ready;
        _client.Log += LogMessage;

        await _client.LoginAsync(TokenType.Bot, _botToken);
        await _client.StartAsync();

        var attempts = 0;
        while (!_botIsReady)
        {
            if (attempts > MaxAttempts)
            {
                break;
            }

            await Task.Delay(1000);
            attempts++;
        }

        if (_botIsReady)
        {
            return true;
        }
        Log.Warning("Discord bot is not ready, cannot send message.");
        return false;
    }

    public async Task<MasterGameUpdatesSendResult> SendPendingMasterGameUpdates()
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return MasterGameUpdatesSendResult.BotUnavailable;
        }

        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var masterGameRepo = scope.ServiceProvider.GetRequiredService<IMasterGameRepo>();

        var pendingUpdates = await masterGameRepo.GetPendingMasterGameUpdates();
        var result = new MasterGameUpdatesSendResult(true, pendingUpdates.NewGames.Count, pendingUpdates.ScoreUpdates.Count, pendingUpdates.Edits.Count);
        if (pendingUpdates.MasterGameUpdateIDs.Count == 0)
        {
            return result;
        }

        var sentCounts = await PostMasterGameUpdates(pendingUpdates.NewGames, pendingUpdates.ScoreUpdates, pendingUpdates.Edits);
        await masterGameRepo.MarkMasterGameUpdatesSent(sentCounts);
        Logger.Information("Sent pending updates: {NewGameCount} new games, {ScoreUpdateCount} score updates and {EditCount} edits, of which {PostedUpdateCount} reached at least one channel.",
            result.NewGames, result.ScoreUpdates, result.Edits, sentCounts.Values.Count(x => x > 0));
        return result;
    }

    public async Task SendMasterGameUpdatesImmediately(IReadOnlyList<NewMasterGameMessage> newMasterGameMessages,
        IReadOnlyList<GameCriticScoreUpdateMessage> gameCriticScoreUpdateMessages, IReadOnlyList<MasterGameEditMessage> masterGameEditMessages)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return;
        }

        await PostMasterGameUpdates(newMasterGameMessages, gameCriticScoreUpdateMessages, masterGameEditMessages);
    }

    private async Task<IReadOnlyDictionary<Guid, int>> PostMasterGameUpdates(IReadOnlyList<NewMasterGameMessage> newMasterGameMessages,
        IReadOnlyList<GameCriticScoreUpdateMessage> gameCriticScoreUpdateMessages, IReadOnlyList<MasterGameEditMessage> masterGameEditMessages)
    {
        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var fantasyCriticRepo = scope.ServiceProvider.GetRequiredService<IFantasyCriticRepo>();
        var discordRepo = scope.ServiceProvider.GetRequiredService<IDiscordRepo>();

        Logger.Information($"Sending master game updates. {newMasterGameMessages.Count} New MasterGames | {gameCriticScoreUpdateMessages.Count} Score Updates | {masterGameEditMessages.Count} Edits");
        foreach (var scoreUpdate in gameCriticScoreUpdateMessages)
        {
            Logger.Information($"Score Update: {scoreUpdate.Game.GameName} - {scoreUpdate.OldCriticScore} -> {scoreUpdate.NewCriticScore}");
        }

        var allChannels = await GetAllCombinedChannels(discordRepo, fantasyCriticRepo);
        var preparedMessages = new List<PreparedDiscordMessage>();
        var sentCounts = newMasterGameMessages.Select(x => x.MasterGameUpdateID)
            .Concat(gameCriticScoreUpdateMessages.Select(x => x.MasterGameUpdateID))
            .Concat(masterGameEditMessages.Select(x => x.MasterGameUpdateID))
            .ToDictionary(x => x, _ => 0);

        var today = _clock.GetToday();
        foreach (var combinedChannel in allChannels)
        {
            var guild = _client.GetGuild(combinedChannel.GuildID);
            var channel = guild?.GetChannel(combinedChannel.ChannelID);
            if (channel is not SocketTextChannel textChannel)
            {
                continue;
            }

            var newMasterGamesToSend = newMasterGameMessages
                .Where(x => combinedChannel.GetRelevanceHandler().NewGameIsRelevant(x.MasterGame, today))
                .ToList();
            var scoreUpdatesToSend = gameCriticScoreUpdateMessages
                .Where(x => combinedChannel.GetRelevanceHandler().ScoredGameIsRelevant(x.Game, x.OldCriticScore, x.NewCriticScore, today))
                .ToList();
            var editsToSend = masterGameEditMessages
                .Where(x => combinedChannel.GetRelevanceHandler().ExistingGameIsRelevant(x.ExistingGame, x.PreviousReleaseStatus, today))
                .ToList();

            if (!newMasterGamesToSend.Any() && !scoreUpdatesToSend.Any() && !editsToSend.Any())
            {
                continue;
            }

            var gameUpdateMessages = new Dictionary<MasterGame, List<string>>();
            List<Guid> postedUpdateIDs = [];

            //master games
            foreach (var newMasterGameMessage in newMasterGamesToSend)
            {
                if (!gameUpdateMessages.ContainsKey(newMasterGameMessage.MasterGame))
                {
                    gameUpdateMessages.Add(newMasterGameMessage.MasterGame, []);
                }
                gameUpdateMessages[newMasterGameMessage.MasterGame].Add("Just added!");
                postedUpdateIDs.Add(newMasterGameMessage.MasterGameUpdateID);
                var tagNames = newMasterGameMessage.MasterGame.Tags.Select(t => t.ReadableName);
                gameUpdateMessages[newMasterGameMessage.MasterGame].Add($"Tags: {string.Join(", ", tagNames)}");
                gameUpdateMessages[newMasterGameMessage.MasterGame].Add($"Release Date: {newMasterGameMessage.MasterGame.GetReleaseDateString()}");
                if (!string.IsNullOrEmpty(newMasterGameMessage.MasterGame.Notes))
                {
                    gameUpdateMessages[newMasterGameMessage.MasterGame].Add($"Note: {newMasterGameMessage.MasterGame.Notes}");
                }
            }

            //score updates
            var scoreUpdateLookup = scoreUpdatesToSend.ToLookup(x => x.Game);
            var editsLookup = editsToSend.ToLookup(x => x.EditedGame);
            var existingGames = scoreUpdatesToSend.Select(x => x.Game).Concat(editsToSend.Select(x => x.EditedGame)).Distinct().ToList();
            foreach (var existingGame in existingGames)
            {
                var changeMessages = new List<string>();
                var scoreUpdate = scoreUpdateLookup[existingGame].LastOrDefault();
                if (scoreUpdate is not null && (scoreUpdate.NewCriticScore is not null || scoreUpdate.OldCriticScore is not null))
                {
                    var newCriticScoreRounded = scoreUpdate.NewCriticScore != null ? (decimal?)Math.Round(scoreUpdate.NewCriticScore.Value, 1) : null;
                    var oldCriticScoreRounded = scoreUpdate.OldCriticScore != null ? (decimal?)Math.Round(scoreUpdate.OldCriticScore.Value, 1) : null;

                    if (scoreUpdate.NewCriticScore == null)
                    {
                        changeMessages.Add("Score has been removed.");
                    }
                    else if (scoreUpdate.OldCriticScore == null)
                    {
                        changeMessages.Add($"Now has a score of **{newCriticScoreRounded}**");
                    }
                    else
                    {
                        var scoreDiff = scoreUpdate.NewCriticScore.Value - scoreUpdate.OldCriticScore.Value;
                        if (scoreDiff != 0 && Math.Abs(scoreDiff) >= 1)
                        {
                            var direction = scoreDiff > 0 ? "UP" : "DOWN";
                            changeMessages.Add($"Score has gone **{direction}** from **{oldCriticScoreRounded}** to **{newCriticScoreRounded}**");
                        }
                    }
                }

                //Only the score line can be in changeMessages yet, so this is whether the score update showed anything.
                if (scoreUpdate is not null && changeMessages.Any())
                {
                    postedUpdateIDs.Add(scoreUpdate.MasterGameUpdateID);
                }

                var gameEdits = editsLookup[existingGame].ToList();
                if (gameEdits.Any())
                {
                    changeMessages.AddRange(gameEdits.SelectMany(x => x.Changes));
                    postedUpdateIDs.AddRange(gameEdits.Select(x => x.MasterGameUpdateID));
                }

                if (changeMessages.Any())
                {
                    if (!gameUpdateMessages.ContainsKey(existingGame))
                    {
                        gameUpdateMessages.Add(existingGame, []);
                    }
                    foreach (var changeMessage in changeMessages)
                    {
                        gameUpdateMessages[existingGame].Add(changeMessage);
                    }
                }
            }

            var allPublisherInActiveYears = new List<Publisher>();
            if (combinedChannel.ActiveLeagueYears is not null)
            {
                allPublisherInActiveYears = combinedChannel.ActiveLeagueYears.SelectMany(x => x.Publishers).ToList();
            }

            var messagesToSend = gameUpdateMessages
                .Select(gameUpdateMessage =>
                {
                    string publisherOfGameNoteFinalString = "";
                    if (combinedChannel.ActiveLeagueYears is not null)
                    {
                        var publisherOfGameNote = GetPublisherOfGameNote(allPublisherInActiveYears, gameUpdateMessage.Key, today);
                        publisherOfGameNoteFinalString = $" [{publisherOfGameNote}]";
                    }

                    var gameUrl = new GameUrlBuilder(_baseAddress, gameUpdateMessage.Key.MasterGameID).BuildUrl(gameUpdateMessage.Key.GameName, true);
                    var gameAndPublisherMessage = $"**{gameUrl}**{publisherOfGameNoteFinalString}";

                    return $"{gameAndPublisherMessage}\n{string.Join("\n", gameUpdateMessage.Value.Select(c => $"> {c}"))}";
                }).ToList();

            if (!messagesToSend.Any())
            {
                continue;
            }

            foreach (var postedUpdateID in postedUpdateIDs)
            {
                sentCounts[postedUpdateID]++;
            }

            Logger.Information("Building a master game update with {gameUpdatesPerChannel} messages.", messagesToSend.Count);
            var messagesToActuallySend = new MessageListBuilder(messagesToSend, MaxMessageLength)
                .WithDivider("\n")
                .Build();

            preparedMessages.AddRange(messagesToActuallySend.Select(message => new PreparedDiscordMessage(textChannel, message)));
        }

        Logger.Information("Pushing out {gameUpdateChannels} game updates to channels.", preparedMessages.Count);
        var failedMessageCount = await DiscordRateLimitUtilities.RateLimitMessages(preparedMessages, MessageFlags.SuppressEmbeds);
        if (failedMessageCount > 0)
        {
            Logger.Warning("{FailedMessageCount} of {MessageCount} master game update messages failed to post; their updates still count as sent.", failedMessageCount, preparedMessages.Count);
        }

        return sentCounts;
    }

    private static string GetPublisherOfGameNote(IReadOnlyList<Publisher> allPublisherInActiveYears, MasterGame masterGame, LocalDate currentDate)
    {
        var standardPickPublisher = allPublisherInActiveYears.FirstOrDefault(x =>
            x.PublisherGames.Any(y => !y.CounterPick && y.MasterGame is not null &&
                                      y.MasterGame.MasterGame.Equals(masterGame)));

        var counterPickPublisher = allPublisherInActiveYears.FirstOrDefault(x =>
            x.PublisherGames.Any(y => y.CounterPick && y.MasterGame is not null &&
                                      y.MasterGame.MasterGame.Equals(masterGame)));

        if (standardPickPublisher is null && counterPickPublisher is null)
        {
            if (!masterGame.IsReleased(currentDate) && !masterGame.CriticScore.HasValue)
            {
                return "Available";
            }

            return "Unpublished";
        }

        if (standardPickPublisher is not null && counterPickPublisher is not null)
        {
            return $"Picked by **{standardPickPublisher.GetPublisherAndUserDisplayName()}**, Counter Picked by **{counterPickPublisher.GetPublisherAndUserDisplayName()}**";
        }

        if (standardPickPublisher is not null)
        {
            return $"Picked by **{standardPickPublisher.GetPublisherAndUserDisplayName()}**";
        }

        //Must be just counter pick
        return $"**Counter Picked** by **{counterPickPublisher!.GetPublisherAndUserDisplayName()}**";
    }

    public async Task SendGameReleaseUpdates(IReadOnlyList<MasterGameYear> masterGamesReleasingToday)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return;
        }

        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var fantasyCriticRepo = scope.ServiceProvider.GetRequiredService<IFantasyCriticRepo>();
        var discordRepo = scope.ServiceProvider.GetRequiredService<IDiscordRepo>();

        var allChannels = await GetAllCombinedChannels(discordRepo, fantasyCriticRepo);
        var preparedMessages = new List<PreparedDiscordMessage>();
        foreach (var combinedChannel in allChannels)
        {
            var guild = _client.GetGuild(combinedChannel.GuildID);
            var channel = guild?.GetChannel(combinedChannel.ChannelID);
            if (channel is not SocketTextChannel textChannel)
            {
                continue;
            }

            var today = _clock.GetToday();
            IReadOnlyList<MasterGameYear> relevantGamesForLeague = masterGamesReleasingToday
                .Where(x => combinedChannel.GetRelevanceHandler().JustReleasedGameIsRelevant(x.MasterGame, today))
                .ToList();
            if (!relevantGamesForLeague.Any())
            {
                continue;
            }

            var allPublishers = combinedChannel.ActiveLeagueYears?.SelectMany(x => x.Publishers).ToList();

            var releaseMessages = relevantGamesForLeague.Select(x =>
            {
                var gameUrl = new GameUrlBuilder(_baseAddress, x.MasterGame.MasterGameID).BuildUrl(x.MasterGame.GameName, true);
                var publisherNote = allPublishers is not null
                    ? $" [{GetPublisherOfGameNote(allPublishers, x.MasterGame, today)}]"
                    : "";
                return $"**{gameUrl}** has released!{publisherNote}";
            });
            var releaseMessage = string.Join("\n", releaseMessages);
            preparedMessages.Add(new PreparedDiscordMessage(textChannel, releaseMessage));
        }

        await DiscordRateLimitUtilities.RateLimitMessages(preparedMessages);
    }

    public async Task SendYearOpenForPlayMessage(SupportedYear supportedYear)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return;
        }

        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var fantasyCriticRepo = scope.ServiceProvider.GetRequiredService<IFantasyCriticRepo>();
        var discordRepo = scope.ServiceProvider.GetRequiredService<IDiscordRepo>();

        var allChannels = await GetAllCombinedChannels(discordRepo, fantasyCriticRepo);
        var preparedMessages = new List<PreparedDiscordMessage>();
        foreach (var combinedChannel in allChannels)
        {
            var guild = _client.GetGuild(combinedChannel.GuildID);
            var channel = guild?.GetChannel(combinedChannel.ChannelID);
            if (channel is not SocketTextChannel textChannel)
            {
                continue;
            }

            preparedMessages.Add(new PreparedDiscordMessage(textChannel, $"{supportedYear.Year} leagues are now open for drafting!"));
        }

        await DiscordRateLimitUtilities.RateLimitMessages(preparedMessages);
    }

    public async Task SendLeagueActionMessage(LeagueAction action)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return;
        }

        var leagueId = action.Publisher.LeagueYearKey.LeagueID;

        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var discordRepo = scope.ServiceProvider.GetRequiredService<IDiscordRepo>();

        var leagueChannels = await GetDiscordChannelsForLeague(leagueId);

        var preparedMessages = new List<PreparedDiscordMessage>();
        string? leagueText = null;
        foreach (var leagueChannel in leagueChannels)
        {
            var guild = _client.GetGuild(leagueChannel.GuildID);
            SocketTextChannel? channel = guild?.GetTextChannel(leagueChannel.ChannelID);
            if (channel is null)
            {
                continue;
            }

            leagueText ??= await GetLeagueText(action.Publisher.LeagueYearKey, true, "League: ");
            preparedMessages.Add(new PreparedDiscordMessage(channel, $"{leagueText}**{action.Publisher.GetPublisherAndUserDisplayName()}** {action.Description} (on {action.Timestamp.ToEasternDate()})"));
        }

        await DiscordRateLimitUtilities.RateLimitMessages(preparedMessages);
    }

    private async Task<string> GetLeagueText(LeagueYearKey leagueYearKey, bool endWithNewLine, string? leagueTextPrefix = "")
    {
        var leagueName = await GetLeagueYearDisplayName(leagueYearKey);
        if (leagueName is null)
        {
            return "";
        }

        var leagueText = $"{leagueTextPrefix ?? ""}**{leagueName}**{(endWithNewLine ? "\n" : "")}";
        return leagueText;
    }

    public async Task SendLeagueActionMessage(LeagueManagerAction action)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return;
        }

        var leagueId = action.LeagueYearKey.LeagueID;

        var leagueChannels = await GetDiscordChannelsForLeague(leagueId);

        var preparedMessages = new List<PreparedDiscordMessage>();
        string? leagueText = null;
        foreach (var leagueChannel in leagueChannels)
        {
            var guild = _client.GetGuild(leagueChannel.GuildID);
            SocketTextChannel? channel = guild?.GetTextChannel(leagueChannel.ChannelID);
            if (channel is null)
            {
                continue;
            }

            leagueText ??= await GetLeagueText(action.LeagueYearKey, true, "League: ");
            preparedMessages.Add(new PreparedDiscordMessage(channel, $"## {action.ActionType}\n{leagueText}{action.Description}\n_(on {action.Timestamp.ToEasternDate()})_"));
        }

        await DiscordRateLimitUtilities.RateLimitMessages(preparedMessages);
    }

    public async Task SendSuperDropUsedMessage(PublisherGame publisherGame, LeagueYear leagueYear, Publisher publisher)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return;
        }

        var leagueId = leagueYear.League.LeagueID;

        var leagueChannels = await GetDiscordChannelsForLeague(leagueId);

        var preparedMessages = new List<PreparedDiscordMessage>();
        foreach (var leagueChannel in leagueChannels)
        {
            var guild = _client.GetGuild(leagueChannel.GuildID);
            SocketTextChannel? channel = guild?.GetTextChannel(leagueChannel.ChannelID);
            if (channel is null)
            {
                continue;
            }

            preparedMessages.Add(new PreparedDiscordMessage(channel, $"## Super Drop Used\nLeague: **{leagueYear.DisplayName}**\n**{publisher.GetPublisherAndUserDisplayName()}** used a Super Drop to drop **{publisherGame.GameName}**."));
        }

        await DiscordRateLimitUtilities.RateLimitMessages(preparedMessages);
    }

    public async Task SendLeagueYearScoreUpdateMessage(LeagueYearScoreChanges scoreChanges)
    {
        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var discordRepo = scope.ServiceProvider.GetRequiredService<IDiscordRepo>();

        var leagueChannels = await GetDiscordChannelsForLeague(scoreChanges.LeagueYear.League.LeagueID);

        IReadOnlyList<MinimalConferenceChannel> conferenceChannels = new List<MinimalConferenceChannel>();
        if (scoreChanges.LeagueYear.League.ConferenceID != null)
        {
            conferenceChannels = await discordRepo.GetConferenceChannels(scoreChanges.LeagueYear.League.ConferenceID.Value);
        }
        await SendLeagueYearScoreUpdateMessage(scoreChanges, leagueChannels, conferenceChannels);
    }

    public async Task SendLeagueYearScoreUpdateMessage(LeagueYearScoreChanges scoreChanges,
        IEnumerable<IDiscordChannel> leagueChannels, IReadOnlyList<MinimalConferenceChannel> conferenceChannels)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return;
        }

        var changeList = scoreChanges.GetScoreChanges();
        if (!changeList.AnyChanges)
        {
            return;
        }

        var channels = GetSocketTextChannels(leagueChannels);
        if (!channels.Any())
        {
            return;
        }

        var embedFieldBuilders = new List<EmbedFieldBuilder>();
        foreach (var change in changeList.Changes.Where(c => c.RankChanged || c.ScoreChanged))
        {
            var changeText = "";
            if (change.ScoreChanged)
            {
                changeText = $"> Score has gone **{change.Direction}** from **{change.RoundedOldScore}** to **{change.RoundedNewScore}**";
            }
            if (change.RankChanged)
            {
                changeText += $"\n> Moved from **{change.FormattedOldRank}** place to **{change.FormattedNewRank}** place";
            }

            if (!string.IsNullOrEmpty(changeText))
            {
                embedFieldBuilders.Add(new EmbedFieldBuilder
                {
                    Name = change.Publisher.GetPublisherAndUserDisplayName(),
                    Value = changeText,
                    IsInline = false
                });
            }
        }

        if (embedFieldBuilders.Any())
        {
            var leagueLink = new LeagueUrlBuilder(_baseAddress, scoreChanges.LeagueYear.League.LeagueID, scoreChanges.LeagueYear.Year).BuildUrl();
            var embeds = channels.Select(channel => new PreparedDiscordMessage(channel,
                Embed: _discordFormatter.BuildRegularEmbed(
                    "Publisher Score Updates",
                    $"League: **[{scoreChanges.LeagueYear.DisplayName}]({leagueLink})**",
                    null,
                    embedFieldBuilders)));
            await DiscordRateLimitUtilities.RateLimitMessages(embeds);
        }
    }

    public async Task SendPublisherNameUpdateMessage(Publisher publisher, string oldPublisherName, string newPublisherName)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return;
        }

        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var discordRepo = scope.ServiceProvider.GetRequiredService<IDiscordRepo>();

        var channels = await GetSocketChannelsForLeague(publisher.LeagueYearKey.LeagueID);
        if (!channels.Any())
        {
            return;
        }

        var leagueText = await GetLeagueText(publisher.LeagueYearKey, true, "League: ");
        var messageToSend = $"## Publisher Update\n{leagueText}Publisher **{oldPublisherName}** ({publisher.GetUserName()}) is now known as **{newPublisherName}**";

        var preparedMessages = channels.Select(channel => new PreparedDiscordMessage(channel, messageToSend));
        await DiscordRateLimitUtilities.RateLimitMessages(preparedMessages);
    }

    public async Task SendPublisherEditMessage(EditPublisherRequest editPublisherRequest)
    {
        var actionString = editPublisherRequest.GetActionString();
        actionString = actionString.Replace("• ", "\n• ");
        var messageToSend = $"Publisher: **{editPublisherRequest.Publisher.GetPublisherAndUserDisplayName()}**\nAction: Publisher edited by League Manager: {actionString}";

        await SendLeagueManagerActionMessage(editPublisherRequest.Publisher.LeagueYearKey, messageToSend);
    }

    private async Task SendLeagueManagerActionMessage(LeagueYearKey leagueYearKey, string message)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return;
        }

        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var discordRepo = scope.ServiceProvider.GetRequiredService<IDiscordRepo>();

        var channels = await GetSocketChannelsForLeague(leagueYearKey.LeagueID);
        if (!channels.Any())
        {
            return;
        }

        var leagueText = await GetLeagueText(leagueYearKey, true, "League: ");
        var leagueManagerActionMessage = $"## League Manager Action\n{leagueText}{message}";

        var preparedMessages = channels.Select(channel => new PreparedDiscordMessage(channel, leagueManagerActionMessage));
        await DiscordRateLimitUtilities.RateLimitMessages(preparedMessages);
    }

    private async Task<string?> GetLeagueYearDisplayName(LeagueYearKey key)
    {
        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var fantasyCriticRepo = scope.ServiceProvider.GetRequiredService<IFantasyCriticRepo>();

        return await fantasyCriticRepo.GetLeagueYearDisplayName(key);
    }

    public async Task SendLeagueManagerManualPublisherGameMessage(Publisher publisher, string gameName, bool isAdd, bool isCounterPick)
    {
        var messageToSend = $"Publisher: **{publisher.GetPublisherAndUserDisplayName()}**\nAction: Game **{gameName}{(isCounterPick ? " (Counter Pick)" : "")}** has been manually **{(isAdd ? "ADDED" : "REMOVED")}** by the League Manager.";
        await SendLeagueManagerActionMessage(publisher.LeagueYearKey, messageToSend);
    }

    public async Task SendNewPublisherMessage(Publisher publisher)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return;
        }

        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var discordRepo = scope.ServiceProvider.GetRequiredService<IDiscordRepo>();

        var channels = await GetSocketChannelsForLeague(publisher.LeagueYearKey.LeagueID);
        if (!channels.Any())
        {
            return;
        }

        var leagueText = await GetLeagueText(publisher.LeagueYearKey, true, "League: ");
        var messageToSend = $"## Publisher Joined\n{leagueText}Publisher **{publisher.GetPublisherAndUserDisplayName()}** has joined the league!";

        var preparedMessages = channels.Select(channel => new PreparedDiscordMessage(channel, messageToSend));
        await DiscordRateLimitUtilities.RateLimitMessages(preparedMessages);
    }

    public async Task SendPublicBiddingSummary(IEnumerable<LeagueYearPublicBiddingSet> publicBiddingSets)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return;
        }

        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var discordRepo = scope.ServiceProvider.GetRequiredService<IDiscordRepo>();

        var channelLookup = await GetAllChannelsAsLookup(discordRepo);

        var preparedMessages = new List<PreparedDiscordMessage>();
        foreach (var publicBiddingSet in publicBiddingSets)
        {
            var leagueChannels = channelLookup[publicBiddingSet.LeagueYear.League.LeagueID].ToList();
            if (leagueChannels.Count == 0)
            {
                continue;
            }

            var leagueLink = new LeagueUrlBuilder(_baseAddress, publicBiddingSet.LeagueYear.League.LeagueID, publicBiddingSet.LeagueYear.Year).BuildUrl();
            var bidProcessingDate = _clock.GetNextBidTime().ToEasternDate();
            var header = $"Public Bids (Week ending {bidProcessingDate:MMMM dd, yyyy})";

            string finalMessage;

            var anyBids = publicBiddingSet.MasterGames.Any() || publicBiddingSet.AnyHiddenCounterPickBids;
            if (publicBiddingSet.MasterGames.Any())
            {
                var gameMessages = publicBiddingSet.MasterGames.Select(DiscordSharedMessageUtilities.BuildPublicBidGameMessage).ToList();
                finalMessage = string.Join("\n", gameMessages);
                if (publicBiddingSet.AnyHiddenCounterPickBids)
                {
                    finalMessage += $"\n{DiscordSharedMessageUtilities.HiddenCounterPickMessage}";
                }
            }
            else
            {
                if (publicBiddingSet.AnyHiddenCounterPickBids)
                {
                    finalMessage = "There were no standard bids this week, however, at least one game is being counter picked. Which game or games it is remains hidden until bids process.";
                }
                else
                {
                    finalMessage = "There were no bids this week.";
                }
            }

            if (finalMessage.Length > 4096)
            {
                Logger.Warning("Too many public bids for league: {leagueId}", publicBiddingSet.LeagueYear.League.LeagueID);
                finalMessage = "There are too many bids to list in a Discord Message.";
            }

            foreach (var leagueChannel in leagueChannels)
            {
                var guild = _client.GetGuild(leagueChannel.GuildID);
                var channel = guild?.GetTextChannel(leagueChannel.ChannelID);
                if (channel is null)
                {
                    continue;
                }

                SocketRole? roleToMention = null;
                if (anyBids && leagueChannel.BidAlertRoleID != null)
                {
                    roleToMention = channel.Guild.Roles.FirstOrDefault(r => r.Id == leagueChannel.BidAlertRoleID);
                }

                var embed = _discordFormatter.BuildRegularEmbed(header, finalMessage, url: leagueLink);
                preparedMessages.Add(new PreparedDiscordMessage(channel, roleToMention?.Mention ?? "", embed));
            }
        }

        var failedMessageCount = await DiscordRateLimitUtilities.RateLimitMessages(preparedMessages);
        if (failedMessageCount > 0)
        {
            Logger.Warning("{FailedMessageCount} of {MessageCount} public bidding messages failed to post.", failedMessageCount, preparedMessages.Count);
        }
    }

    public async Task SendReleasingThisWeekUpdate(IReadOnlyList<MasterGameYear> masterGameYears, int year)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return;
        }

        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var discordRepo = scope.ServiceProvider.GetRequiredService<IDiscordRepo>();
        var fantasyCriticRepo = scope.ServiceProvider.GetRequiredService<IFantasyCriticRepo>();

        var leagueYears = await fantasyCriticRepo.GetLeagueYears(year);

        var channelLookup = await GetAllChannelsAsLookup(discordRepo);

        var preparedMessages = new List<PreparedDiscordMessage>();
        foreach (var leagueYear in leagueYears)
        {
            var leagueChannels = channelLookup[leagueYear.League.LeagueID].ToList();
            leagueChannels = leagueChannels.Where(l => l.SendWeeklyReleasesMessage == true).ToList();
            if (leagueChannels.Count == 0)
            {
                continue;
            }

            var leagueLink = new LeagueUrlBuilder(_baseAddress, leagueYear.League.LeagueID, year).BuildUrl();
            var header = "Games Releasing This Week";

            var gamesInLeague = masterGameYears
                .Where(m => leagueYear.Publishers.Any(p => p.PublisherGames.ContainsGame(m.MasterGame)))
                .Select(m => new MatchedGameDisplay(m)
                {
                    PublisherWhoPicked = leagueYear.FindPublisherWithGame(m, false),
                    PublisherWhoCounterPicked = leagueYear.FindPublisherWithGame(m, true),
                    LeagueYear = leagueYear
                })
                .Where(p => p.GameFound.MasterGame.ReleaseDate != null)
                .OrderBy(g => g.GameFound.MasterGame.ReleaseDate)
                .ToList();

            if (gamesInLeague.Count == 0)
            {
                continue;
            }

            var finalMessage = DiscordSharedMessageUtilities.BuildDateGroupedGameMessages(gamesInLeague, _baseAddress);

            if (finalMessage.Length > 4096)
            {
                Logger.Warning("Too many games releasing this week for league: {leagueId}", leagueYear.League.LeagueID);
                finalMessage = "There are too many games to list in a Discord Message.";
            }

            foreach (var leagueChannel in leagueChannels)
            {
                var guild = _client.GetGuild(leagueChannel.GuildID);
                var channel = guild?.GetTextChannel(leagueChannel.ChannelID);
                if (channel is null)
                {
                    continue;
                }

                var embed = _discordFormatter.BuildRegularEmbed(header, finalMessage, url: leagueLink);
                preparedMessages.Add(new PreparedDiscordMessage(channel, "", embed));
            }
        }

        await DiscordRateLimitUtilities.RateLimitMessages(preparedMessages);
    }

    public async Task SendActionProcessingSummary(IReadOnlyList<LeagueActionProcessingSet> leagueActionSets)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return;
        }

        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var discordRepo = scope.ServiceProvider.GetRequiredService<IDiscordRepo>();

        var channelLookup = await GetAllChannelsAsLookup(discordRepo);

        var dropMessages = new List<PreparedDiscordMessage>();
        foreach (var leagueAction in leagueActionSets)
        {
            var leagueChannels = channelLookup[leagueAction.LeagueYear.League.LeagueID].ToList();
            if (!leagueChannels.Any())
            {
                continue;
            }

            dropMessages.AddRange(GetAllDropMessages(leagueAction, leagueChannels));
        }

        await DiscordRateLimitUtilities.RateLimitMessages(dropMessages);

        var bidMessages = new List<PreparedDiscordMessage>();
        foreach (var leagueAction in leagueActionSets)
        {
            var leagueChannels = channelLookup[leagueAction.LeagueYear.League.LeagueID].ToList();
            if (!leagueChannels.Any())
            {
                continue;
            }

            bidMessages.AddRange(GetAllBidMessages(leagueAction, leagueChannels));
        }

        await DiscordRateLimitUtilities.RateLimitMessages(bidMessages);
    }

    private async Task<ILookup<Guid, MinimalLeagueChannel>> GetAllChannelsAsLookup(IDiscordRepo discordRepo)
    {
        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var conferenceRepo = scope.ServiceProvider.GetRequiredService<IConferenceRepo>();

        var allLeagueChannels = await discordRepo.GetAllLeagueChannels();
        var allConferenceChannels = await discordRepo.GetAllConferenceChannels();

        var allChannels = new List<MinimalLeagueChannel>();
        allChannels.AddRange(allLeagueChannels);

        var conferenceChannelsWithLeagueNews = allConferenceChannels.Where(c => c.SendLeagueNews).ToList();
        foreach (var conferenceChannel in conferenceChannelsWithLeagueNews)
        {
            var conference = await conferenceRepo.GetConference(conferenceChannel.ConferenceID);
            if (conference == null)
            {
                continue;
            }

            foreach (var leagueID in conference.LeaguesInConference)
            {
                if (!allChannels.Any(c => c.LeagueID == leagueID && c.ChannelID == conferenceChannel.ChannelID))
                {
                    //making a fake league channel since it won't apply otherwise, this will have to change if this ever applies to game news
                    allChannels.Add(new MinimalLeagueChannel(leagueID,
                        conferenceChannel.GuildID,
                        conferenceChannel.ChannelID,
                        false,
                        false,
                        false,
                        NotableMissSetting.None,
                        null,
                        null,
                        null,
                        false));
                }
            }
        }

        var channelLookup = allChannels.ToLookup(c => c.LeagueID);
        return channelLookup;
    }

    private IReadOnlyList<PreparedDiscordMessage> GetAllBidMessages(LeagueActionProcessingSet leagueAction, IEnumerable<MinimalLeagueChannel> leagueChannels)
    {
        var bidMessages = new List<string>();
        var leagueActionDictionaryByGame = new Dictionary<string, List<PickupBid>>();

        foreach (var leagueActionBid in leagueAction.Bids)
        {
            if (leagueActionDictionaryByGame.ContainsKey(leagueActionBid.MasterGame.GameName))
            {
                leagueActionDictionaryByGame[leagueActionBid.MasterGame.GameName].Add(leagueActionBid);
            }
            else
            {
                leagueActionDictionaryByGame.Add(leagueActionBid.MasterGame.GameName, [leagueActionBid]);
            }
        }

        foreach (var bidGameAction in leagueActionDictionaryByGame)
        {
            var messageToAdd = $"**{bidGameAction.Key}**\n";
            var orderedBids = bidGameAction.Value.OrderByDescending(x => x.Successful!.Value).ThenByDescending(x => x.BidAmount).ToList();
            foreach (var bid in orderedBids)
            {
                messageToAdd += $"{DiscordSharedMessageUtilities.BuildBidResultMessage(bid)}\n";
            }

            bidMessages.Add($"{messageToAdd}");
        }

        if (!bidMessages.Any())
        {
            return new List<PreparedDiscordMessage>();
        }

        var messageListToSend = new MessageListBuilder(bidMessages, MaxMessageLength)
            .WithTitle($"Bids in {leagueAction.LeagueYear.DisplayName}", [TextStyleOption.Bold, TextStyleOption.Underline], "\n", 1)
            .WithDivider("\n")
            .Build();
        return GetAllMessagesForAllLeagueChannels(leagueChannels, messageListToSend, true);
    }

    private IReadOnlyList<PreparedDiscordMessage> GetAllDropMessages(LeagueActionProcessingSet leagueAction, IEnumerable<MinimalLeagueChannel> leagueChannels)
    {
        if (!leagueAction.Drops.Any())
        {
            return new List<PreparedDiscordMessage>();
        }

        var dropMessages = leagueAction.Drops.Select(DiscordSharedMessageUtilities.BuildDropResultMessage).ToList();
        var dropMessageListToSend = new MessageListBuilder(dropMessages, MaxMessageLength)
            .WithTitle($"Drops in {leagueAction.LeagueYear.DisplayName}", [TextStyleOption.Bold, TextStyleOption.Underline], "\n", 1)
            .WithDivider("\n")
            .Build();
        return GetAllMessagesForAllLeagueChannels(leagueChannels, dropMessageListToSend);
    }

    private IReadOnlyList<PreparedDiscordMessage> GetAllMessagesForAllLeagueChannels(IEnumerable<MinimalLeagueChannel> leagueChannels, IReadOnlyList<string> messageListToSend, bool mentionRole = false)
    {
        var preparedMessages = new List<PreparedDiscordMessage>();
        foreach (var leagueChannel in leagueChannels)
        {
            var guild = _client.GetGuild(leagueChannel.GuildID);
            var channel = guild?.GetTextChannel(leagueChannel.ChannelID);
            if (channel is null)
            {
                continue;
            }

            var roleToMention = mentionRole && leagueChannel.BidAlertRoleID != null
                ? channel.Guild.Roles.FirstOrDefault(r => r.Id == leagueChannel.BidAlertRoleID)
                : null;

            foreach (var messageToSend in messageListToSend)
            {
                preparedMessages.Add(new PreparedDiscordMessage(channel, $"{roleToMention?.Mention ?? ""}\n{messageToSend}"));
            }
        }

        return preparedMessages;
    }

    public async Task SendTradeMessage(Trade trade)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return;
        }

        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var userStore = scope.ServiceProvider.GetRequiredService<IFantasyCriticUserStore>();

        var channels = await GetSocketChannelsForLeague(trade.LeagueYear.League.LeagueID);
        if (!channels.Any())
        {
            return;
        }

        IUser? proposerDiscordUser = null;
        var proposerDiscordUserId = await GetDiscordUserIdForFantasyCriticUser(trade.Proposer.User?.ToMinimal(), userStore);
        if (proposerDiscordUserId != null)
        {
            proposerDiscordUser = await _client.GetUserAsync(proposerDiscordUserId.Value);
        }

        IUser? counterPartyDiscordUser = null;
        var counterPartyDiscordUserId = await GetDiscordUserIdForFantasyCriticUser(trade.CounterParty.User?.ToMinimal(), userStore);
        if (counterPartyDiscordUserId != null)
        {
            counterPartyDiscordUser = await _client.GetUserAsync(counterPartyDiscordUserId.Value);
        }

        var header = $"The following trade has been **{trade.Status.ReadableName.ToUpper()}**";

        var embedFieldBuilder = new EmbedFieldBuilder
        {
            Name = "Trade Details",
            Value = BuildTradeMessage(trade, trade.Status.Equals(TradeStatus.Proposed), proposerDiscordUser, counterPartyDiscordUser),
            IsInline = false
        };
        var embedFieldBuilders = new List<EmbedFieldBuilder>
        {
            embedFieldBuilder
        };

        var leagueUrl = new LeagueUrlBuilder(_baseAddress, trade.LeagueYear.League.LeagueID,
                trade.LeagueYear.Year)
            .BuildUrl();

        var embed = _discordFormatter.BuildRegularEmbed("Trade Update", header, null, embedFieldBuilders, leagueUrl);
        var preparedMessages = channels.Select(channel => new PreparedDiscordMessage(channel, Embed: embed));
        await DiscordRateLimitUtilities.RateLimitMessages(preparedMessages);
    }

    public async Task SendLeagueManagerAnnouncementMessage(LeagueYear leagueYear, string message)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return;
        }

        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var userStore = scope.ServiceProvider.GetRequiredService<IFantasyCriticUserStore>();

        var channels = await GetSocketChannelsForLeague(leagueYear.League.LeagueID);
        if (!channels.Any())
        {
            return;
        }

        IUser? user = null;
        var leagueManagerDiscordUser = await GetDiscordUserIdForFantasyCriticUser(leagueYear.League.LeagueManager, userStore);
        if (leagueManagerDiscordUser != null)
        {
            user = await _client.GetUserAsync(leagueManagerDiscordUser.Value);
        }

        var title = "New Message from the League Manager";
        var embed = user != null
            ? _discordFormatter.BuildRegularEmbedWithUserFooter(title, $"League: **{leagueYear.DisplayName}**\n{message}", user)
            : _discordFormatter.BuildRegularEmbed(title, message, new EmbedFooterBuilder
            {
                Text = "Error finding Discord user for League Manager."
            });

        var preparedMessages = channels.Select(channel => new PreparedDiscordMessage(channel, Embed: embed)).ToList();

        await DiscordRateLimitUtilities.RateLimitMessages(preparedMessages);
    }

    public async Task SendConferenceManagerAnnouncementMessage(ConferenceYear conferenceYear, string message)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return;
        }

        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var discordRepo = scope.ServiceProvider.GetRequiredService<IDiscordRepo>();
        var userStore = scope.ServiceProvider.GetRequiredService<IFantasyCriticUserStore>();

        var channels = await GetSocketChannelsForConference(conferenceYear.Conference.ConferenceID, discordRepo);
        if (!channels.Any())
        {
            return;
        }

        IUser? user = null;
        var leagueManagerDiscordUser = await GetDiscordUserIdForFantasyCriticUser(conferenceYear.Conference.ConferenceManager, userStore);
        if (leagueManagerDiscordUser != null)
        {
            user = await _client.GetUserAsync(leagueManagerDiscordUser.Value);
        }

        var title = "New Message from the League Manager";

        var messageTasks = channels.Select(channel => channel.TrySendMessageAsync(embed:
            user != null
                ? _discordFormatter.BuildRegularEmbedWithUserFooter(
                    title,
                    message,
                    user)
                : _discordFormatter.BuildRegularEmbed(
                    title,
                    message,
                    new EmbedFooterBuilder
                    {
                        Text = "Error finding Discord user for League Manager."
                    }
                )));
        await Task.WhenAll(messageTasks);
    }

    public async Task<FinalYearStandingsSendResult> SendFinalYearStandings(IReadOnlyList<LeagueYear> leagueYears, LocalDate dateToCheck)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return FinalYearStandingsSendResult.BotUnavailable;
        }

        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var fantasyCriticRepo = scope.ServiceProvider.GetRequiredService<IFantasyCriticRepo>();

        var systemWideValues = await fantasyCriticRepo.GetSystemWideValues();

        var preparedMessages = new List<PreparedDiscordMessage>();
        var leaguesMessaged = 0;
        foreach (var leagueYear in leagueYears)
        {
            var previousYearWinner = await fantasyCriticRepo.GetLeagueYearWinner(leagueYear.League.LeagueID, leagueYear.Year - 1);
            var leagueChannels = await GetDiscordChannelsForLeague(leagueYear.League.LeagueID);
            var publisherLines = DiscordSharedMessageUtilities.RankLeaguePublishers(leagueYear, previousYearWinner, systemWideValues, dateToCheck, true);
            if (publisherLines.Count == 0)
            {
                continue;
            }

            var publisherStrings = string.Join("\n", publisherLines);

            var leagueUrl = new LeagueUrlBuilder(_baseAddress, leagueYear.League.LeagueID,
                    leagueYear.Year)
                .BuildUrl();

            var messageCountBeforeLeague = preparedMessages.Count;
            foreach (var minimalLeagueChannel in leagueChannels)
            {
                var guild = _client.GetGuild(minimalLeagueChannel.GuildID);
                var channel = guild?.GetChannel(minimalLeagueChannel.ChannelID);
                if (channel is not SocketTextChannel textChannel)
                {
                    continue;
                }

                var embed = _discordFormatter.BuildRegularEmbed($"Final Standings for {leagueYear.DisplayName} ({leagueYear.Year})", publisherStrings, url: leagueUrl);
                preparedMessages.Add(new PreparedDiscordMessage(textChannel, Embed: embed));
            }

            if (preparedMessages.Count > messageCountBeforeLeague)
            {
                leaguesMessaged++;
            }
        }

        var failedMessageCount = await DiscordRateLimitUtilities.RateLimitMessages(preparedMessages);
        return new FinalYearStandingsSendResult(true, leaguesMessaged, preparedMessages.Count, failedMessageCount);
    }

    private static async Task<ulong?> GetDiscordUserIdForFantasyCriticUser(MinimalFantasyCriticUser? fantasyCriticUser, IFantasyCriticUserStore userStore)
    {
        if (fantasyCriticUser is null)
        {
            return null;
        }

        var fakedFullUser = new FantasyCriticUser()
        {
            Id = fantasyCriticUser.UserID
        };

        var externalLogins = await userStore.GetLoginsAsync(fakedFullUser, CancellationToken.None);
        var discordProviderKey = externalLogins.SingleOrDefault(x => x.LoginProvider == "Discord")?.ProviderKey;
        if (discordProviderKey is not null)
        {
            return ulong.TryParse(discordProviderKey, out var discordUserId)
                ? discordUserId
                : null;
        }
        return null;
    }

    private static string BuildTradeMessage(Trade trade, bool includeMessage, IUser? proposerDiscordUser = null, IUser? counterPartyDiscordUser = null)
    {
        var proposerName = $"**{trade.Proposer.GetPublisherAndUserDisplayName()}**";
        if (proposerDiscordUser != null)
        {
            proposerName += $" ({proposerDiscordUser.Mention})";
        }

        var counterPartyName = $"**{trade.CounterParty.GetPublisherAndUserDisplayName()}**";
        if (counterPartyDiscordUser != null)
        {
            counterPartyName += $" ({counterPartyDiscordUser.Mention})";
        }

        var message = $"{proposerName} will receive:";

        var counterPartySendGames = BuildGameListText(trade.CounterPartyMasterGames);
        var hasCounterPartySendGames = !string.IsNullOrEmpty(counterPartySendGames);

        if (hasCounterPartySendGames)
        {
            message += $"\n{counterPartySendGames}";
        }

        if (trade.CounterPartyBudgetSendAmount != 0)
        {
            message += $"\n- **${trade.CounterPartyBudgetSendAmount}** of budget";
        }

        message += $"\n{counterPartyName} will receive:";

        var proposerSendGames = BuildGameListText(trade.ProposerMasterGames);
        var hasProposerSendGames = !string.IsNullOrEmpty(proposerSendGames);
        if (hasProposerSendGames)
        {
            message += $"\n{proposerSendGames}";
        }

        if (trade.ProposerBudgetSendAmount != 0)
        {
            message += $"\n- **${trade.ProposerBudgetSendAmount}** of budget";
        }

        if (includeMessage)
        {
            message += $"\nMessage from {proposerName}:\n**\"{trade.Message}\"**";
        }

        return message;
    }

    private async Task<IReadOnlyList<SocketTextChannel>> GetSocketChannelsForLeague(Guid leagueID)
    {
        var allChannels = await GetDiscordChannelsForLeague(leagueID);
        return GetSocketTextChannels(allChannels);
    }

    private async Task<List<IDiscordChannel>> GetDiscordChannelsForLeague(Guid leagueID)
    {
        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var discordRepo = scope.ServiceProvider.GetRequiredService<IDiscordRepo>();

        var leagueChannels = await discordRepo.GetLeagueChannels(leagueID);
        var conferenceChannels = await GetConferenceChannelsForLeague(leagueID);
        var allChannels = new List<IDiscordChannel>();
        allChannels.AddRange(leagueChannels);
        foreach (var conferenceChannel in conferenceChannels)
        {
            if (allChannels.All(c => c.ChannelID != conferenceChannel.ChannelID))
            {
                allChannels.Add(conferenceChannel);
            }
        }

        return allChannels;
    }

    private async Task<IReadOnlyList<SocketTextChannel>> GetSocketChannelsForConference(Guid conferenceID, IDiscordRepo discordRepo)
    {
        var conferenceChannels = await discordRepo.GetConferenceChannels(conferenceID);
        return GetSocketTextChannels(conferenceChannels);
    }

    private IReadOnlyList<SocketTextChannel> GetSocketTextChannels(IEnumerable<IDiscordChannel> leagueChannels)
    {
        var channels = new List<SocketTextChannel>();
        foreach (var leagueChannel in leagueChannels)
        {
            var guild = _client.GetGuild(leagueChannel.GuildID);
            var channel = guild?.GetTextChannel(leagueChannel.ChannelID);
            if (channel is not null)
            {
                channels.Add(channel);
            }
        }

        return channels;
    }

    private static string BuildGameListText(IEnumerable<MasterGameYearWithCounterPick> games)
    {
        var gameNames = games.Select(g => $"- {g.MasterGameYear.MasterGame.GameName + (g.CounterPick ? " (Counter Pick)" : "")}");
        var gameNameString = string.Join("\n", gameNames);
        return gameNameString;
    }

    private Task Client_Ready()
    {
        _botIsReady = true;
        return Task.CompletedTask;
    }

    private static Task LogMessage(LogMessage message)
    {
        var severity = message.Severity switch
        {
            LogSeverity.Critical => LogEventLevel.Fatal,
            LogSeverity.Error => LogEventLevel.Error,
            LogSeverity.Warning => LogEventLevel.Warning,
            LogSeverity.Info => LogEventLevel.Information,
            LogSeverity.Verbose => LogEventLevel.Verbose,
            LogSeverity.Debug => LogEventLevel.Debug,
            _ => LogEventLevel.Information
        };

        Serilog.Log.Write(severity, message.Exception, "[{Source}] {Message}", message.Source, message.Message);
        return Task.CompletedTask;
    }

    public async Task SendSpecialAuctionMessage(SpecialAuction specialAuction, string specialAuctionAction)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return;
        }

        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var discordRepo = scope.ServiceProvider.GetRequiredService<IDiscordRepo>();

        var discordChannels = await GetDiscordChannelsForLeague(specialAuction.LeagueYearKey.LeagueID);
        if (!discordChannels.Any())
        {
            return;
        }

        var preparedMessages = new List<PreparedDiscordMessage>();
        var leagueLink = new LeagueUrlBuilder(_baseAddress, specialAuction.LeagueYearKey.LeagueID, specialAuction.LeagueYearKey.Year).BuildUrl();

        foreach (var discordChannel in discordChannels)
        {
            var guild = _client.GetGuild(discordChannel.GuildID);
            var channel = guild?.GetChannel(discordChannel.ChannelID);
            if (channel is not SocketTextChannel textChannel)
            {
                continue;
            }

            SocketRole? roleToMention = null;

            var leagueChannel = await discordRepo.GetMinimalLeagueChannel(discordChannel.GuildID, discordChannel.ChannelID);
            if (leagueChannel?.BidAlertRoleID != null)
            {
                roleToMention = channel.Guild.Roles.FirstOrDefault(r => r.Id == leagueChannel.BidAlertRoleID);
            }

            var currentInstant = _clock.GetCurrentInstant();
            var duration = specialAuction.ScheduledEndTime - currentInstant;

            var title = "";

            var embedFieldBuilders = new List<EmbedFieldBuilder>();

            switch (specialAuctionAction)
            {
                case "create":
                    title = "Special Auction Created";
                    embedFieldBuilders =
                    [
                        new()
                        {
                            Name = "Game To Bid On",
                            Value = specialAuction.MasterGameYear.MasterGame.GameName,
                            IsInline = false
                        },

                        new()
                        {
                            Name = "Time Until Auction Ends",
                            Value = DiscordSharedMessageUtilities.BuildRemainingTimeMessage(duration),
                            IsInline = false
                        }
                    ];
                    break;
                case "cancel":
                    title = "Special Auction Cancelled";
                    embedFieldBuilders =
                    [
                        new()
                        {
                            Name = "Game That Was Being Bid On",
                            Value = specialAuction.MasterGameYear.MasterGame.GameName,
                            IsInline = false
                        }
                    ];
                    break;
            }

            if (!embedFieldBuilders.Any())
            {
                continue;
            }

            var embed = _discordFormatter.BuildRegularEmbed(title, "", null, embedFieldBuilders, leagueLink);
            preparedMessages.Add(new PreparedDiscordMessage(textChannel, roleToMention?.Mention ?? "", embed));
        }

        await DiscordRateLimitUtilities.RateLimitMessages(preparedMessages);
    }

    public async Task SendSuperDropMessages(IReadOnlyList<Publisher> publishers)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return;
        }

        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();

        var preparedMessages = new List<PreparedDiscordMessage>();

        foreach (var publisher in publishers)
        {
            var leagueID = publisher.LeagueYearKey.LeagueID;
            var leagueChannels = await GetDiscordChannelsForLeague(leagueID);
            if (!leagueChannels.Any())
            {
                continue;
            }

            foreach (var leagueChannel in leagueChannels)
            {
                var guild = _client.GetGuild(leagueChannel.GuildID);
                var channel = guild?.GetChannel(leagueChannel.ChannelID);
                if (channel is not SocketTextChannel textChannel)
                {
                    continue;
                }
                preparedMessages.Add(new PreparedDiscordMessage(textChannel, $"**Super Drop Granted** to {publisher.GetPublisherAndUserDisplayName()}"));
            }
        }

        await DiscordRateLimitUtilities.RateLimitMessages(preparedMessages);
    }

    private static async Task<IReadOnlyList<CombinedChannel>> GetAllCombinedChannels(IDiscordRepo discordRepo, IFantasyCriticRepo fantasyCriticRepo)
    {
        var leagueChannelsTask = discordRepo.GetAllLeagueChannels();
        var gameNewsChannelsTask = discordRepo.GetAllGameNewsChannels();
        await Task.WhenAll(leagueChannelsTask, gameNewsChannelsTask);

        var leagueChannels = await leagueChannelsTask;
        var gameNewsChannels = await gameNewsChannelsTask;

        var leagueIDs = leagueChannels.Select(x => x.LeagueID).Distinct().ToList();
        var leagueYears = await fantasyCriticRepo.GetActiveLeagueYears(leagueIDs);
        var leagueYearLookup = leagueYears.ToLookup(x => x.League.LeagueID);

        var leagueChannelDictionary = leagueChannels.ToDictionary(x => x.ChannelKey);
        var gameNewsChannelDictionary = gameNewsChannels.ToDictionary(x => x.ChannelKey);

        var channelKeys = leagueChannels.Select(x => x.ChannelKey)
            .Concat(gameNewsChannels.Select(x => x.ChannelKey)).Distinct().ToList();

        List<CombinedChannel> combinedChannels = [];
        foreach (var channelKey in channelKeys)
        {
            var leagueChannel = leagueChannelDictionary.GetValueOrDefault(channelKey);
            var gameNewsChannel = gameNewsChannelDictionary.GetValueOrDefault(channelKey);
            MultiYearLeagueChannel? multiYearLeagueChannel = null;
            if (leagueChannel is not null)
            {
                var activeLeagueYears = leagueYearLookup[leagueChannel.LeagueID].ToList();
                multiYearLeagueChannel = leagueChannel.ToMultiYearLeagueChannel(activeLeagueYears);
            }

            combinedChannels.Add(new CombinedChannel(multiYearLeagueChannel, gameNewsChannel));
        }

        return combinedChannels;
    }

    public async Task SendDraftStartEndMessage(LeagueYear leagueYear, bool isEnding)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return;
        }

        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();

        var channels = await GetSocketChannelsForLeague(leagueYear.League.LeagueID);
        if (!channels.Any())
        {
            return;
        }

        var preparedMessages = channels.Select(channel => new PreparedDiscordMessage(channel, $"## The Draft has {(isEnding ? "Completed" : "Begun")}!")).ToList();
        await DiscordRateLimitUtilities.RateLimitMessages(preparedMessages);
    }

    public async Task SendNextDraftPublisherMessage(LeagueYear leagueYear, DraftStatus updatedDraftStatus)
    {
        bool shouldRun = await StartBot();
        if (!shouldRun)
        {
            return;
        }

        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var userStore = scope.ServiceProvider.GetRequiredService<IFantasyCriticUserStore>();

        var channels = await GetSocketChannelsForLeague(leagueYear.League.LeagueID);
        if (!channels.Any())
        {
            return;
        }

        var nextPublisherUp = updatedDraftStatus.NextDraftPublisher;
        var isDraftingCounterPick = updatedDraftStatus.DraftPhase.Equals(DraftPhase.CounterPicks);
        var sendRepeatDraftPublisherMessage = ShouldSendRepeatDraftPublisherMessage(updatedDraftStatus);
        if (!sendRepeatDraftPublisherMessage)
        {
            IUser? discordUser = null;
            var publisherDiscordUser = await GetDiscordUserIdForFantasyCriticUser(nextPublisherUp.User?.ToMinimal(), userStore);
            if (publisherDiscordUser != null)
            {
                discordUser = await _client.GetUserAsync(publisherDiscordUser.Value);
                if (discordUser is null)
                {
                    Logger.Warning("Could not find discord user for next draft message: {leagueId} {userId} {attemptedDiscordId}", leagueYear.League.LeagueID, nextPublisherUp.User?.UserID, publisherDiscordUser);
                }
            }

            var message = $"Next up to draft a {(isDraftingCounterPick ? "counter " : "")}pick: **{nextPublisherUp.GetPublisherAndUserDisplayName()}**";
            if (discordUser != null)
            {
                message += $" ({discordUser.Mention})";
            }

            var leagueUrl = new LeagueUrlBuilder(_baseAddress, leagueYear.League.LeagueID,
                    leagueYear.Year)
                .BuildUrl();
            message += $" [Go to League](<{leagueUrl}>)";

            var preparedMessages = channels.Select(channel => new PreparedDiscordMessage(channel, message)).ToList();
            await DiscordRateLimitUtilities.RateLimitMessages(preparedMessages);
        }
        else
        {
            var message = $"Up for another pick: **{nextPublisherUp.GetPublisherAndUserDisplayName()}**";
            if (isDraftingCounterPick)
            {
                var previousGameWasCounterPick = updatedDraftStatus.PreviousPublisherThatWasNotSkipped!.PublisherGames.MaxBy(x => x.OverallPickNumber)!.CounterPick;
                message = previousGameWasCounterPick
                    ? $"Up for another counter pick: **{nextPublisherUp.GetPublisherAndUserDisplayName()}**"
                    : $"Up for another pick, this time a counter pick: **{nextPublisherUp.GetPublisherAndUserDisplayName()}**";
            }

            var preparedMessages = channels.Select(channel => new PreparedDiscordMessage(channel, message)).ToList();
            await DiscordRateLimitUtilities.RateLimitMessages(preparedMessages);
        }
    }

    private static bool ShouldSendRepeatDraftPublisherMessage(DraftStatus updatedDraftStatus)
    {
        if (updatedDraftStatus.PreviousPublisherThatWasNotSkipped is null)
        {
            return false;
        }

        if (updatedDraftStatus.PreviousPublisherThatWasNotSkipped.PublisherID != updatedDraftStatus.NextDraftPublisher.PublisherID)
        {
            return false;
        }

        var mostRecentDraftedGameIsCounterPick = updatedDraftStatus.NextDraftPublisher.PublisherGames.MaxBy(x => x.Timestamp)?.CounterPick ?? false;
        if (mostRecentDraftedGameIsCounterPick && updatedDraftStatus.NextDraftPublisher.AutoDraftMode.Equals(AutoDraftMode.StandardGamesOnly))
        {
            return false;
        }

        return true;
    }

    private async Task<IReadOnlyList<MinimalConferenceChannel>> GetConferenceChannelsForLeague(Guid leagueID)
    {
        var serviceScopeFactory = _serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using var scope = serviceScopeFactory.CreateScope();
        var fantasyCriticRepo = scope.ServiceProvider.GetRequiredService<IFantasyCriticRepo>();
        var discordRepo = scope.ServiceProvider.GetRequiredService<IDiscordRepo>();

        var league = await fantasyCriticRepo.GetLeague(leagueID);
        if (league?.ConferenceID == null)
        {
            return [];
        }
        var conferenceChannels = await discordRepo.GetConferenceChannels(league.ConferenceID.Value);
        var conferenceChannelsToAlert = conferenceChannels.Where(c => c.SendLeagueNews).ToList();
        return conferenceChannelsToAlert;
    }
}
