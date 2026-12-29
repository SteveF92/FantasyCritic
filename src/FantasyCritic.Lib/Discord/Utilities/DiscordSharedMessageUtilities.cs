using FantasyCritic.Lib.Discord.Models;
using FantasyCritic.Lib.Discord.UrlBuilders;
using FantasyCritic.Lib.Domain.Conferences;
using FantasyCritic.Lib.Domain.LeagueActions;
using FantasyCritic.Lib.Extensions;
using FantasyCritic.Lib.Identity;

namespace FantasyCritic.Lib.Discord.Utilities;

public static class DiscordSharedMessageUtilities
{
    public static string BuildDateGroupedGameMessages(IReadOnlyList<MatchedGameDisplay> games, string baseAddress)
    {
        var gamesByDate = games
            .GroupBy(g => g.GameFound.MasterGame.ReleaseDate?.ToString() ?? g.GameFound.MasterGame.EstimatedReleaseDate)
            .OrderBy(g => g.Min(x => x.GameFound.MasterGame.GetDefiniteMaximumReleaseDate()));

        var dateSections = gamesByDate.Select(group =>
        {
            var dateHeading = $"## {group.Key}";
            var gameEntries = group.Select(g =>
            {
                var gameUrl = new GameUrlBuilder(baseAddress, g.GameFound.MasterGame.MasterGameID)
                    .BuildUrl(g.GameFound.MasterGame.GameName);
                var entry = $"**{gameUrl}**";
                if (g.PublisherWhoPicked != null)
                {
                    entry += $"\nPicked: {g.PublisherWhoPicked.GetPublisherAndUserDisplayName()}";
                }
                if (g.PublisherWhoCounterPicked != null)
                {
                    entry += $"\nCounter Picked: {g.PublisherWhoCounterPicked.GetPublisherAndUserDisplayName()}";
                }
                entry += $"\nHype Factor: {g.GameFound.HypeFactor:F2}";
                return entry;
            });
            return dateHeading + "\n" + string.Join("\n", gameEntries);
        });

        return string.Join("\n-----------\n", dateSections);
    }

    public static string BuildDateGroupedGameMessagesForUser(IReadOnlyList<SingleGameNews> games, string baseAddress)
    {
        var gamesByDate = games
            .GroupBy(g => g.MasterGameYear.MasterGame.ReleaseDate?.ToString() ?? g.MasterGameYear.MasterGame.EstimatedReleaseDate)
            .OrderBy(g => g.Min(x => x.MasterGameYear.MasterGame.GetDefiniteMaximumReleaseDate()));

        var dateSections = gamesByDate.Select(group =>
        {
            var dateHeading = $"## {group.Key}";
            var gameEntries = group.Select(g =>
            {
                var gameUrl = new GameUrlBuilder(baseAddress, g.MasterGameYear.MasterGame.MasterGameID)
                    .BuildUrl(g.MasterGameYear.MasterGame.GameName);
                var publisherLines = g.PublisherInfo.Select(p =>
                {
                    var leagueUrl = new LeagueUrlBuilder(baseAddress, p.LeagueID, p.Year).BuildUrl(LeagueYear.GetDisplayName(p.LeagueName, p.LeagueYearName));
                    return $"{leagueUrl} {(p.CounterPick ? "(Counter Pick)" : "")}";
                });
                return $"**{gameUrl}**\n> {string.Join("\n> ", publisherLines)}\nHype Factor: {g.MasterGameYear.HypeFactor:F2}";
            });
            return dateHeading + "\n" + string.Join("\n", gameEntries);
        });

        return string.Join("\n-----------\n", dateSections);
    }

