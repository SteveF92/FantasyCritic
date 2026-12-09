using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using CsvHelper;
using FantasyCritic.Lib;
using FantasyCritic.Lib.BusinessLogicFunctions;
using FantasyCritic.Lib.Discord;
using FantasyCritic.Lib.Domain.Combinations;
using FantasyCritic.Lib.Domain.Draft;
using FantasyCritic.Lib.Domain.LeagueActions;
using FantasyCritic.Lib.Domain.Requests;
using FantasyCritic.Lib.Domain.Results;
using FantasyCritic.Lib.Extensions;
using FantasyCritic.Lib.Identity;
using FantasyCritic.Lib.Services;
using FantasyCritic.Lib.Utilities;
using FantasyCritic.Web.Helpers;
using FantasyCritic.Web.Hubs;
using FantasyCritic.Web.Models.Requests.League;
using FantasyCritic.Web.Models.Requests.League.Trades;
using FantasyCritic.Web.Models.Requests.Shared;
using FantasyCritic.Web.Models.Responses;
using FantasyCritic.Web.Models.Responses.AllTimeStats;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace FantasyCritic.Web.Controllers.API;

[Route("api/[controller]/[action]")]
[Authorize]
public class LeagueController : BaseLeagueController
{
    private static readonly JsonSerializerOptions ZipExportJsonOptions = FantasyCriticJsonOptions.Indented;

    private readonly DraftService _draftService;
    private readonly GameSearchingService _gameSearchingService;
    private readonly PublisherService _publisherService;
    private readonly IClock _clock;
    private readonly IHubContext<UpdateHub> _hubContext;
    private readonly ILogger<LeagueController> _logger;
    private readonly GameAcquisitionService _gameAcquisitionService;
    private readonly TradeService _tradeService;
    private readonly AllTimeStatsService _allTimeStatsService;