    public static IReadOnlyList<MatchedGameDisplay> ConvertToMatchedGameDisplays(
        IReadOnlyList<IGrouping<MasterGameYear, PublisherGame>> gameNewsData, LeagueYear leagueYear)
    {
        var results = new List<MatchedGameDisplay>();
        foreach (var gameGrouping in gameNewsData)
        {
            var standardGame = gameGrouping.FirstOrDefault(p => !p.CounterPick);
            var counterPick = gameGrouping.FirstOrDefault(p => p.CounterPick);
            var standardPublisher = leagueYear.Publishers.FirstOrDefault(p =>
                standardGame is not null && p.PublisherID == standardGame.PublisherID);
            var counterPickPublisher = leagueYear.Publishers.FirstOrDefault(p =>
                counterPick is not null && p.PublisherID == counterPick.PublisherID);

            if (standardPublisher is null && counterPickPublisher is null)
            {
                continue;
            }

            results.Add(new MatchedGameDisplay(gameGrouping.Key)
            {
                PublisherWhoPicked = standardPublisher,
                PublisherWhoCounterPicked = counterPickPublisher,
                LeagueYear = leagueYear
            });
        }
        return results;
    }

    public static IList<string> RankLeaguePublishers(LeagueYear leagueYear,
        FantasyCriticUser? previousYearWinner, SystemWideValues systemWideValues,
        LocalDate dateToCheck, bool isFinal = false)
    {
        var rankedPublishers = leagueYear.Publishers.OrderByDescending(p
            => p.GetTotalFantasyPoints(leagueYear.SupportedYear, leagueYear.Options));
        var winningPublisher = isFinal ? leagueYear.GetWinningPublisher() : null;

        var publisherLines =
            rankedPublishers
                .Select((publisher, index) =>
                {
                    var totalPoints = publisher
                        .GetTotalFantasyPoints(leagueYear.SupportedYear, leagueYear.Options);

                    var projectedPoints = publisher
                        .GetProjectedFantasyPoints(leagueYear,
                            systemWideValues);

                    var isWinner = publisher.PublisherID == winningPublisher?.PublisherID;
                    return BuildPublisherLine(index + 1, publisher, leagueYear, totalPoints, projectedPoints, dateToCheck,
                        previousYearWinner, isFinal, isWinner);
                });
        return publisherLines.ToList();
    }

    public static IList<string> RankConferencePublishers(IReadOnlyList<ConferenceYearStanding> conferenceYearStandings, bool isFinal = false)
    {
        //Publishers with no user stay in the standings, but can't win.
        var winningStanding = isFinal ? conferenceYearStandings.FirstOrDefault(x => x.HasUser) : null;
        var conferencePublisherStandings = conferenceYearStandings.Select((c, index) =>
            BuildConferencePublisherLine(index + 1, c.PublisherName, c.DisplayName, c.TotalFantasyPoints, c.ProjectedFantasyPoints, isFinal,
                c.PublisherID == winningStanding?.PublisherID));
        return conferencePublisherStandings.ToList();
    }

    private static string BuildConferencePublisherLine(int rank, string publisherName, string displayName,
        decimal totalFantasyPoints, decimal projectedFantasyPoints, bool isFinal, bool isWinner)
    {
        var conferencePublisherLine = $"**{rank}.** ";

        var trophyEmoji = "";
        if (isWinner)
        {
            trophyEmoji = " 🏆";
        }

        conferencePublisherLine += isWinner
            ? $"__**{publisherName} ({displayName})**__{trophyEmoji}\n"
            : $"**{publisherName} ({displayName})**{trophyEmoji}\n";
        conferencePublisherLine += $"> **{Math.Round(totalFantasyPoints, 1)} points**";
        if (!isFinal)
        {
            conferencePublisherLine += $" *(Projected: {Math.Round(projectedFantasyPoints, 1)})*\n";
        }
        return conferencePublisherLine;
    }

    private static string BuildPublisherLine(int rank,
        Publisher publisher,
        LeagueYear leagueYear,
        decimal totalPoints,
        decimal projectedPoints,
        LocalDate currentDate,
        FantasyCriticUser? previousYearWinner,
        bool isFinal,
        bool isWinner)
    {
        var totalGames = publisher.PublisherGames
            .Count(x => !x.CounterPick);
        var allWillRelease = publisher.PublisherGames
            .Where(x => !x.CounterPick)
            .Where(x => x.MasterGame is not null)
            .Count(x => x.CouldRelease(leagueYear));

        var gamesReleased = publisher.PublisherGames
            .Where(x => !x.CounterPick)
            .Where(x => x.MasterGame is not null)
            .Count(x => x.MasterGame!.MasterGame.IsReleased(currentDate));

        var publisherLine = $"**{rank}.** ";
        if (!string.IsNullOrEmpty(publisher.PublisherIcon))
        {
            publisherLine += $"{publisher.PublisherIcon} ";
        }

        var crownEmoji = "";
        if (previousYearWinner is not null && publisher.User?.Id == previousYearWinner.Id)
        {
            crownEmoji = " 👑";
        }

        var trophyEmoji = "";
        if (isWinner)
        {
            trophyEmoji = " 🏆";
        }

        publisherLine += isWinner
            ? $"__**{publisher.GetPublisherAndUserDisplayName()}**__{crownEmoji}{trophyEmoji}\n"
            : $"**{publisher.GetPublisherAndUserDisplayName()}**{crownEmoji}{trophyEmoji}\n";
        publisherLine += $"> **{Math.Round(totalPoints, 1)} points** ";

        if (!isFinal)
        {
            publisherLine += $"*(Projected: {Math.Round(projectedPoints, 1)})*\n";

            publisherLine += $"> {gamesReleased}/{allWillRelease} games released";
            var willNotRelease = totalGames - allWillRelease;
            if (willNotRelease != 0)
            {
                publisherLine += $" (and {willNotRelease} that will not release)";
            }
        }
        else
        {
            publisherLine += "\n";
            publisherLine += $"> Released {gamesReleased} games this year\n";
        }

        return publisherLine;
    }

    public static string BuildBidResultMessage(PickupBid bid)
    {
        var message = "";
        var counterPickMessage = bid.CounterPick ? "(🎯 Counter Pick)" : "";
        if (bid.Successful!.Value)
        {
            message += $"- Won by {bid.Publisher.GetPublisherAndUserDisplayName()} with a bid of ${bid.BidAmount} {counterPickMessage}";
            if (bid.ConditionalDropPublisherGame is null)
            {
                return message;
            }

            if (!bid.Outcome!.Contains("Attempted to conditionally drop"))
            {
                message += $"\n\t Dropped game '{bid.ConditionalDropPublisherGame.GameName}' conditionally";
            }
            else
            {
                int startIndex = bid.Outcome.IndexOf("Attempted to conditionally drop", StringComparison.Ordinal);
                string conditionalDropOutcome = bid.Outcome[startIndex..].TrimEnd('.');
                message += $"\n\t {conditionalDropOutcome}";
            }
        }
        else
        {
            message += $"- {bid.Publisher.GetPublisherAndUserDisplayName()}'s bid of ${bid.BidAmount} did not succeed: {bid.Outcome} {counterPickMessage}";
        }
        return message;
    }

    public static string BuildDropResultMessage(DropRequest drop)
    {
        if (!drop.Successful.HasValue)
        {
            throw new Exception($"Drop {drop.DropRequestID} Successful property is null");
        }

        var statusMessage = drop.Successful.Value ? "Successful" : "Failed";
        return $"**{drop.Publisher.GetPublisherAndUserDisplayName()}**: {drop.MasterGame.GameName} (Drop {statusMessage})";
    }

    /// <summary>
    /// Shown when a league's system reveals that counter picking is happening without revealing which games are involved.
    /// </summary>
    public const string HiddenCounterPickMessage = "🎯 **At least one game is being counter picked.** Which game or games it is remains hidden until bids process.";

    public static string BuildPublicBidGameMessage(PublicBiddingMasterGame publicBid)
    {
        var gameMessage = "";
        var releaseDate = publicBid.MasterGameYear.MasterGame.EstimatedReleaseDate;
        gameMessage += $"**{publicBid.MasterGameYear.MasterGame.GameName}**";

        if (publicBid.CounterPick)
        {
            gameMessage += " (🎯 Counter Pick Bid)";
        }

        gameMessage += $"\n> Release Date: {releaseDate}";

        var roundedHypeFactor = Math.Round(publicBid.MasterGameYear.HypeFactor, 1);
        gameMessage += $"\n> Hype Factor: {roundedHypeFactor}\n";
        return gameMessage;
    }

    public static string BuildRemainingTimeMessage(Duration duration)
    {
        return $"{(duration.Days > 0 ? $"{duration.Days} days, " : "")}{(duration.Hours > 0 ? $"{duration.Hours} hours, " : "")}{duration.Minutes} minutes";
    }
}