    public LeagueController(FantasyCriticUserManager userManager, FantasyCriticService fantasyCriticService, InterLeagueService interLeagueService,
        LeagueMemberService leagueMemberService, DraftService draftService, GameSearchingService gameSearchingService, PublisherService publisherService, IClock clock,
        IHubContext<UpdateHub> hubContext, ILogger<LeagueController> logger, GameAcquisitionService gameAcquisitionService, TradeService tradeService, ConferenceService conferenceService,
        DiscordPushService discordPushService, AllTimeStatsService allTimeStatsService)
        : base(userManager, fantasyCriticService, interLeagueService, leagueMemberService, conferenceService, discordPushService, hubContext)
    {
        _draftService = draftService;
        _gameSearchingService = gameSearchingService;
        _publisherService = publisherService;
        _clock = clock;
        _hubContext = hubContext;
        _logger = logger;
        _gameAcquisitionService = gameAcquisitionService;
        _tradeService = tradeService;
        _allTimeStatsService = allTimeStatsService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<LeagueOptionsViewModel>> LeagueOptions()
    {
        var supportedYears = await _interLeagueService.GetSupportedYears();
        var viewModel = BuildLeagueOptionsViewModel(supportedYears);
        return Ok(viewModel);
    }

    [HttpGet]
    public async Task<ActionResult<List<LeagueWithStatusViewModel>>> MyLeagues(int? year)
    {
        var currentUser = await GetCurrentUserOrThrow();

        var myLeagues = await _leagueMemberService.GetLeaguesForUser(currentUser);
        var viewModels = myLeagues.Where(league => !year.HasValue || league.League.Years.Any(x => x.Year == year.Value))
            .Select(league => new LeagueWithStatusViewModel(league, currentUser))
            .OrderBy(l => l.LeagueName)
            .ToList();

        return viewModels;
    }

    [HttpGet]
    public async Task<ActionResult<List<CompleteLeagueInviteViewModel>>> MyInvites()
    {
        var currentUser = await GetCurrentUserOrThrow();

        var invitedLeagues = await _leagueMemberService.GetCompleteLeagueInvites(currentUser);
        var viewModels = invitedLeagues.Select(x => new CompleteLeagueInviteViewModel(x));
        return viewModels.ToList();
    }

    [AllowAnonymous]
    [HttpGet("{year}")]
    public async Task<ActionResult<List<PublicLeagueYearViewModel>>> PublicLeagues(int year, int? count)
    {
        IReadOnlyList<PublicLeagueYearStats> publicLeagueYears = await _fantasyCriticService.GetPublicLeagueYears(year, count);
        List<PublicLeagueYearViewModel> viewModels = [];
        foreach (var leagueYear in publicLeagueYears)
        {
            viewModels.Add(new PublicLeagueYearViewModel(leagueYear));
        }

        if (count.HasValue)
        {
            viewModels = viewModels.Take(count.Value).ToList();
        }

        return viewModels;
    }

    [AllowAnonymous]
    [HttpGet("{id}")]
    [ProducesResponseType<LeagueViewModel>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<LeagueViewModel>> GetLeague(Guid id, Guid? inviteCode)
    {
        var leagueRecord = await GetExistingLeague(id, RequiredRelationship.AllowAnonymous);
        if (leagueRecord.FailedResult is not null)
        {
            return leagueRecord.FailedResult;
        }

        var validResult = leagueRecord.ValidResult!;
        var currentUser = validResult.CurrentUser;
        var league = validResult.League;
        var relationship = validResult.Relationship;

        bool inviteCodeIsValid = false;
        if (inviteCode.HasValue)
        {
            var activeLinks = await _leagueMemberService.GetActiveInviteLinks(league);
            inviteCodeIsValid = activeLinks.Any(x => x.Active && x.InviteCode == inviteCode.Value);
        }

        if (!league.PublicLeague && !relationship.HasPermissionToViewLeague && !inviteCodeIsValid)
        {
            return UnauthorizedOrForbid(validResult.CurrentUser is not null);
        }

        bool userIsFollowingLeague = false;
        if (currentUser is not null)
        {
            var leagueFollowers = await _fantasyCriticService.GetLeagueFollowers(league);
            userIsFollowingLeague = leagueFollowers.Any(x => x.Id == currentUser.Id);
        }

        var leagueViewModel = new LeagueViewModel(league, relationship.LeagueManager, validResult.PlayersInLeague,
            relationship.LeagueInvite, currentUser, relationship.InLeague, userIsFollowingLeague);
        return leagueViewModel;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<LeagueYearViewModel>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<LeagueYearViewModel>> GetLeagueYear(Guid leagueID, int year, Guid? inviteCode)
    {
        var leagueYearRecord = await GetExistingLeagueYearWithSupplementalData(leagueID, year, ActionProcessingModeBehavior.Allow, RequiredRelationship.AllowAnonymous, RequiredYearStatus.Any);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }

        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var league = leagueYear.League;
        var currentUser = validResult.CurrentUser;
        var relationship = validResult.Relationship;
        var supplementalData = validResult.SupplementalData;

        bool inviteCodeIsValid = false;
        if (inviteCode.HasValue)
        {
            var activeLinks = await _leagueMemberService.GetActiveInviteLinks(league);
            inviteCodeIsValid = activeLinks.Any(x => x.Active && x.InviteCode == inviteCode.Value);
        }

        if (!league.PublicLeague && !relationship.HasPermissionToViewLeague && !inviteCodeIsValid)
        {
            return UnauthorizedOrForbid(validResult.CurrentUser is not null);
        }

        var counterPickedByDictionary = GameUtilities.GetCounterPickedByDictionary(leagueYear);
        var currentInstant = _clock.GetCurrentInstant();
        var currentDate = currentInstant.ToEasternDate();
        bool conferenceDraftsNotEnabled = leagueYear.ConferenceLocked.HasValue && !leagueYear.ConferenceLocked.Value;
        var publishers = leagueYear.Publishers.Select(x => new LeagueYearPublisherPair(leagueYear, x)).ToList();
        var upcomingGames = BuildLeagueGameNewsViewModel(leagueYear, currentDate, GameNewsFunctions.GetGameNews(publishers, currentDate, false, 50)).ToList();
        var recentGames = BuildLeagueGameNewsViewModel(leagueYear, currentDate, GameNewsFunctions.GetGameNews(publishers, currentDate, true, 50)).ToList();
        var gameNewsViewModel = new GameNewsViewModel(upcomingGames, recentGames);
        var activeUsers = validResult.ActiveUsers.Select(x => x.ToMinimal()).ToList();

        var leagueViewModel = new LeagueViewModel(league, relationship.LeagueManager, validResult.PlayersInLeague,
            relationship.LeagueInvite, currentUser, relationship.InLeague, supplementalData.UserIsFollowingLeague);

        var leagueYearViewModel = new LeagueYearViewModel(leagueViewModel, leagueYear, currentInstant,
            activeUsers, conferenceDraftsNotEnabled, validResult.InvitedPlayers, relationship.InLeague, relationship.InvitedToLeague, relationship.LeagueManager,
            currentUser, supplementalData, counterPickedByDictionary, gameNewsViewModel);
        return leagueYearViewModel;
    }

    [HttpGet("{id}")]
    [AllowAnonymous]
    [ProducesResponseType<LeagueAllTimeStatsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<LeagueAllTimeStatsResponse>> GetLeagueAllTimeStats(Guid id)
    {
        var leagueRecord = await GetExistingLeague(id, RequiredRelationship.AllowAnonymous);
        if (leagueRecord.FailedResult is not null)
        {
            return leagueRecord.FailedResult;
        }

        var validResult = leagueRecord.ValidResult!;
        var currentUser = validResult.CurrentUser;
        var league = validResult.League;
        var relationship = validResult.Relationship;

        if (!league.PublicLeague && !relationship.HasPermissionToViewLeague)
        {
            return UnauthorizedOrForbid(validResult.CurrentUser is not null);
        }

        bool userIsFollowingLeague = false;
        if (currentUser is not null)
        {
            var leagueFollowers = await _fantasyCriticService.GetLeagueFollowers(league);
            userIsFollowingLeague = leagueFollowers.Any(x => x.Id == currentUser.Id);
        }

        var currentInstant = _clock.GetCurrentInstant();
        var currentDate = currentInstant.ToEasternDate();
        var allTimeStats = await _allTimeStatsService.GetLeagueAllTimeStats(league, currentDate);
        var systemWideValues = await _interLeagueService.GetSystemWideValues();


        var leagueViewModel = new LeagueViewModel(league, relationship.LeagueManager, validResult.PlayersInLeague,
            relationship.LeagueInvite, currentUser, relationship.InLeague, userIsFollowingLeague);
        var allTimeStatsViewModel = new LeagueAllTimeStatsResponse(leagueViewModel, allTimeStats, systemWideValues, currentDate);
        return allTimeStatsViewModel;
    }

    [HttpGet("{publisherID}")]
    [AllowAnonymous]
    [ProducesResponseType<LeagueYearViewModel>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LeagueYearViewModel>> GetLeagueYearForPublisher(Guid publisherID)
    {
        var leagueYearKey = await _fantasyCriticService.GetLeagueYearKeyForPublisherID(publisherID);
        if (leagueYearKey is null)
        {
            return NotFound();
        }

        var leagueYearRecord = await GetExistingLeagueYearWithSupplementalData(leagueYearKey.LeagueID, leagueYearKey.Year, ActionProcessingModeBehavior.Allow, RequiredRelationship.AllowAnonymous, RequiredYearStatus.Any);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }

        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var league = leagueYear.League;
        var currentUser = validResult.CurrentUser;
        var relationship = validResult.Relationship;
        var supplementalData = validResult.SupplementalData;

        if (!league.PublicLeague && !relationship.HasPermissionToViewLeague)
        {
            return UnauthorizedOrForbid(validResult.CurrentUser is not null);
        }

        var counterPickedByDictionary = GameUtilities.GetCounterPickedByDictionary(leagueYear);
        var currentInstant = _clock.GetCurrentInstant();
        var currentDate = currentInstant.ToEasternDate();
        bool conferenceDraftsNotEnabled = leagueYear.ConferenceLocked.HasValue && !leagueYear.ConferenceLocked.Value;
        var publishers = leagueYear.Publishers.Select(x => new LeagueYearPublisherPair(leagueYear, x)).ToList();
        var upcomingGames = BuildLeagueGameNewsViewModel(leagueYear, currentDate, GameNewsFunctions.GetGameNews(publishers, currentDate, false, 50)).ToList();
        var recentGames = BuildLeagueGameNewsViewModel(leagueYear, currentDate, GameNewsFunctions.GetGameNews(publishers, currentDate, true, 50)).ToList();
        var gameNewsViewModel = new GameNewsViewModel(upcomingGames, recentGames);
        var activeUsers = validResult.ActiveUsers.Select(x => x.ToMinimal()).ToList();

        var leagueViewModel = new LeagueViewModel(league, relationship.LeagueManager, validResult.PlayersInLeague,
            relationship.LeagueInvite, currentUser, relationship.InLeague, supplementalData.UserIsFollowingLeague);

        var leagueYearViewModel = new LeagueYearViewModel(leagueViewModel, leagueYear, currentInstant,
            activeUsers, conferenceDraftsNotEnabled, validResult.InvitedPlayers, relationship.InLeague, relationship.InvitedToLeague, relationship.LeagueManager,
            currentUser, supplementalData, counterPickedByDictionary, gameNewsViewModel);
        return leagueYearViewModel;
    }

    [HttpGet("{year}")]
    public async Task<ActionResult<List<LeaguePublisherViewModel>>> GetMyPublishers(int year)
    {
        var currentUser = await GetCurrentUserOrThrow();
        var publishers = await _publisherService.GetMinimalPublishersForUser(currentUser.Id, year);
        var viewModels = publishers.Select(p => new LeaguePublisherViewModel(p.PublisherID, p.PublisherName, p.LeagueID, p.LeagueName, p.Year));
        return viewModels.ToList();
    }

    [HttpGet("{publisherID}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<PossibleMasterGameYearViewModel>>> GetQueuedGameYearsForLeague(Guid publisherID)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisher(publisherID, ActionProcessingModeBehavior.Allow, RequiredRelationship.BePublisher, RequiredYearStatus.Any);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var validResult = publisherRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var publisher = validResult.Publisher;

        var queuedGames = await _publisherService.GetQueuedGames(publisher);

        var currentDate = _clock.GetToday();
        var queuedPossibleGames = await _gameSearchingService.GetQueuedPossibleGames(leagueYear, publisher, queuedGames);
        var viewModels = queuedPossibleGames.Select(x => new PossibleMasterGameYearViewModel(x, currentDate)).Take(100).ToList();

        return viewModels;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<List<LeagueActionViewModel>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<LeagueActionViewModel>>> GetLeagueActions(Guid leagueID, int year)
    {
        var leagueYearRecord = await GetExistingLeagueYear(leagueID, year, ActionProcessingModeBehavior.Allow, RequiredRelationship.AllowAnonymous, RequiredYearStatus.Any);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }

        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var league = leagueYear.League;
        var relationship = validResult.Relationship;

        if (!league.PublicLeague && !relationship.HasPermissionToViewLeague)
        {
            return UnauthorizedOrForbid(validResult.CurrentUser is not null);
        }

        var leagueActions = await _fantasyCriticService.GetLeagueActions(leagueYear);
        var leagueManagerActions = await _fantasyCriticService.GetLeagueManagerActions(leagueYear);
        var joinedActions = leagueActions.Cast<ILeagueAction>().Concat(leagueManagerActions).ToList();

        var viewModels = joinedActions.Select(x => new LeagueActionViewModel(leagueYear, x));
        viewModels = viewModels.OrderByDescending(x => x.Timestamp);
        return viewModels.ToList();
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<List<LeagueActionProcessingSetViewModel>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<LeagueActionProcessingSetViewModel>>> GetLeagueActionSets(Guid leagueID, int year)
    {
        var leagueYearRecord = await GetExistingLeagueYear(leagueID, year, ActionProcessingModeBehavior.Allow, RequiredRelationship.AllowAnonymous, RequiredYearStatus.Any);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var league = leagueYear.League;
        var relationship = validResult.Relationship;

        if (!league.PublicLeague && !relationship.HasPermissionToViewLeague)
        {
            return UnauthorizedOrForbid(validResult.CurrentUser is not null);
        }

        var leagueActionSets = await _fantasyCriticService.GetLeagueActionProcessingSets(leagueYear);

        var currentDate = _clock.GetToday();
        var masterGameYears = await _interLeagueService.GetMasterGameYears(leagueYear.Year);
        var masterGameYearDictionary = masterGameYears.ToDictionary(x => x.MasterGame.MasterGameID);
        var viewModels = leagueActionSets.Where(x => x.HasActions).Select(x => new LeagueActionProcessingSetViewModel(x, currentDate, masterGameYearDictionary));
        viewModels = viewModels.OrderByDescending(x => x.ProcessTime);
        return viewModels.ToList();
    }

    [HttpGet]
    [AllowAnonymous]
    [Produces("text/csv")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ExportLeagueActionSetsToCsv(Guid leagueID, int year)
    {
        var leagueYearRecord = await GetExistingLeagueYear(leagueID, year, ActionProcessingModeBehavior.Allow, RequiredRelationship.AllowAnonymous, RequiredYearStatus.Any);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var league = leagueYear.League;
        var relationship = validResult.Relationship;

        if (!league.PublicLeague && !relationship.HasPermissionToViewLeague)
        {
            return UnauthorizedOrForbid(validResult.CurrentUser is not null);
        }

        var leagueActionSets = await _fantasyCriticService.GetLeagueActionProcessingSets(leagueYear);

        var currentDate = _clock.GetToday();
        var masterGameYears = await _interLeagueService.GetMasterGameYears(leagueYear.Year);
        var masterGameYearDictionary = masterGameYears.ToDictionary(x => x.MasterGame.MasterGameID);

        var exportableActions = new List<LeagueActionForCsvExport>();

        var standardPublisherGameDictionary = leagueYear.Publishers.SelectMany(x => x.PublisherGames)
            .Where(x => x.MasterGame is not null && !x.CounterPick)
            .ToDictionary(x => x.MasterGame!.MasterGame.MasterGameID);

        foreach (var actionSet in leagueActionSets.Where(x => x.HasActions).OrderByDescending(x => x.ProcessTime))
        {
            var viewModel = new LeagueActionProcessingSetViewModel(actionSet, currentDate, masterGameYearDictionary);
            var processDate = DateOnly.FromDateTime(viewModel.ProcessTime.ToDateTimeUtc());

            exportableActions.AddRange(viewModel.Bids
                .Select(bid => new LeagueActionForCsvExport(processDate, viewModel.ProcessName, bid.PublisherName, "Bid", bid.MasterGame.GameName, bid.BidAmount,
                bid.Priority, bid.Successful, bid.Outcome, bid.ProjectedPointsAtTimeOfBid, bid.CounterPick, bid.ConditionalDropPublisherGame?.GameName,
                bid.MasterGame.CriticScore, standardPublisherGameDictionary.GetValueOrDefault(bid.MasterGame.MasterGameID)?.FantasyPoints)));

            exportableActions.AddRange(viewModel.Drops
                .Select(drop => new LeagueActionForCsvExport(processDate, viewModel.ProcessName, drop.PublisherName, "Drop", drop.MasterGame.GameName, 0, 0, drop.Successful, "", null, false, null,
                drop.MasterGame.CriticScore, standardPublisherGameDictionary.GetValueOrDefault(drop.MasterGame.MasterGameID)?.FantasyPoints)));
        }

        var sanitizedLeagueName = league.LeagueName.SanitizeForFileName();

        using var writer = new StringWriter();
        using var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);
        csv.WriteRecords(exportableActions);

        var finalString = writer.ToString();
        var bytes = Encoding.UTF8.GetBytes(finalString);
        var fileName = $"LeagueBidDropResults_{sanitizedLeagueName}_{year}.csv";
        return File(bytes, "text/csv", fileName);
    }

    [HttpGet("{id}")]
    [Produces("application/zip")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DownloadConsolidatedLeagueData(Guid id)
    {
        var leagueRecord = await GetExistingLeague(id, RequiredRelationship.InLeague);
        if (leagueRecord.FailedResult is not null)
        {
            return leagueRecord.FailedResult;
        }

        var validResult = leagueRecord.ValidResult!;
        var league = validResult.League;
        var relationship = validResult.Relationship;
        FantasyCriticUser? currentUser = validResult.CurrentUser;
        if (currentUser is null)
        {
            return Unauthorized();
        }

        if (!league.PublicLeague && !relationship.HasPermissionToViewLeague)
        {
            return UnauthorizedOrForbid(validResult.CurrentUser is not null);
        }

        MinimalLeagueYearInfo? latestDraftStartedYearInfo = league.Years.Where(x => x.AnyDraftStarted).MaxBy(x => x.Year);
        MinimalLeagueYearInfo? highestNonFinishedYearInfo = league.Years.Where(x => !x.Finished).MaxBy(x => x.Year);
        List<int> leagueYearNumbers = league.Years.Select(x => x.Year).ToList();
        if (leagueYearNumbers.Count == 0)
        {
            return BadRequest("League has no years to export.");
        }

        int mostRecentYear = latestDraftStartedYearInfo?.Year ?? highestNonFinishedYearInfo?.Year ?? leagueYearNumbers.Max();
        if (!await UserMayDownloadConsolidatedLeagueExportAsync(league, currentUser, relationship.LeagueManager, mostRecentYear))
        {
            return Forbid();
        }

        SystemWideValues systemWideValues = await _interLeagueService.GetSystemWideValues();
        var currentInstant = _clock.GetCurrentInstant();
        var currentDate = currentInstant.ToEasternDate();
        var allTimeStats = await _allTimeStatsService.GetLeagueAllTimeStats(league, currentDate);
        IReadOnlyList<ConsolidatedLeagueYearData> consolidatedLeagueYearData = await _fantasyCriticService.GetConsolidatedLeagueYearData(league);

        var consolidatedLeagueData = new ConsolidatedLeagueDataViewModel(validResult.League, validResult.PlayersInLeague, allTimeStats, systemWideValues, currentDate);

        await using var memoryStream = new MemoryStream();
        using (var zip = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            AddConsolidatedExportZipEntry(zip, "league.json", consolidatedLeagueData);

            foreach (ConsolidatedLeagueYearData yearData in consolidatedLeagueYearData)
            {
                LeagueYear leagueYear = yearData.LeagueYear;
                IReadOnlyList<MasterGameYear> masterGameYears = await _interLeagueService.GetMasterGameYears(leagueYear.Year);
                var masterGameYearDictionary = masterGameYears.ToDictionary(x => x.MasterGame.MasterGameID);

                var yearViewModel = new ConsolidatedLeagueYearViewModel(yearData, systemWideValues, currentInstant, currentDate, masterGameYearDictionary);

                AddConsolidatedExportZipEntry(zip, $"{leagueYear.Year}.json", yearViewModel);
            }
        }

        var sanitizedLeagueName = league.LeagueName.SanitizeForFileName();
        var fileName = $"ConsolidatedLeagueData_{sanitizedLeagueName}.zip";
        return File(memoryStream.ToArray(), "application/zip", fileName);
    }

    [HttpGet]
    [Produces("application/json")]
    [ProducesResponseType<ConsolidatedLeagueYearViewModel>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DownloadConsolidatedLeagueYearData(Guid leagueID, int year)
    {
        var leagueYearRecord = await GetExistingLeagueYear(leagueID, year, ActionProcessingModeBehavior.Allow, RequiredRelationship.InLeague, RequiredYearStatus.Any);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }

        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var league = leagueYear.League;
        var relationship = validResult.Relationship;
        FantasyCriticUser? currentUser = validResult.CurrentUser;
        if (currentUser is null)
        {
            return Unauthorized();
        }

        if (!league.PublicLeague && !relationship.HasPermissionToViewLeague)
        {
            return UnauthorizedOrForbid(validResult.CurrentUser is not null);
        }

        if (!await UserMayDownloadConsolidatedLeagueExportAsync(league, currentUser, relationship.LeagueManager, year))
        {
            return Forbid();
        }

        ConsolidatedLeagueYearData yearData = await _fantasyCriticService.GetConsolidatedLeagueYearData(league, leagueYear);

        SystemWideValues systemWideValues = await _interLeagueService.GetSystemWideValues();
        var currentInstant = _clock.GetCurrentInstant();
        var currentDate = currentInstant.ToEasternDate();
        IReadOnlyList<MasterGameYear> masterGameYears = await _interLeagueService.GetMasterGameYears(leagueYear.Year);
        var masterGameYearDictionary = masterGameYears.ToDictionary(x => x.MasterGame.MasterGameID);

        var yearViewModel = new ConsolidatedLeagueYearViewModel(yearData, systemWideValues, currentInstant, currentDate, masterGameYearDictionary);

        string json = JsonSerializer.Serialize(yearViewModel, ZipExportJsonOptions);
        byte[] bytes = Encoding.UTF8.GetBytes(json);
        string sanitizedLeagueName = league.LeagueName.SanitizeForFileName();
        string fileName = $"{sanitizedLeagueName}_{year}_ConsolidatedYear.json";
        return File(bytes, "application/json", fileName);
    }

    private async Task<bool> UserMayDownloadConsolidatedLeagueExportAsync(League league, FantasyCriticUser currentUser, bool isLeagueManager,
        int yearForActivePlayerCheck)
    {
        if (isLeagueManager)
        {
            return true;
        }

        IReadOnlyList<FantasyCriticUser> activePlayers = await _leagueMemberService.GetActivePlayersForLeagueYear(league, yearForActivePlayerCheck);
        return activePlayers.Any(x => x.Id == currentUser.Id);
    }

    [AllowAnonymous]
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PublisherViewModel>> GetPublisher(Guid id)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisher(id, ActionProcessingModeBehavior.Allow, RequiredRelationship.AllowAnonymous, RequiredYearStatus.Any);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var validResult = publisherRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var league = leagueYear.League;
        var relationship = validResult.Relationship;
        var publisher = validResult.Publisher;

        if (!league.PublicLeague && !relationship.HasPermissionToViewLeague)
        {
            return UnauthorizedOrForbid(validResult.CurrentUser is not null);
        }

        SystemWideValues systemWideValues = await _interLeagueService.GetSystemWideValues();
        var counterPickedByDictionary = GameUtilities.GetCounterPickedByDictionary(leagueYear);

        var currentDate = _clock.GetToday();
        var publisherViewModel = new PublisherViewModel(leagueYear, publisher, currentDate, relationship.InLeague,
            relationship.InvitedToLeague, systemWideValues, counterPickedByDictionary);
        return publisherViewModel;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<LeagueYearSettingsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<LeagueYearSettingsResponse>> GetLeagueYearOptions(Guid leagueID, int year)
    {
        var leagueYearRecord = await GetExistingLeagueYear(leagueID, year, ActionProcessingModeBehavior.Allow, RequiredRelationship.AllowAnonymous, RequiredYearStatus.Any);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var league = leagueYear.League;
        var relationship = validResult.Relationship;

        if (!league.PublicLeague && !relationship.HasPermissionToViewLeague)
        {
            return UnauthorizedOrForbid(validResult.CurrentUser is not null);
        }

        var leagueViewModel = new LeagueYearSettingsResponse(leagueYear);
        return leagueViewModel;
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AcceptInvite([FromBody] AcceptInviteRequest request)
    {
        var leagueRecord = await GetExistingLeague(request.LeagueID, RequiredRelationship.LoggedIn);
        if (leagueRecord.FailedResult is not null)
        {
            return leagueRecord.FailedResult;
        }
        var validResult = leagueRecord.ValidResult!;
        var currentUser = validResult.CurrentUser!;
        var league = validResult.League;

        if (!currentUser.EmailConfirmed)
        {
            return BadRequest();
        }

        Result result = await _leagueMemberService.AcceptInvite(league, currentUser);
        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> JoinWithInviteLink([FromBody] JoinWithInviteLinkRequest request)
    {
        var leagueRecord = await GetExistingLeague(request.LeagueID, RequiredRelationship.LoggedIn);
        if (leagueRecord.FailedResult is not null)
        {
            return leagueRecord.FailedResult;
        }
        var validResult = leagueRecord.ValidResult!;
        var currentUser = validResult.CurrentUser!;
        var league = validResult.League;

        var inviteLink = await _leagueMemberService.GetInviteLinkByInviteCode(request.InviteCode);
        if (inviteLink is null)
        {
            return BadRequest();
        }

        if (inviteLink.League.LeagueID != request.LeagueID)
        {
            return BadRequest();
        }

        var mostRecentYear = await _fantasyCriticService.GetLeagueYear(league.LeagueID, league.Years.Max(x => x.Year));
        if (mostRecentYear is null)
        {
            return BadRequest();
        }

        bool mostRecentYearIsStarted = mostRecentYear.IsAnyDraftStarted;
        if (mostRecentYearIsStarted)
        {
            return BadRequest();
        }

        Result result = await _leagueMemberService.AcceptInviteLink(inviteLink, currentUser);
        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreatePublisher([FromBody] CreatePublisherRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Allow,
            RequiredRelationship.ActiveInYear, RequiredYearStatus.YearNotFinishedNoDraftsStarted);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var currentUser = validResult.CurrentUser!;

        if (string.IsNullOrWhiteSpace(request.PublisherName))
        {
            return BadRequest("You cannot have a blank name.");
        }

        if (leagueYear.IsAnyDraftStarted)
        {
            return BadRequest();
        }

        var publisherForUser = leagueYear.GetUserPublisher(currentUser);
        if (publisherForUser != null)
        {
            return BadRequest("You have already created a publisher for this this league/year.");
        }

        await _publisherService.CreatePublisher(leagueYear, currentUser, request.PublisherName);
        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ChangePublisherName([FromBody] ChangePublisherNameRequest request)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisher(request.PublisherID, ActionProcessingModeBehavior.Allow, RequiredRelationship.BePublisher, RequiredYearStatus.Any);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var validResult = publisherRecord.ValidResult!;
        var publisher = validResult.Publisher;

        if (string.IsNullOrWhiteSpace(request.PublisherName))
        {
            return BadRequest("You cannot have a blank name.");
        }

        await _publisherService.ChangePublisherName(publisher, request.PublisherName);
        return Ok();
    }

    [HttpPost]
    [Authorize("PlusUser")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ChangePublisherIcon([FromBody] ChangePublisherIconRequest request)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisher(request.PublisherID, ActionProcessingModeBehavior.Allow, RequiredRelationship.BePublisher, RequiredYearStatus.Any);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var publisher = publisherRecord.ValidResult!.Publisher;

        await _publisherService.ChangePublisherIcon(publisher, request.PublisherIcon);
        return Ok();
    }

    [HttpPost]
    [Authorize("PlusUser")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ChangePublisherSlogan([FromBody] ChangePublisherSloganRequest request)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisher(request.PublisherID, ActionProcessingModeBehavior.Allow, RequiredRelationship.BePublisher, RequiredYearStatus.Any);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var publisher = publisherRecord.ValidResult!.Publisher;

        await _publisherService.ChangePublisherSlogan(publisher, request.PublisherSlogan);
        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SetAutoDraft([FromBody] SetAutoDraftRequest request)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisher(request.PublisherID, ActionProcessingModeBehavior.Allow,
            RequiredRelationship.BePublisher, RequiredYearStatus.AnyYearNotFinished);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var validResult = publisherRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var publisher = validResult.Publisher;

        var parsedMode = AutoDraftMode.TryFromValue(request.Mode);
        if (parsedMode is null)
        {
            return BadRequest();
        }

        var autoDraftSettings = new AutoDraftSettings(parsedMode, request.OnlyDraftFromWatchlist);
        await _publisherService.SetAutoDraft(publisher, autoDraftSettings);

        var draftComplete = await _draftService.RunAutoDraftAndCheckIfComplete(leagueYear);
        if (draftComplete)
        {
            await _hubContext.Clients.Group(leagueYear.GetGroupName).SendAsync("DraftFinished");
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeclineInvite([FromBody] DeleteInviteRequest request)
    {
        var currentUser = await GetCurrentUserOrThrow();

        LeagueInvite? invite = await _leagueMemberService.GetInvite(request.InviteID);
        if (invite is null)
        {
            return BadRequest();
        }

        if (!string.Equals(invite.EmailAddress, currentUser.Email, StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(403);
        }

        await _leagueMemberService.DeleteInvite(invite);
        return Ok();
    }

    [HttpPost]
    [ProducesResponseType<PickupBidResultViewModel>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PickupBidResultViewModel>> MakePickupBid([FromBody] PickupBidRequest request)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisher(request.PublisherID, ActionProcessingModeBehavior.Ban,
            RequiredRelationship.BePublisher, RequiredYearStatus.YearNotFinishedNoDraftsActive);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var validResult = publisherRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var publisher = validResult.Publisher;

        var masterGame = await _interLeagueService.GetMasterGame(request.MasterGameID);
        if (masterGame is null)
        {
            return BadRequest("That master game does not exist.");
        }

        var activeSpecialAuctions = await _gameAcquisitionService.GetActiveSpecialAuctionsForLeague(leagueYear);
        var publicBiddingGames = await _gameAcquisitionService.GetPublicBiddingGames(leagueYear, activeSpecialAuctions);
        var publicBidResult = _gameAcquisitionService.ValidatePublicBid(leagueYear, masterGame, request.CounterPick, publicBiddingGames, activeSpecialAuctions);
        if (publicBidResult.IsFailure)
        {
            return BadRequest(publicBidResult.Error);
        }

        var gameIsSpecialAuctionGame = activeSpecialAuctions.Any(x => x.MasterGameYear.MasterGame.MasterGameID == request.MasterGameID);
        if (!leagueYear.Options.EnableBids && !gameIsSpecialAuctionGame)
        {
            return BadRequest("This league does not have bids enabled.");
        }

        PublisherGame? conditionalDropPublisherGame = null;
        if (request.ConditionalDropPublisherGameID.HasValue)
        {
            conditionalDropPublisherGame = publisher.GetPublisherGameByPublisherGameID(request.ConditionalDropPublisherGameID.Value);
        }

        ClaimResult bidResult = await _gameAcquisitionService.MakePickupBid(leagueYear, publisher, masterGame, conditionalDropPublisherGame, request.CounterPick, request.BidAmount, request.AllowIneligibleSlot);

        _logger.LogInfoWithContext("Publisher {PublisherName} attempted to place a bid for {GameName} for {BidAmount}", new
        {
            UserId = publisher.User?.UserID,
            DisplayName = publisher.GetUserName(),
            PublisherName = publisher.PublisherName,
            BidAmount = request.BidAmount,
            GameName = masterGame.GameName,
            LeagueYearKey = leagueYear.Key,
            CounterPick = request.CounterPick,
            ConditionalDrop = conditionalDropPublisherGame?.GameName,
            BidPlacedSuccessfully = bidResult.Success,
            BidErrors = bidResult.Errors.Select(x => x.Error)
        });

        var viewModel = new PickupBidResultViewModel(bidResult);

        return viewModel;
    }

    [HttpPost]
    [ProducesResponseType<PickupBidResultViewModel>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PickupBidResultViewModel>> EditPickupBid([FromBody] PickupBidEditRequest request)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisher(request.PublisherID, ActionProcessingModeBehavior.Ban,
            RequiredRelationship.BePublisher, RequiredYearStatus.YearNotFinishedNoDraftsActive);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var validResult = publisherRecord.ValidResult!;
        var publisher = validResult.Publisher;

        var maybeBid = await _gameAcquisitionService.GetPickupBid(request.BidID);
        if (maybeBid is null)
        {
            return BadRequest("That bid does not exist.");
        }

        if (maybeBid.Publisher.PublisherID != publisher.PublisherID)
        {
            return StatusCode(403);
        }

        PublisherGame? conditionalDropPublisherGame = null;
        if (request.ConditionalDropPublisherGameID.HasValue)
        {
            conditionalDropPublisherGame = publisher.GetPublisherGameByPublisherGameID(request.ConditionalDropPublisherGameID.Value);
        }

        ClaimResult bidResult = await _gameAcquisitionService.EditPickupBid(maybeBid, conditionalDropPublisherGame, request.BidAmount, request.AllowIneligibleSlot);

        _logger.LogInfoWithContext("Publisher {PublisherName} attempted to edit their bid for {GameName} for {BidAmount}", new
        {
            UserId = publisher.User?.UserID,
            DisplayName = publisher.GetUserName(),
            PublisherName = publisher.PublisherName,
            BidAmount = request.BidAmount,
            GameName = maybeBid.MasterGame.GameName,
            LeagueYearKey = publisher.LeagueYearKey,
            CounterPick = maybeBid.CounterPick,
            ConditionalDrop = conditionalDropPublisherGame?.GameName,
            BidEditedSuccessfully = bidResult.Success,
            BidErrors = bidResult.Errors.Select(x => x.Error)
        });

        var viewModel = new PickupBidResultViewModel(bidResult);

        return viewModel;
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeletePickupBid([FromBody] PickupBidDeleteRequest request)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisher(request.PublisherID, ActionProcessingModeBehavior.Ban,
            RequiredRelationship.BePublisher, RequiredYearStatus.YearNotFinishedNoDraftsActive);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var validResult = publisherRecord.ValidResult!;
        var publisher = validResult.Publisher;

        var bid = await _gameAcquisitionService.GetPickupBid(request.BidID);
        if (bid is null)
        {
            return BadRequest("That bid does not exist.");
        }

        if (bid.Publisher.PublisherID != publisher.PublisherID)
        {
            return StatusCode(403);
        }

        Result result = await _gameAcquisitionService.RemovePickupBid(bid);
        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        _logger.LogInfoWithContext("Publisher {PublisherName} attempted to delete their bid for {GameName}", new
        {
            UserId = publisher.User?.UserID,
            DisplayName = publisher.GetUserName(),
            PublisherName = publisher.PublisherName,
            GameName = bid.MasterGame.GameName,
            LeagueYearKey = publisher.LeagueYearKey,
            CounterPick = bid.CounterPick,
            ConditionalDrop = bid?.MasterGame.GameName,
            BidDeletedSuccessfully = result.IsSuccess,
        });

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SetBidPriorities([FromBody] BidPriorityOrderRequest request)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisher(request.PublisherID, ActionProcessingModeBehavior.Ban,
            RequiredRelationship.BePublisher, RequiredYearStatus.YearNotFinishedNoDraftsActive);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var validResult = publisherRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var publisher = validResult.Publisher;

        var activeBids = await _gameAcquisitionService.GetActiveAcquisitionBids(leagueYear, publisher);
        if (activeBids.Count != request.BidPriorities.Count)
        {
            return BadRequest();
        }

        List<KeyValuePair<PickupBid, int>> bidPriorities = [];
        for (var index = 0; index < request.BidPriorities.Count; index++)
        {
            var requestBid = request.BidPriorities[index];
            var activeBid = activeBids.SingleOrDefault(x => x.BidID == requestBid);
            if (activeBid is null)
            {
                return BadRequest();
            }

            bidPriorities.Add(new KeyValuePair<PickupBid, int>(activeBid, index + 1));
        }

        Result result = await _publisherService.SetBidPriorityOrder(bidPriorities);
        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType<PlayerClaimResultViewModel>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PlayerClaimResultViewModel>> DraftGame([FromBody] DraftGameRequest request)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisher(request.PublisherID, ActionProcessingModeBehavior.Allow, RequiredRelationship.BePublisher, RequiredYearStatus.ActiveDraft);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var validResult = publisherRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var publisher = validResult.Publisher;

        var draftStatus = DraftFunctions.GetDraftStatus(leagueYear);
        if (draftStatus is null)
        {
            return BadRequest("Draft is not active.");
        }

        if (!draftStatus.NextDraftPublisher.Equals(publisher))
        {
            return BadRequest("It is not your turn to draft.");
        }

        MasterGame? masterGame = null;
        if (request.MasterGameID.HasValue)
        {
            masterGame = await _interLeagueService.GetMasterGame(request.MasterGameID.Value);
        }

        if (draftStatus.DraftPhase.Equals(DraftPhase.StandardGames))
        {
            if (request.CounterPick)
            {
                return BadRequest("Not drafting counterPicks now.");
            }
        }

        if (draftStatus.DraftPhase.Equals(DraftPhase.CounterPicks))
        {
            if (!request.CounterPick)
            {
                return BadRequest("Not drafting standard games now.");
            }
        }

        ClaimGameDomainRequest domainRequest = new ClaimGameDomainRequest(ClaimType.Drafting, leagueYear, publisher, request.GameName, request.CounterPick, false, false, false, masterGame,
            draftStatus.RoundNumber, draftStatus.OverallPickNumber);

        var draftResult = await _draftService.DraftGame(domainRequest, draftStatus.Draft, false, request.AllowIneligibleSlot);
        var viewModel = new PlayerClaimResultViewModel(draftResult.Result);

        if (draftResult.Result.Success)
        {
            await PushDraftMessages(draftResult.AuthDraftResult.UpdatedLeagueYear, draftResult.DraftComplete);
        }

        return viewModel;
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> FollowLeague([FromBody] FollowLeagueRequest request)
    {
        var leagueRecord = await GetExistingLeague(request.LeagueID, RequiredRelationship.LoggedIn);
        if (leagueRecord.FailedResult is not null)
        {
            return leagueRecord.FailedResult;
        }
        var validResult = leagueRecord.ValidResult!;
        var currentUser = validResult.CurrentUser!;
        var league = validResult.League;

        Result result = await _fantasyCriticService.FollowLeague(league, currentUser);
        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UnfollowLeague([FromBody] FollowLeagueRequest request)
    {
        var leagueRecord = await GetExistingLeague(request.LeagueID, RequiredRelationship.LoggedIn);
        if (leagueRecord.FailedResult is not null)
        {
            return leagueRecord.FailedResult;
        }
        var validResult = leagueRecord.ValidResult!;
        var currentUser = validResult.CurrentUser!;
        var league = validResult.League;

        Result result = await _fantasyCriticService.UnfollowLeague(league, currentUser);
        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok();
    }

    [HttpGet]
    public async Task<ActionResult<GameNewsViewModel>> MyGameNews()
    {
        var currentUser = await GetCurrentUserOrThrow();
        var currentDate = _clock.GetToday();

        var myGameNews = await _publisherService.GetMyGameNews(currentUser);
        var myGameNewsSet = MyGameNewsSet.BuildMyGameNews(myGameNews, currentDate, 50);
        var myGameNewsViewModel = new GameNewsViewModel(myGameNewsSet, currentDate);
        return myGameNewsViewModel;
    }

    [HttpGet]
    [ProducesResponseType<List<PossibleMasterGameYearViewModel>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<PossibleMasterGameYearViewModel>>> PossibleMasterGames(string gameName, int year, Guid leagueID)
    {
        var leagueYearRecord = await GetExistingLeagueYear(leagueID, year, ActionProcessingModeBehavior.Allow, RequiredRelationship.ActiveInYear, RequiredYearStatus.Any);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var currentUser = validResult.CurrentUser!;

        var userPublisher = leagueYear.GetUserPublisher(currentUser);
        var currentDate = _clock.GetToday();
        var matchingGames = await _gameSearchingService.SearchGames(gameName, leagueYear, userPublisher);
        var viewModels = matchingGames.Select(x => new PossibleMasterGameYearViewModel(x, currentDate)).Take(50).ToList();

        return viewModels;
    }

    [HttpGet]
    [ProducesResponseType<List<PossibleMasterGameYearViewModel>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<PossibleMasterGameYearViewModel>>> TopAvailableGames(int year, Guid leagueID, Guid publisherID, string? slotInfo)
    {
        var leagueYearRecord = await GetExistingLeagueYear(leagueID, year, ActionProcessingModeBehavior.Allow, RequiredRelationship.ActiveInYear, RequiredYearStatus.Any);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;

        var publisher = leagueYear.Publishers.SingleOrDefault(x => x.PublisherID == publisherID);
        if (publisher is null)
        {
            return BadRequest();
        }

        IReadOnlyList<PossibleMasterGameYear> topAvailableGames;
        if (slotInfo is not null)
        {
            string slotInfoJSON = Encoding.UTF8.GetString(Convert.FromBase64String(slotInfo));
            PublisherSingleSlotRequirementsViewModel? slotInfoObject = JsonSerializer.Deserialize<PublisherSingleSlotRequirementsViewModel>(slotInfoJSON, FantasyCriticJsonOptions.Default);

            if (slotInfoObject is null)
            {
                return BadRequest();
            }
            var tagDictionary = await _interLeagueService.GetMasterGameTagDictionary();
            var leagueTagRequirements = slotInfoObject.GetLeagueTagStatus(tagDictionary);
            topAvailableGames = await _gameSearchingService.GetTopAvailableGamesForSlot(leagueYear, publisher, leagueTagRequirements);
        }
        else
        {
            topAvailableGames = await _gameSearchingService.GetTopAvailableGames(leagueYear, publisher);
        }

        var currentDate = _clock.GetToday();
        var viewModels = topAvailableGames.Select(x => new PossibleMasterGameYearViewModel(x, currentDate)).Take(100).ToList();

        return viewModels;
    }

    [HttpGet]
    [ProducesResponseType<List<PossibleMasterGameYearViewModel>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<PossibleMasterGameYearViewModel>>> ThisWeeksPublicBiddingGames(int year, Guid leagueID, Guid publisherID)
    {
        var leagueYearRecord = await GetExistingLeagueYear(leagueID, year, ActionProcessingModeBehavior.Allow, RequiredRelationship.ActiveInYear, RequiredYearStatus.Any);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;

        var publisher = leagueYear.Publishers.SingleOrDefault(x => x.PublisherID == publisherID);
        if (publisher is null)
        {
            return BadRequest();
        }

        var publicBiddingMasterGameYears = await _gameSearchingService.GetPublicBiddingAvailableGames(leagueYear, publisher);

        var currentDate = _clock.GetToday();
        var viewModels = publicBiddingMasterGameYears.Select(x => new PossibleMasterGameYearViewModel(x, currentDate)).Take(100).ToList();

        return viewModels;
    }

    [HttpGet]
    [ProducesResponseType<List<PublisherGameViewModel>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<PublisherGameViewModel>>> PossibleCounterPicks(Guid publisherID)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisher(publisherID, ActionProcessingModeBehavior.Allow, RequiredRelationship.ActiveInYear, RequiredYearStatus.Any);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var validResult = publisherRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var publisher = validResult.Publisher;

        var availableCounterPicks = _draftService.GetAvailableCounterPicks(leagueYear, publisher, leagueYear.ActiveDraft);
        var currentDate = _clock.GetToday();
        var viewModels = availableCounterPicks
            .Select(x =>
                {
                    var publisherOfGame = leagueYear.GetPublisherByID(x.PublisherID);
                    var publisherGameViewModel = new PublisherGameViewModel(x, leagueYear, currentDate, publisherOfGame!, null, false);
                    return publisherGameViewModel;
                })
            .OrderBy(x => x.GameName).ToList();

        return viewModels;
    }

    [HttpPost]
    [ProducesResponseType<DropGameResultViewModel>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<DropGameResultViewModel>> MakeDropRequest([FromBody] DropGameRequestRequest request)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisherGame(request.PublisherID, request.PublisherGameID, ActionProcessingModeBehavior.Ban,
            RequiredRelationship.BePublisher, RequiredYearStatus.YearNotFinishedNoDraftsActive);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var validResult = publisherRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var publisher = validResult.Publisher;
        var publisherGame = validResult.PublisherGame;

        if (leagueYear.Options.UnrestrictedReleaseStatusDroppableGames == 0
            && leagueYear.Options.WillNotReleaseDroppableGames == 0
            && leagueYear.Options.WillReleaseDroppableGames == 0
            && !leagueYear.Options.GrantSuperDrops)
        {
            return BadRequest("This league does not support drops.");
        }

        DropResult dropResult = await _gameAcquisitionService.MakeDropRequest(leagueYear, publisher, publisherGame, false);

        _logger.LogInfoWithContext("Publisher {PublisherName} attempted to place a drop for {GameName}", new
        {
            UserId = publisher.User?.UserID,
            DisplayName = publisher.GetUserName(),
            PublisherName = publisher.PublisherName,
            GameName = publisherGame.MasterGame?.MasterGame.GameName ?? publisherGame.GameName,
            LeagueYearKey = leagueYear.Key,
            DropPlacedSuccessfully = dropResult.Result.IsSuccess,
            DropError = dropResult.Result.IsFailure ? dropResult.Result.Error : null
        });

        var viewModel = new DropGameResultViewModel(dropResult);

        return viewModel;
    }

    [HttpPost]
    [ProducesResponseType<DropGameResultViewModel>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<DropGameResultViewModel>> UseSuperDrop([FromBody] DropGameRequestRequest request)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisherGame(request.PublisherID, request.PublisherGameID, ActionProcessingModeBehavior.Ban,
            RequiredRelationship.BePublisher, RequiredYearStatus.YearNotFinishedNoDraftsActive);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var validResult = publisherRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var publisher = validResult.Publisher;
        var publisherGame = validResult.PublisherGame;

        DropResult dropResult = await _gameAcquisitionService.UseSuperDrop(leagueYear, publisher, publisherGame);

        if (dropResult.Result.IsSuccess)
        {
            await _discordPushService.SendSuperDropUsedMessage(publisherGame, leagueYear, publisher);
        }

        var viewModel = new DropGameResultViewModel(dropResult);

        return viewModel;
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteDropRequest([FromBody] DropGameRequestDeleteRequest request)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisher(request.PublisherID, ActionProcessingModeBehavior.Ban,
            RequiredRelationship.BePublisher, RequiredYearStatus.YearNotFinishedNoDraftsActive);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var validResult = publisherRecord.ValidResult!;
        var publisher = validResult.Publisher;

        var dropRequest = await _gameAcquisitionService.GetDropRequest(request.DropRequestID);
        if (dropRequest is null)
        {
            return BadRequest("That drop request does not exist.");
        }

        if (dropRequest.Publisher.PublisherID != publisher.PublisherID)
        {
            return StatusCode(403);
        }

        Result result = await _gameAcquisitionService.RemoveDropRequest(dropRequest);

        _logger.LogInfoWithContext("Publisher {PublisherName} attempted to delete a drop for {GameName}", new
        {
            UserId = publisher.User?.UserID,
            DisplayName = publisher.GetUserName(),
            PublisherName = publisher.PublisherName,
            GameName = dropRequest.MasterGame.GameName,
            LeagueYearKey = publisher.LeagueYearKey,
            DropDeletedSuccessfully = result.IsSuccess,
            DropError = result.IsFailure ? result.Error : null
        });

        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok();
    }

    [HttpGet("{publisherID}")]
    [ProducesResponseType<List<PossibleMasterGameYearViewModel>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<PossibleMasterGameYearViewModel>>> CurrentQueuedGameYears(Guid publisherID, Guid? otherPublisherID)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisher(publisherID, ActionProcessingModeBehavior.Allow, RequiredRelationship.BePublisher, RequiredYearStatus.Any);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }

        var validResult = publisherRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var publisher = validResult.Publisher;

        IReadOnlyList<QueuedGame> queuedGames;
        if (otherPublisherID.HasValue)
        {
            var otherPublisherRecord = await GetExistingLeagueYearAndPublisher(otherPublisherID.Value, ActionProcessingModeBehavior.Allow, RequiredRelationship.BePublisher, RequiredYearStatus.Any);
            if (otherPublisherRecord.FailedResult is not null)
            {
                return otherPublisherRecord.FailedResult;
            }

            queuedGames = await _publisherService.GetQueuedGames(otherPublisherRecord.ValidResult!.Publisher);
        }
        else
        {
            queuedGames = await _publisherService.GetQueuedGames(publisher);
        }

        var currentDate = _clock.GetToday();
        var queuedPossibleGames = await _gameSearchingService.GetQueuedPossibleGames(leagueYear, publisher, queuedGames);
        var viewModels = queuedPossibleGames.Select(x => new PossibleMasterGameYearViewModel(x, currentDate)).Take(100).ToList();

        return viewModels;
    }

    [HttpPost]
    [ProducesResponseType<QueueResultViewModel>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<QueueResultViewModel>> AddGameToQueue([FromBody] AddGameToQueueRequest request)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisher(request.PublisherID, ActionProcessingModeBehavior.Allow, RequiredRelationship.BePublisher, RequiredYearStatus.AnyYearNotFinished);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var validResult = publisherRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var publisher = validResult.Publisher;

        MasterGame? masterGame = await _interLeagueService.GetMasterGame(request.MasterGameID);
        if (masterGame is null)
        {
            return BadRequest("That master game does not exist.");
        }

        ClaimResult bidResult = await _gameAcquisitionService.QueueGame(leagueYear, publisher, masterGame);
        var viewModel = new QueueResultViewModel(bidResult);

        return viewModel;
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteQueuedGame([FromBody] QueuedGameDeleteRequest request)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisher(request.PublisherID, ActionProcessingModeBehavior.Allow, RequiredRelationship.BePublisher, RequiredYearStatus.AnyYearNotFinished);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var validResult = publisherRecord.ValidResult!;
        var publisher = validResult.Publisher;

        var queuedGames = await _publisherService.GetQueuedGames(publisher);
        var thisQueuedGame = queuedGames.SingleOrDefault(x => x.MasterGame.MasterGameID == request.MasterGameID);
        if (thisQueuedGame is null)
        {
            return BadRequest();
        }

        await _gameAcquisitionService.RemoveQueuedGame(thisQueuedGame);

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SetQueueRankings([FromBody] QueueRankingRequest request)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisher(request.PublisherID, ActionProcessingModeBehavior.Allow, RequiredRelationship.BePublisher, RequiredYearStatus.AnyYearNotFinished);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var validResult = publisherRecord.ValidResult!;
        var publisher = validResult.Publisher;

        var queuedGames = await _publisherService.GetQueuedGames(publisher);
        if (queuedGames.Count != request.QueueRanks.Count)
        {
            return BadRequest();
        }

        List<KeyValuePair<QueuedGame, int>> queueRanks = [];
        for (var index = 0; index < request.QueueRanks.Count; index++)
        {
            var requestQueuedGame = request.QueueRanks[index];
            var activeQueuedGame = queuedGames.SingleOrDefault(x => x.MasterGame.MasterGameID == requestQueuedGame);
            if (activeQueuedGame is null)
            {
                return BadRequest();
            }

            queueRanks.Add(new KeyValuePair<QueuedGame, int>(activeQueuedGame, index + 1));
        }

        Result result = await _publisherService.SetQueueRankings(queueRanks);
        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SetQueuedGameNotes([FromBody] SetQueuedGameNotesRequest request)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisher(request.PublisherID, ActionProcessingModeBehavior.Allow, RequiredRelationship.BePublisher, RequiredYearStatus.AnyYearNotFinished);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var validResult = publisherRecord.ValidResult!;
        var publisher = validResult.Publisher;

        var queuedGames = await _publisherService.GetQueuedGames(publisher);
        var thisQueuedGame = queuedGames.SingleOrDefault(x => x.MasterGame.MasterGameID == request.MasterGameID);
        if (thisQueuedGame is null)
        {
            return BadRequest();
        }

        Result result = await _publisherService.SetQueuedGameNotes(thisQueuedGame, request.Notes);
        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ReorderPublisherGames([FromBody] ReorderPublisherGamesRequest request)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisher(request.PublisherID, ActionProcessingModeBehavior.Ban, RequiredRelationship.BePublisher, RequiredYearStatus.AnyYearNotFinished);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var validResult = publisherRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var publisher = validResult.Publisher;

        var desiredSlotStates = MapDesiredSlotStates(request.SlotStates, leagueYear, publisher);
        if (desiredSlotStates.IsFailure)
        {
            return BadRequest(desiredSlotStates.Error);
        }

        var reorderResult = await _publisherService.ReorderPublisherGames(leagueYear, publisher, desiredSlotStates.Value);
        if (reorderResult.IsFailure)
        {
            return BadRequest(reorderResult.Error);
        }

        await _fantasyCriticService.UpdatePublisherGameCalculatedStats(leagueYear);

        return Ok();
    }

    private static Result<IReadOnlyDictionary<LeagueSlot, PublisherGame?>> MapDesiredSlotStates(Dictionary<int, Guid?> requestedSlotStates, LeagueYear leagueYear, Publisher publisher)
    {
        //For the time being, only standard games can move slots
        var standardSlotsByNumber = leagueYear.Options.LeagueSlots.Where(x => !x.CounterPick).ToDictionary(x => x.SlotNumber);
        var standardGamesByID = publisher.PublisherGames.Where(x => !x.CounterPick).ToDictionary(x => x.PublisherGameID);

        //The request must be a complete rearrangement: every standard slot, and every standard game exactly once.
        var requestedGameIDs = requestedSlotStates.Values.Where(x => x.HasValue).Select(x => x!.Value).ToList();
        bool coversEverySlot = requestedSlotStates.Keys.ToHashSet().SetEquals(standardSlotsByNumber.Keys);
        bool placesEveryGameOnce = requestedGameIDs.Count == standardGamesByID.Count && requestedGameIDs.ToHashSet().SetEquals(standardGamesByID.Keys);
        if (!coversEverySlot || !placesEveryGameOnce)
        {
            return Result.Failure<IReadOnlyDictionary<LeagueSlot, PublisherGame?>>("Invalid movement. Please refresh the page and try again.");
        }

        Dictionary<LeagueSlot, PublisherGame?> slotStates = requestedSlotStates.ToDictionary(
            x => standardSlotsByNumber[x.Key],
            x => x.Value.HasValue ? standardGamesByID[x.Value.Value] : null);
        return Result.Success<IReadOnlyDictionary<LeagueSlot, PublisherGame?>>(slotStates);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SetArchiveStatus([FromBody] SetArchiveStatusRequest request)
    {
        var leagueRecord = await GetExistingLeague(request.LeagueID, RequiredRelationship.InLeague);
        if (leagueRecord.FailedResult is not null)
        {
            return leagueRecord.FailedResult;
        }
        var validResult = leagueRecord.ValidResult!;
        var currentUser = validResult.CurrentUser!;
        var league = validResult.League;

        await _leagueMemberService.SetArchiveStatusForUser(league, request.Archive, currentUser);

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DismissManagerMessage([FromBody] DismissManagerMessageRequest request)
    {
        var currentUser = await GetCurrentUserOrThrow();

        Result result = await _fantasyCriticService.DismissManagerMessage(request.MessageID, currentUser.Id);
        if (result.IsFailure)
        {
            return BadRequest();
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ProposeTrade([FromBody] ProposeTradeRequest request)
    {
        var publisherRecord = await GetExistingLeagueYearAndPublisher(request.ProposerPublisherID, ActionProcessingModeBehavior.Allow,
            RequiredRelationship.BePublisher, RequiredYearStatus.YearNotFinishedNoDraftsActive);
        if (publisherRecord.FailedResult is not null)
        {
            return publisherRecord.FailedResult;
        }
        var validResult = publisherRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var publisher = validResult.Publisher;

        Result result = await _tradeService.ProposeTrade(leagueYear, publisher, request.CounterPartyPublisherID, request.ProposerPublisherGameIDs,
            request.CounterPartyPublisherGameIDs, request.ProposerBudgetSendAmount, request.CounterPartyBudgetSendAmount, request.Message);
        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RescindTrade([FromBody] BasicTradeRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Allow,
            RequiredRelationship.ActiveInYear, RequiredYearStatus.YearNotFinishedNoDraftsActive);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var currentUser = validResult.CurrentUser!;

        var trade = await _tradeService.GetTrade(request.TradeID);
        if (trade is null)
        {
            return BadRequest();
        }

        bool userIsProposer = (currentUser.Id == trade.Proposer.User?.Id);
        if (!userIsProposer)
        {
            return StatusCode(403);
        }

        Result result = await _tradeService.RescindTrade(trade);
        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AcceptTrade([FromBody] BasicTradeRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Allow,
            RequiredRelationship.ActiveInYear, RequiredYearStatus.YearNotFinishedNoDraftsActive);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var currentUser = validResult.CurrentUser!;

        var trade = await _tradeService.GetTrade(request.TradeID);
        if (trade is null)
        {
            return BadRequest();
        }

        bool userIsCounterParty = (currentUser.Id == trade.CounterParty.User?.Id);
        if (!userIsCounterParty)
        {
            return StatusCode(403);
        }

        Result result = await _tradeService.AcceptTrade(trade);
        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RejectTrade([FromBody] BasicTradeRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Allow,
            RequiredRelationship.ActiveInYear, RequiredYearStatus.YearNotFinishedNoDraftsActive);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var currentUser = validResult.CurrentUser!;

        var trade = await _tradeService.GetTrade(request.TradeID);
        if (trade is null)
        {
            return BadRequest();
        }

        bool userIsCounterParty = (currentUser.Id == trade.CounterParty.User?.Id);
        if (!userIsCounterParty)
        {
            return StatusCode(403);
        }

        Result result = await _tradeService.RejectTradeByCounterParty(trade);
        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> VoteOnTrade([FromBody] TradeVoteRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Allow,
            RequiredRelationship.ActiveInYear, RequiredYearStatus.YearNotFinishedNoDraftsActive);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var currentUser = validResult.CurrentUser!;

        var trade = await _tradeService.GetTrade(request.TradeID);
        if (trade is null)
        {
            return BadRequest();
        }

        if (trade.IsPrivateProposal())
        {
            return StatusCode(403);
        }

        if (trade.InvolvesDisconnectedPublisher())
        {
            return BadRequest("That trade is no longer valid as it involves a disconnected publisher.");
        }

        var validUserIDs = leagueYear.Publishers.Where(x => x.User is not null).Select(x => x.User!.Id).Except(new List<Guid>()
            {trade.Proposer.User!.Id, trade.CounterParty.User!.Id}).ToHashSet();
        bool userIsInLeagueButNotInTrade = validUserIDs.Contains(currentUser.Id);
        if (!userIsInLeagueButNotInTrade)
        {
            return StatusCode(403);
        }

        Result result = await _tradeService.VoteOnTrade(trade, currentUser, request.Approved, request.Comment);
        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteTradeVote([FromBody] BasicTradeRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Allow,
            RequiredRelationship.ActiveInYear, RequiredYearStatus.YearNotFinishedNoDraftsActive);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var currentUser = validResult.CurrentUser!;

        var trade = await _tradeService.GetTrade(request.TradeID);
        if (trade is null)
        {
            return BadRequest();
        }

        if (trade.IsPrivateProposal())
        {
            return StatusCode(403);
        }

        if (trade.InvolvesDisconnectedPublisher())
        {
            return BadRequest("That trade is no longer valid as it involves a disconnected publisher.");
        }

        var validUserIDs = leagueYear.Publishers.Where(x => x.User is not null).Select(x => x.User!.Id).Except(new List<Guid>()
            {trade.Proposer.User!.Id, trade.CounterParty.User!.Id}).ToHashSet();
        bool userIsInLeagueButNotInTrade = validUserIDs.Contains(currentUser.Id);
        if (!userIsInLeagueButNotInTrade)
        {
            return StatusCode(403);
        }

        Result result = await _tradeService.DeleteTradeVote(trade, currentUser);
        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok();
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<List<TradeViewModel>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<TradeViewModel>>> TradeHistory(Guid leagueID, int year)
    {
        var leagueYearRecord = await GetExistingLeagueYear(leagueID, year, ActionProcessingModeBehavior.Allow, RequiredRelationship.AllowAnonymous, RequiredYearStatus.Any);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var league = leagueYear.League;
        var relationship = validResult.Relationship;

        if (!league.PublicLeague && !relationship.HasPermissionToViewLeague)
        {
            return UnauthorizedOrForbid(validResult.CurrentUser is not null);
        }

        var currentDate = _clock.GetToday();
        var trades = await _tradeService.GetTradesForLeague(leagueYear);
        var inactiveTrades = trades.Where(x => x.IsVisibleInLeagueHistory());
        var viewModels = inactiveTrades.Select(x => new TradeViewModel(x, currentDate));
        return viewModels.ToList();
    }

    private static void AddConsolidatedExportZipEntry<T>(ZipArchive zip, string entryName, T payload)
    {
        ZipArchiveEntry entry = zip.CreateEntry(entryName);
        using Stream entryStream = entry.Open();
        using var writer = new StreamWriter(entryStream, Encoding.UTF8);
        string json = JsonSerializer.Serialize(payload, ZipExportJsonOptions);
        writer.Write(json);
    }

    private static IReadOnlyList<SingleGameNewsViewModel> BuildLeagueGameNewsViewModel(LeagueYear leagueYear, LocalDate currentDate, IReadOnlyList<IGrouping<MasterGameYear, PublisherGame>> gameNews)
    {
        var publishers = leagueYear.Publishers.Select(x => new LeagueYearPublisherPair(leagueYear, x)).ToList();
        var publisherLists = GameNewsFunctions.GetLeagueYearPublisherLists(publishers, gameNews);
        return publisherLists.Select(l => new SingleGameNewsViewModel(l.Key, l.Value, false, currentDate)).ToList();
    }
}
