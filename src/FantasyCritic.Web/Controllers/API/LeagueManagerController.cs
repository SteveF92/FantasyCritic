using FantasyCritic.Lib.DependencyInjection;
using FantasyCritic.Lib.Discord;
using FantasyCritic.Lib.Domain.Draft;
using FantasyCritic.Lib.Domain.Requests;
using FantasyCritic.Lib.Domain.Results;
using FantasyCritic.Lib.Extensions;
using FantasyCritic.Lib.Identity;
using FantasyCritic.Lib.Services;
using FantasyCritic.Web.Helpers;
using FantasyCritic.Web.Hubs;
using FantasyCritic.Web.Models.Requests.League.Trades;
using FantasyCritic.Web.Models.Requests.LeagueManager;
using FantasyCritic.Web.Models.Requests.Shared;
using FantasyCritic.Web.Models.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace FantasyCritic.Web.Controllers.API;

[Route("api/[controller]/[action]")]
[Authorize]
public class LeagueManagerController : BaseLeagueController
{
    private readonly DraftService _draftService;
    private readonly PublisherService _publisherService;
    private readonly IClock _clock;
    private readonly IHubContext<UpdateHub> _hubContext;
    private readonly EmailSendingService _emailSendingService;
    private readonly GameAcquisitionService _gameAcquisitionService;
    private readonly TradeService _tradeService;
    private readonly EnvironmentConfiguration _environmentConfiguration;

    public LeagueManagerController(FantasyCriticUserManager userManager, FantasyCriticService fantasyCriticService, InterLeagueService interLeagueService,
        LeagueMemberService leagueMemberService, DraftService draftService, PublisherService publisherService, IClock clock, IHubContext<UpdateHub> hubContext,
        EmailSendingService emailSendingService, GameAcquisitionService gameAcquisitionService, TradeService tradeService, ConferenceService conferenceService,
        DiscordPushService discordPushService, EnvironmentConfiguration environmentConfiguration)
        : base(userManager, fantasyCriticService, interLeagueService, leagueMemberService, conferenceService, discordPushService, hubContext)
    {
        _draftService = draftService;
        _publisherService = publisherService;
        _clock = clock;
        _hubContext = hubContext;
        _emailSendingService = emailSendingService;
        _gameAcquisitionService = gameAcquisitionService;
        _tradeService = tradeService;
        _environmentConfiguration = environmentConfiguration;
    }

    [HttpPost]
    [ProducesResponseType<Guid>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Guid>> CreateLeague([FromBody] CreateLeagueRequest request)
    {
        var currentUser = await GetCurrentUserOrThrow();

        var supportedYears = await _interLeagueService.GetSupportedYears();
        var selectedSupportedYear = supportedYears.SingleOrDefault(x => x.Year == request.LeagueYearSettings.Year);
        if (selectedSupportedYear is null)
        {
            return BadRequest("That year is not supported.");
        }

        var userIsBetaUser = await _userManager.IsInRoleAsync(currentUser, "BetaTester");
        bool yearIsOpen = selectedSupportedYear.OpenForCreation || (userIsBetaUser && selectedSupportedYear.OpenForBetaUsers);
        if (!yearIsOpen)
        {
            return BadRequest("That year is not open for creating new leagues.");
        }

        var tagDictionary = await _interLeagueService.GetMasterGameTagDictionary();
        var domainRequest = request.ToDomain(currentUser, tagDictionary);
        if (domainRequest.IsFailure)
        {
            return BadRequest(domainRequest.Error);
        }

        var league = await _fantasyCriticService.CreateLeague(domainRequest.Value);
        if (league.IsFailure)
        {
            return BadRequest(league.Error);
        }

        return league.Value.LeagueID;
    }

    [HttpGet("{id}")]
    [ProducesResponseType<List<int>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<int>>> AvailableYears(Guid id)
    {
        var leagueRecord = await GetExistingLeague(id, RequiredRelationship.LeagueManager);
        if (leagueRecord.FailedResult is not null)
        {
            return leagueRecord.FailedResult;
        }
        var validResult = leagueRecord.ValidResult!;

        var availableYears = await GetYearsLeagueCanStart(validResult.League, validResult.CurrentUser!);
        return availableYears.ToList();
    }

    [HttpGet("{id}")]
    [ProducesResponseType<NewLeagueYearStartingPointResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<NewLeagueYearStartingPointResponse>> NewLeagueYearStartingPoint(Guid id)
    {
        var leagueRecord = await GetExistingLeague(id, RequiredRelationship.LeagueManager);
        if (leagueRecord.FailedResult is not null)
        {
            return leagueRecord.FailedResult;
        }
        var validResult = leagueRecord.ValidResult!;
        var league = validResult.League;

        if (league.ConferenceID.HasValue)
        {
            return BadRequest("This league is part of a conference. The conference manager must add the new year via the conference controls.");
        }

        var availableYears = await GetYearsLeagueCanStart(league, validResult.CurrentUser!);
        if (!availableYears.Any())
        {
            return BadRequest();
        }

        var mostRecentLeagueYear = await GetMostRecentLeagueYear(league);
        return new NewLeagueYearStartingPointResponse(mostRecentLeagueYear, availableYears.Max());
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> StartNewLeagueYear([FromBody] StartNewLeagueYearRequest request)
    {
        var leagueRecord = await GetExistingLeague(request.LeagueID, RequiredRelationship.LeagueManager);
        if (leagueRecord.FailedResult is not null)
        {
            return leagueRecord.FailedResult;
        }
        var validResult = leagueRecord.ValidResult!;
        var league = validResult.League;
        var year = request.LeagueYearSettings.Year;

        if (league.Years.Any(x => x.Year == year))
        {
            return BadRequest();
        }

        if (league.ConferenceID.HasValue)
        {
            return BadRequest("This league is part of a conference. The conference manager must add the new year via the conference controls.");
        }

        var availableYears = await GetYearsLeagueCanStart(league, validResult.CurrentUser!);
        if (!availableYears.Contains(year))
        {
            return BadRequest("That year is not open for league creation.");
        }

        var tagDictionary = await _interLeagueService.GetMasterGameTagDictionary();
        var domainRequest = request.ToDomain(tagDictionary);
        if (domainRequest.IsFailure)
        {
            return BadRequest(domainRequest.Error);
        }

        var mostRecentLeagueYear = await GetMostRecentLeagueYear(league);
        var result = await _fantasyCriticService.StartNewLeagueYear(league, domainRequest.Value, mostRecentLeagueYear);
        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok();
    }

    private async Task<IReadOnlyList<int>> GetYearsLeagueCanStart(League league, FantasyCriticUser currentUser)
    {
        var supportedYears = await _interLeagueService.GetSupportedYears();
        var userIsBetaUser = await _userManager.IsInRoleAsync(currentUser, "BetaTester");
        var leagueYears = league.Years.Select(x => x.Year).ToHashSet();
        return supportedYears
            .Where(x => x.OpenForCreation || (userIsBetaUser && x.OpenForBetaUsers))
            .Select(x => x.Year)
            .Where(x => !leagueYears.Contains(x))
            .ToList();
    }

    private async Task<LeagueYear> GetMostRecentLeagueYear(League league)
    {
        if (!league.Years.Any())
        {
            throw new Exception("League has no initial year.");
        }

        var mostRecentYear = league.Years.Max(x => x.Year);
        var mostRecentLeagueYear = await _fantasyCriticService.GetLeagueYear(league.LeagueID, mostRecentYear);
        if (mostRecentLeagueYear is null)
        {
            throw new Exception("Most recent league year could not be found");
        }

        return mostRecentLeagueYear;
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AddNewLeagueYear([FromBody] NewLeagueYearRequest request)
    {
        var leagueRecord = await GetExistingLeague(request.LeagueID, RequiredRelationship.LeagueManager);
        if (leagueRecord.FailedResult is not null)
        {
            return leagueRecord.FailedResult;
        }
        var validResult = leagueRecord.ValidResult!;
        var currentUser = validResult.CurrentUser!;
        var league = validResult.League;

        if (league.Years.Any(x => x.Year == request.Year))
        {
            return BadRequest();
        }

        if (league.ConferenceID.HasValue)
        {
            return BadRequest("This league is part of a conference. The conference manager must add the new year via the conference controls.");
        }

        var supportedYears = await _interLeagueService.GetSupportedYears();
        var selectedSupportedYear = supportedYears.SingleOrDefault(x => x.Year == request.Year);
        if (selectedSupportedYear is null)
        {
            return BadRequest("That year is not open for league creation.");
        }

        var userIsBetaUser = await _userManager.IsInRoleAsync(currentUser, "BetaTester");
        bool yearIsOpen = selectedSupportedYear.OpenForCreation || (userIsBetaUser && selectedSupportedYear.OpenForBetaUsers);
        if (!yearIsOpen)
        {
            return BadRequest();
        }

        if (!league.Years.Any())
        {
            throw new Exception("League has no initial year.");
        }

        var mostRecentYear = league.Years.Max(x => x.Year);
        var mostRecentLeagueYear = await _fantasyCriticService.GetLeagueYear(league.LeagueID, mostRecentYear);
        if (mostRecentLeagueYear is null)
        {
            throw new Exception("Most recent league year could not be found");
        }

        var updatedOptions = mostRecentLeagueYear.Options.CopyForNewLeagueYear(request.Year);
        await _fantasyCriticService.AddNewLeagueYear(league, request.Year, updatedOptions, mostRecentLeagueYear);

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ChangeLeagueOptions([FromBody] ChangeLeagueOptionsRequest request)
    {
        var leagueRecord = await GetExistingLeague(request.LeagueID, RequiredRelationship.LeagueManager);
        if (leagueRecord.FailedResult is not null)
        {
            return leagueRecord.FailedResult;
        }
        var validResult = leagueRecord.ValidResult!;
        var league = validResult.League;

        if (string.IsNullOrWhiteSpace(request.LeagueName))
        {
            return BadRequest("You cannot have a blank league name.");
        }

        bool currentlyAffectsStats = !(league.TestLeague || league.CustomRulesLeague);
        bool requestedToAffectStats = !(request.TestLeague || request.CustomRulesLeague);
        if (!currentlyAffectsStats && requestedToAffectStats)
        {
            return BadRequest("You cannot convert a league from a league that does not affect the site's stats into one that does. Contact us for assistance if you believe this is a special case.");
        }

        await _fantasyCriticService.ChangeLeagueOptions(league, request.LeagueName, request.PublicLeague, request.TestLeague, request.CustomRulesLeague);
        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> EditLeagueYearSettings([FromBody] EditLeagueYearRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Ban, RequiredRelationship.LeagueManager, RequiredYearStatus.AnyYearNotFinished);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;

        var tagDictionary = await _interLeagueService.GetMasterGameTagDictionary();
        var domainRequest = request.ToDomain(leagueYear, tagDictionary);
        if (domainRequest.IsFailure)
        {
            return BadRequest(domainRequest.Error);
        }

        var (domainSettings, firstDraft) = domainRequest.Value;
        Result result = await _fantasyCriticService.EditLeague(leagueYear, domainSettings, firstDraft);
        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        await _fantasyCriticService.UpdatePublisherGameCalculatedStats(leagueYear);

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> InvitePlayer([FromBody] CreateInviteRequest request)
    {
        var leagueRecord = await GetExistingLeague(request.LeagueID, RequiredRelationship.LeagueManager);
        if (leagueRecord.FailedResult is not null)
        {
            return leagueRecord.FailedResult;
        }
        var validResult = leagueRecord.ValidResult!;
        var league = validResult.League;

        string baseURL = $"{Request.Scheme}://{Request.Host.Value}";
        FantasyCriticUser? inviteUser;
        if (!request.IsDisplayNameInvite())
        {
            if (request.InviteEmail is null)
            {
                return BadRequest();
            }

            string inviteEmail = request.InviteEmail.ToLower();
            inviteUser = await _userManager.FindByEmailAsync(inviteEmail);
            if (inviteUser is null)
            {
                Result userlessInviteResult = await _leagueMemberService.InviteUserByEmail(league, inviteEmail);
                if (userlessInviteResult.IsFailure)
                {
                    return BadRequest(userlessInviteResult.Error);
                }

                await _emailSendingService.SendSiteInviteEmail(inviteEmail, league, baseURL);
                return Ok();
            }
        }
        else
        {
            inviteUser = await _userManager.FindByDisplayName(request.InviteDisplayName!, request.InviteDisplayNumber!.Value);
        }

        if (inviteUser is null)
        {
            return BadRequest("No user is found with that information.");
        }

        Result userInviteResult = await _leagueMemberService.InviteUserByUserID(league, inviteUser);
        if (userInviteResult.IsFailure)
        {
            return BadRequest(userInviteResult.Error);
        }

        await _emailSendingService.SendLeagueInviteEmail(inviteUser.Email, league, baseURL);
        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateInviteLink([FromBody] CreateInviteLinkRequest request)
    {
        var leagueRecord = await GetExistingLeague(request.LeagueID, RequiredRelationship.LeagueManager);
        if (leagueRecord.FailedResult is not null)
        {
            return leagueRecord.FailedResult;
        }
        var validResult = leagueRecord.ValidResult!;
        var league = validResult.League;

        IReadOnlyList<LeagueInviteLink> activeLinks = await _leagueMemberService.GetActiveInviteLinks(league);
        if (activeLinks.Count >= 2)
        {
            return BadRequest("You can't have more than 2 invite links active.");
        }

        await _leagueMemberService.CreateInviteLink(league);

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteInviteLink([FromBody] DeleteInviteLinkRequest request)
    {
        var leagueRecord = await GetExistingLeague(request.LeagueID, RequiredRelationship.LeagueManager);
        if (leagueRecord.FailedResult is not null)
        {
            return leagueRecord.FailedResult;
        }
        var validResult = leagueRecord.ValidResult!;
        var league = validResult.League;

        var activeLinks = await _leagueMemberService.GetActiveInviteLinks(league);
        var thisLink = activeLinks.SingleOrDefault(x => x.InviteID == request.InviteID);
        if (thisLink is null)
        {
            return BadRequest();
        }

        await _leagueMemberService.DeactivateInviteLink(thisLink);

        return Ok();
    }

    [HttpGet("{leagueID}")]
    [ProducesResponseType<List<LeagueInviteLinkViewModel>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<LeagueInviteLinkViewModel>>> InviteLinks(Guid leagueID)
    {
        var leagueRecord = await GetExistingLeague(leagueID, RequiredRelationship.LeagueManager);
        if (leagueRecord.FailedResult is not null)
        {
            return leagueRecord.FailedResult;
        }
        var validResult = leagueRecord.ValidResult!;
        var league = validResult.League;

        int currentYear = league.Years.Max(x => x.Year);
        IReadOnlyList<LeagueInviteLink> activeLinks = await _leagueMemberService.GetActiveInviteLinks(league);
        var viewModels = activeLinks.Select(x => new LeagueInviteLinkViewModel(x, currentYear, _environmentConfiguration.BaseAddress));
        return viewModels.ToList();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RescindInvite([FromBody] DeleteInviteRequest request)
    {
        var leagueRecord = await GetExistingLeague(request.LeagueID, RequiredRelationship.LeagueManager);
        if (leagueRecord.FailedResult is not null)
        {
            return leagueRecord.FailedResult;
        }
        var validResult = leagueRecord.ValidResult!;

        LeagueInvite? invite = await _leagueMemberService.GetInvite(request.InviteID);
        if (invite is null)
        {
            return BadRequest();
        }

        if (invite.LeagueID != validResult.League.LeagueID)
        {
            return StatusCode(403);
        }

        await _leagueMemberService.DeleteInvite(invite);
        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ReassignPublisher([FromBody] ReassignPublisherRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Ban,
            RequiredRelationship.LeagueManager, RequiredYearStatus.YearNotFinishedNoDraftsActive);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }

        var leagueYear = leagueYearRecord.ValidResult!.LeagueYear;
        var playersInLeague = leagueYearRecord.ValidResult!.PlayersInLeague;
        var reassignResult = await _publisherService.ReassignPublisher(leagueYear, playersInLeague, request.PublisherID, request.NewUserID);
        if (reassignResult.IsFailure)
        {
            return BadRequest(reassignResult.Error);
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DisconnectPlayer([FromBody] DisconnectPlayerRequest request)
    {
        var leagueYearPublisherRecord = await GetExistingLeagueYearAndPublisher(request.PublisherID, ActionProcessingModeBehavior.Ban,
            RequiredRelationship.LeagueManager, RequiredYearStatus.YearNotFinishedNoDraftsActive);
        if (leagueYearPublisherRecord.FailedResult is not null)
        {
            return leagueYearPublisherRecord.FailedResult;
        }
        var validResult = leagueYearPublisherRecord.ValidResult!;

        var disconnectResult = await _publisherService.DisconnectPlayer(validResult.LeagueYear, validResult.Publisher);
        if (disconnectResult.IsFailure)
        {
            return BadRequest(disconnectResult.Error);
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RemovePublisher([FromBody] RemovePublisherRequest request)
    {
        var leagueYearPublisherRecord = await GetExistingLeagueYearAndPublisher(request.PublisherID, ActionProcessingModeBehavior.Ban,
            RequiredRelationship.LeagueManager, RequiredYearStatus.YearNotFinishedNoDraftsActive);
        if (leagueYearPublisherRecord.FailedResult is not null)
        {
            return leagueYearPublisherRecord.FailedResult;
        }
        var validResult = leagueYearPublisherRecord.ValidResult!;

        var removeResult = await _publisherService.RemovePublisher(validResult.LeagueYear, validResult.Publisher);
        if (removeResult.IsFailure)
        {
            return BadRequest(removeResult.Error);
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RemovePlayerFromLeague([FromBody] RemovePlayerFromLeagueRequest request)
    {
        var leagueRecord = await GetExistingLeague(request.LeagueID, RequiredRelationship.LeagueManager);
        if (leagueRecord.FailedResult is not null)
        {
            return leagueRecord.FailedResult;
        }

        var removeUser = await _userManager.FindByIdAsync(request.UserID.ToString());
        if (removeUser is null)
        {
            return BadRequest("That user does not exist.");
        }

        var removeResult = await _leagueMemberService.RemovePlayerFromLeague(leagueRecord.ValidResult!.League, removeUser);
        if (removeResult.IsFailure)
        {
            return BadRequest(removeResult.Error);
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreatePublisherForUser([FromBody] CreatePublisherForUserRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Allow,
            RequiredRelationship.LeagueManager, RequiredYearStatus.YearNotFinishedNoDraftsStarted);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;

        if (string.IsNullOrWhiteSpace(request.PublisherName))
        {
            return BadRequest("You cannot have a blank name.");
        }

        var userToCreate = await _userManager.FindByIdAsync(request.UserID.ToString());
        if (userToCreate == null)
        {
            return BadRequest();
        }

        bool userIsActive = await _leagueMemberService.UserIsActiveInLeagueYear(leagueYear.League, request.Year, userToCreate);
        if (!userIsActive)
        {
            return BadRequest();
        }

        var publisherForUser = leagueYear.GetUserPublisher(userToCreate);
        if (publisherForUser is not null)
        {
            return BadRequest("That player already has a publisher for this this league/year.");
        }

        await _publisherService.CreatePublisher(leagueYear, userToCreate, request.PublisherName);
        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> EditPublisher([FromBody] PublisherEditRequest request)
    {
        var leagueYearPublisherRecord = await GetExistingLeagueYearAndPublisher(request.PublisherID, ActionProcessingModeBehavior.Ban, RequiredRelationship.LeagueManager, RequiredYearStatus.AnyYearNotFinished);
        if (leagueYearPublisherRecord.FailedResult is not null)
        {
            return leagueYearPublisherRecord.FailedResult;
        }
        var validResult = leagueYearPublisherRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var publisher = validResult.Publisher;

        var editValues = request.ToDomain(leagueYear, publisher);
        Result result = await _publisherService.EditPublisher(editValues);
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
    public async Task<IActionResult> SetPlayerActiveStatus([FromBody] LeaguePlayerActiveRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Allow,
            RequiredRelationship.LeagueManager, RequiredYearStatus.YearNotFinishedNoDraftsStarted);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;

        Dictionary<FantasyCriticUser, bool> userActiveStatus = [];
        foreach (var userKeyValue in request.ActiveStatus)
        {
            var domainUser = await _userManager.FindByIdAsync(userKeyValue.Key.ToString());
            if (domainUser == null)
            {
                return BadRequest();
            }

            var publisherForUser = leagueYear.GetUserPublisher(domainUser);
            if (publisherForUser is not null && !userKeyValue.Value)
            {
                return BadRequest("You must disconnect a player from their publisher before you can set them as inactive.");
            }

            userActiveStatus.Add(domainUser, userKeyValue.Value);
        }

        var result = await _leagueMemberService.SetPlayerActiveStatus(leagueYear, userActiveStatus);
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
    public async Task<IActionResult> SetAutoDraft([FromBody] ManagerSetAutoDraftRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Allow,
            RequiredRelationship.LeagueManager, RequiredYearStatus.AnyYearNotFinished);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;

        var parsedModes = request.PublisherAutoDraft.ToDictionary(x => x.Key, y => AutoDraftMode.TryFromValue(y.Value.Mode));

        if (parsedModes.Any(x => x.Value is null))
        {
            return BadRequest();
        }

        foreach (var requestPublisher in request.PublisherAutoDraft)
        {
            var publisher = leagueYear.GetPublisherByID(requestPublisher.Key);
            if (publisher is null)
            {
                return StatusCode(403);
            }

            var mode = parsedModes[requestPublisher.Key]!;
            var autoDraftSettings = new AutoDraftSettings(mode, requestPublisher.Value.OnlyDraftFromWatchlist);
            await _publisherService.SetAutoDraft(publisher, autoDraftSettings);
        }

        var draftComplete = await _draftService.RunAutoDraftAndCheckIfComplete(leagueYear);
        if (draftComplete)
        {
            await _hubContext.Clients.Group(leagueYear.GetGroupName).SendAsync("DraftFinished");
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType<ManagerClaimResultViewModel>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ManagerClaimResultViewModel>> ManagerClaimGame([FromBody] ClaimGameRequest request)
    {
        var leagueYearPublisherRecord = await GetExistingLeagueYearAndPublisher(request.PublisherID, ActionProcessingModeBehavior.Ban,
            RequiredRelationship.LeagueManager, RequiredYearStatus.YearNotFinishedOrUnderReviewNoDraftsActive);
        if (leagueYearPublisherRecord.FailedResult is not null)
        {
            return leagueYearPublisherRecord.FailedResult;
        }
        var validResult = leagueYearPublisherRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var publisher = validResult.Publisher;

        MasterGame? masterGame = null;
        if (request.MasterGameID.HasValue)
        {
            masterGame = await _interLeagueService.GetMasterGame(request.MasterGameID.Value);
        }

        bool counterPickedGameIsManualWillNotRelease = PlayerGameExtensions.CounterPickedGameIsManualWillNotRelease(leagueYear, request.CounterPick, masterGame);
        ClaimGameDomainRequest domainRequest = new ClaimGameDomainRequest(ClaimType.ManagerClaim, leagueYear, publisher, request.GameName, request.CounterPick, counterPickedGameIsManualWillNotRelease, request.ManagerOverride, false, masterGame, null, null);
        ClaimResult result = await _gameAcquisitionService.ClaimGame(domainRequest, true, null, request.AllowIneligibleSlot);
        var viewModel = new ManagerClaimResultViewModel(result);
        await _fantasyCriticService.UpdatePublisherGameCalculatedStats(leagueYear);
        return viewModel;
    }

    [HttpPost]
    [ProducesResponseType<ManagerClaimResultViewModel>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ManagerClaimResultViewModel>> ManagerAssociateGame([FromBody] AssociateGameRequest request)
    {
        var leagueYearPublisherGameRecord = await GetExistingLeagueYearAndPublisherGame(request.PublisherID, request.PublisherGameID, ActionProcessingModeBehavior.Ban,
            RequiredRelationship.LeagueManager, RequiredYearStatus.YearNotFinishedOrUnderReview);
        if (leagueYearPublisherGameRecord.FailedResult is not null)
        {
            return leagueYearPublisherGameRecord.FailedResult;
        }
        var validResult = leagueYearPublisherGameRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var publisher = validResult.Publisher;
        var publisherGame = validResult.PublisherGame;

        MasterGame? masterGame = await _interLeagueService.GetMasterGame(request.MasterGameID);
        if (masterGame is null)
        {
            return BadRequest();
        }

        AssociateGameDomainRequest domainRequest = new AssociateGameDomainRequest(leagueYear, publisher, publisherGame, masterGame, request.ManagerOverride);

        ClaimResult result = await _gameAcquisitionService.AssociateGame(domainRequest);
        var viewModel = new ManagerClaimResultViewModel(result);

        await _fantasyCriticService.UpdatePublisherGameCalculatedStats(leagueYear);

        if (result.Success && leagueYear.IsAnyDraftInProgress)
        {
            await _hubContext.Clients.Group(leagueYear.GetGroupName).SendAsync("RefreshLeagueYear");
        }

        return viewModel;
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RemovePublisherGame([FromBody] GameRemoveRequest request)
    {
        var leagueYearPublisherGameRecord = await GetExistingLeagueYearAndPublisherGame(request.PublisherID, request.PublisherGameID, ActionProcessingModeBehavior.Ban,
            RequiredRelationship.LeagueManager, RequiredYearStatus.YearNotFinishedOrUnderReviewNoDraftsActive);
        if (leagueYearPublisherGameRecord.FailedResult is not null)
        {
            return leagueYearPublisherGameRecord.FailedResult;
        }
        var validResult = leagueYearPublisherGameRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var publisher = validResult.Publisher;
        var publisherGame = validResult.PublisherGame;

        await _publisherService.RemovePublisherGame(leagueYear, publisher, publisherGame);
        await _fantasyCriticService.UpdatePublisherGameCalculatedStats(leagueYear);

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<IActionResult> ManuallyScorePublisherGame([FromBody] ManualPublisherGameScoreRequest request)
    {
        return UpdateManualCriticScore(request.PublisherID, request.PublisherGameID, request.ManualCriticScore);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<IActionResult> RemoveManualPublisherGameScore([FromBody] RemoveManualPublisherGameScoreRequest request)
    {
        return UpdateManualCriticScore(request.PublisherID, request.PublisherGameID, null);
    }

    private async Task<IActionResult> UpdateManualCriticScore(Guid publisherID, Guid publisherGameID, decimal? manualCriticScore)
    {
        var leagueYearPublisherGameRecord = await GetExistingLeagueYearAndPublisherGame(publisherID, publisherGameID, ActionProcessingModeBehavior.Ban,
            RequiredRelationship.LeagueManager, RequiredYearStatus.YearNotFinishedOrUnderReviewNoDraftsActive);
        if (leagueYearPublisherGameRecord.FailedResult is not null)
        {
            return leagueYearPublisherGameRecord.FailedResult;
        }
        var validResult = leagueYearPublisherGameRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var publisherGame = validResult.PublisherGame;
        var publisher = leagueYear.GetPublisherByID(publisherID);

        await _fantasyCriticService.ManuallyScoreGame(publisher!, publisherGame, manualCriticScore);
        var updatedLeagueYear = await _fantasyCriticService.GetLeagueYear(leagueYear.League.LeagueID, leagueYear.Year);
        await _fantasyCriticService.UpdatePublisherGameCalculatedStats(updatedLeagueYear!);

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ManuallySetWillNotRelease([FromBody] ManualPublisherGameWillNotReleaseRequest request)
    {
        var leagueYearPublisherGameRecord = await GetExistingLeagueYearAndPublisherGame(request.PublisherID, request.PublisherGameID, ActionProcessingModeBehavior.Ban,
            RequiredRelationship.LeagueManager, RequiredYearStatus.AnyYearNotFinished);
        if (leagueYearPublisherGameRecord.FailedResult is not null)
        {
            return leagueYearPublisherGameRecord.FailedResult;
        }
        var validResult = leagueYearPublisherGameRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var publisherGame = validResult.PublisherGame;

        await _fantasyCriticService.ManuallySetWillNotRelease(leagueYear, publisherGame, request.WillNotRelease);

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> StartDraft([FromBody] StartDraftRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Allow,
            RequiredRelationship.LeagueManager, RequiredYearStatus.PlayOpenWithPendingDraft);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;

        if (leagueYear.ConferenceLocked.HasValue && !leagueYear.ConferenceLocked.Value)
        {
            return BadRequest("The conference is not open for drafting.");
        }

        var activeUsers = await _leagueMemberService.GetActivePlayersForLeagueYear(leagueYear.League, request.Year);
        var pendingDraft = leagueYear.PendingDraft;
        if (pendingDraft is null)
        {
            return BadRequest();
        }
        var startDraftErrors = DraftFunctions.GetStartDraftResult(leagueYear, pendingDraft, activeUsers, validResult.Relationship.LeagueManager, false);
        if (startDraftErrors.Any())
        {
            return BadRequest();
        }

        await _discordPushService.SendDraftStartEndMessage(leagueYear, false);
        var startDraftResult = await _draftService.StartDraft(leagueYear);

        await PushDraftMessages(startDraftResult.AutoDraftResult.UpdatedLeagueYear, startDraftResult.DraftComplete);

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ResetDraft([FromBody] ResetDraftRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Allow,
            RequiredRelationship.LeagueManager, RequiredYearStatus.DuringDraft);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;

        if (leagueYear.ActiveDraft is null || leagueYear.ActiveDraft.DraftID != request.DraftID)
        {
            return BadRequest("DraftID does not match the active draft.");
        }

        await _draftService.ResetDraft(leagueYear);
        await _hubContext.Clients.Group(leagueYear.GetGroupName).SendAsync("RefreshLeagueYear");

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SetDraftOrder([FromBody] DraftOrderRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Allow,
            RequiredRelationship.LeagueManager, RequiredYearStatus.YearNotFinishedNoDraftsActive);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;

        var activeUsers = await _leagueMemberService.GetActivePlayersForLeagueYear(leagueYear.League, request.Year);

        if (!DraftFunctions.LeagueIsReadyToSetDraftOrder(leagueYear.Publishers, activeUsers))
        {
            return BadRequest();
        }

        var draftOrderType = DraftOrderType.TryFromValue(request.DraftOrderType);
        if (draftOrderType is null)
        {
            return BadRequest();
        }

        var targetDraft = leagueYear.Drafts.SingleOrDefault(d => d.DraftID == request.DraftID);
        if (targetDraft is null || leagueYear.PendingDraft?.DraftID != request.DraftID)
        {
            return BadRequest("Draft order can only be set for the next pending draft.");
        }

        if (draftOrderType.Equals(DraftOrderType.InverseProjectedPoints) && targetDraft.DraftNumber <= 1)
        {
            return BadRequest("Inverse projected points is only available for drafts after the first.");
        }

        LeagueYear? previousLeagueYear = null;
        if (draftOrderType.Equals(DraftOrderType.InverseStandings))
        {
            previousLeagueYear = await _fantasyCriticService.GetLeagueYear(request.LeagueID, request.Year - 1);
        }

        SystemWideValues? systemWideValues = null;
        if (draftOrderType.Equals(DraftOrderType.InverseProjectedPoints))
        {
            systemWideValues = await _interLeagueService.GetSystemWideValues();
        }

        var draftPositions = DraftFunctions.GetDraftPositions(leagueYear, draftOrderType, request.ManualPublisherDraftPositions,
            previousLeagueYear, systemWideValues, targetDraft.DraftNumber);
        if (draftPositions.IsFailure)
        {
            return BadRequest(draftPositions.Error);
        }

        var result = await _draftService.SetDraftOrder(leagueYear, request.DraftID, draftOrderType, draftPositions.Value);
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
    public async Task<IActionResult> CreateLeagueDraft([FromBody] CreateLeagueDraftRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Allow,
            RequiredRelationship.LeagueManager, RequiredYearStatus.AnyYearNotFinished);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;

        var tagDictionary = await _interLeagueService.GetMasterGameTagDictionary();
        var domainRequest = request.ToDomain(tagDictionary);
        if (domainRequest.IsFailure)
        {
            return BadRequest(domainRequest.Error);
        }

        var result = await _draftService.CreateDraft(leagueYear, domainRequest.Value);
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
    public async Task<IActionResult> EditLeagueDraft([FromBody] EditLeagueDraftRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Allow,
            RequiredRelationship.LeagueManager, RequiredYearStatus.AnyYearNotFinished);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;

        var domainRequest = request.ToDomain();
        var result = await _draftService.EditDraft(leagueYear, request.DraftID, domainRequest);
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
    public async Task<IActionResult> DeleteLeagueDraft([FromBody] DeleteLeagueDraftRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Allow,
            RequiredRelationship.LeagueManager, RequiredYearStatus.AnyYearNotFinished);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;

        var result = await _draftService.DeleteDraft(leagueYear, request.DraftID);
        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType<ManagerClaimResultViewModel>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ManagerClaimResultViewModel>> ManagerDraftGame([FromBody] ManagerDraftGameRequest request)
    {
        var leagueYearPublisherRecord = await GetExistingLeagueYearAndPublisher(request.PublisherID, ActionProcessingModeBehavior.Allow, RequiredRelationship.LeagueManager, RequiredYearStatus.ActiveDraft);
        if (leagueYearPublisherRecord.FailedResult is not null)
        {
            return leagueYearPublisherRecord.FailedResult;
        }
        var validResult = leagueYearPublisherRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;
        var publisher = validResult.Publisher;

        var draftStatus = DraftFunctions.GetDraftStatus(leagueYear);
        if (draftStatus is null)
        {
            return BadRequest("Draft is not active.");
        }

        if (!draftStatus.NextDraftPublisher.Equals(publisher))
        {
            return BadRequest("That publisher is not next up for drafting.");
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

        bool counterPickedGameIsManualWillNotRelease = PlayerGameExtensions.CounterPickedGameIsManualWillNotRelease(leagueYear, request.CounterPick, masterGame);
        ClaimGameDomainRequest domainRequest = new ClaimGameDomainRequest(ClaimType.Drafting, leagueYear, publisher, request.GameName, request.CounterPick, counterPickedGameIsManualWillNotRelease, request.ManagerOverride, false,
            masterGame, draftStatus.RoundNumber, draftStatus.OverallPickNumber);

        var draftResult = await _draftService.DraftGame(domainRequest, draftStatus.Draft, true, request.AllowIneligibleSlot);
        var viewModel = new ManagerClaimResultViewModel(draftResult.Result);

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
    public async Task<IActionResult> SetDraftPause([FromBody] DraftPauseRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Allow, RequiredRelationship.LeagueManager, RequiredYearStatus.DuringDraft);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;

        await _draftService.SetDraftPause(leagueYear, request.Pause);
        await _hubContext.Clients.Group(leagueYear.GetGroupName).SendAsync("RefreshLeagueYear");

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UndoLastDraftAction([FromBody] UndoLastDraftActionRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Allow, RequiredRelationship.LeagueManager, RequiredYearStatus.DraftPaused);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;

        if (leagueYear.ActiveDraft is null || leagueYear.ActiveDraft.DraftID != request.DraftID)
        {
            return BadRequest("DraftID does not match the active draft.");
        }

        var result = await _draftService.UndoLastDraftAction(leagueYear);
        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        await PushDraftMessages(result.Value.AutoDraftResult.UpdatedLeagueYear, result.Value.DraftComplete);

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SkipCurrentDraftPick([FromBody] SkipCurrentDraftPickRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Allow, RequiredRelationship.LeagueManager, RequiredYearStatus.DraftPaused);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;

        if (leagueYear.ActiveDraft is null || leagueYear.ActiveDraft.DraftID != request.DraftID)
        {
            return BadRequest("DraftID does not match the active draft.");
        }

        var result = await _draftService.SkipCurrentDraftPick(leagueYear);
        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        await PushDraftMessages(result.Value.AutoDraftResult.UpdatedLeagueYear, result.Value.DraftComplete);

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SetGameEligibilityOverride([FromBody] EligibilityOverrideRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Ban, RequiredRelationship.LeagueManager, RequiredYearStatus.AnyYearNotFinished);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;

        MasterGame? masterGame = await _interLeagueService.GetMasterGame(request.MasterGameID);
        if (masterGame is null)
        {
            return BadRequest();
        }

        if (masterGame.ReleaseDate.HasValue && masterGame.ReleaseDate.Value.Year < leagueYear.Year)
        {
            return BadRequest("You can't change the override setting of a game that came out in a previous year.");
        }

        await _fantasyCriticService.SetEligibilityOverride(leagueYear, masterGame, request.Eligible);
        var refreshedLeagueYear = await _fantasyCriticService.GetLeagueYear(leagueYear.League.LeagueID, request.Year);
        if (refreshedLeagueYear is null)
        {
            return BadRequest();
        }
        await _fantasyCriticService.UpdatePublisherGameCalculatedStats(refreshedLeagueYear);

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SetGameTagOverride([FromBody] TagOverrideRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Ban, RequiredRelationship.LeagueManager, RequiredYearStatus.AnyYearNotFinished);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;

        MasterGame? masterGame = await _interLeagueService.GetMasterGame(request.MasterGameID);
        if (masterGame is null)
        {
            return BadRequest();
        }

        if (masterGame.ReleaseDate.HasValue && masterGame.ReleaseDate.Value.Year < leagueYear.Year)
        {
            return BadRequest("You can't override the tags of a game that came out in a previous year.");
        }

        var tagOverride = leagueYear.TagOverrides.SingleOrDefault(x => x.MasterGame.Equals(masterGame));
        IReadOnlyList<MasterGameTag> currentOverrideTags = tagOverride?.Tags ?? new List<MasterGameTag>();

        var allTags = await _interLeagueService.GetMasterGameTags();
        var requestedTags = allTags.Where(x => request.Tags.Contains(x.Name)).ToList();
        if (ListExtensions.SequencesContainSameElements(masterGame.Tags, requestedTags))
        {
            return BadRequest("That game already has those exact tags.");
        }

        if (ListExtensions.SequencesContainSameElements(currentOverrideTags, requestedTags))
        {
            return BadRequest("That game is already overriden to have those exact tags.");
        }

        await _fantasyCriticService.SetTagOverride(leagueYear, masterGame, requestedTags);
        var refreshedLeagueYear = await _fantasyCriticService.GetLeagueYear(leagueYear.League.LeagueID, request.Year);
        if (refreshedLeagueYear is null)
        {
            return BadRequest();
        }
        await _fantasyCriticService.UpdatePublisherGameCalculatedStats(refreshedLeagueYear);

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> PromoteNewLeagueManager([FromBody] PromoteNewLeagueManagerRequest request)
    {
        var leagueRecord = await GetExistingLeague(request.LeagueID, RequiredRelationship.LeagueManager);
        if (leagueRecord.FailedResult is not null)
        {
            return leagueRecord.FailedResult;
        }
        var validResult = leagueRecord.ValidResult!;
        var league = validResult.League;

        var newManager = await _userManager.FindByIdAsync(request.NewManagerUserID.ToString());
        if (newManager is null)
        {
            return BadRequest("That user does not exist.");
        }

        var transferResult = await _leagueMemberService.TransferLeagueManager(league, newManager);
        if (transferResult.IsFailure)
        {
            return BadRequest(transferResult.Error);
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> PostNewManagerMessage([FromBody] PostNewManagerMessageRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Allow, RequiredRelationship.LeagueManager, RequiredYearStatus.Any);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;

        await _fantasyCriticService.PostNewManagerMessage(leagueYear, request.Message, request.IsPublic);

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteManagerMessage([FromBody] DeleteManagerMessageRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Allow, RequiredRelationship.LeagueManager, RequiredYearStatus.Any);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }
        var validResult = leagueYearRecord.ValidResult!;
        var leagueYear = validResult.LeagueYear;

        Result result = await _fantasyCriticService.DeleteManagerMessage(leagueYear, request.MessageID);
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
            RequiredRelationship.LeagueManager, RequiredYearStatus.YearNotFinishedNoDraftsActive);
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

        if (trade.IsPrivateProposal() && !trade.UserIsInvolved(currentUser.Id))
        {
            return StatusCode(403);
        }

        Result result = await _tradeService.RejectTradeByManager(trade);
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
    public async Task<IActionResult> ExecuteTrade([FromBody] BasicTradeRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Ban,
            RequiredRelationship.LeagueManager, RequiredYearStatus.YearNotFinishedNoDraftsActive);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }

        var trade = await _tradeService.GetTrade(request.TradeID);
        if (trade is null)
        {
            return BadRequest();
        }

        Result result = await _tradeService.ExecuteTrade(trade);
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
    public async Task<IActionResult> CreateSpecialAuction([FromBody] CreateSpecialAuctionRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Ban,
            RequiredRelationship.LeagueManager, RequiredYearStatus.YearNotFinishedNoDraftsActive);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }

        var masterGameYear = await _interLeagueService.GetMasterGameYear(request.MasterGameID, request.Year);
        if (masterGameYear is null)
        {
            return BadRequest();
        }

        Result result = await _gameAcquisitionService.CreateSpecialAuction(leagueYearRecord.ValidResult!.LeagueYear, masterGameYear, request.ScheduledEndTime);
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
    public async Task<IActionResult> CancelSpecialAuction([FromBody] CancelSpecialAuctionRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Ban,
            RequiredRelationship.LeagueManager, RequiredYearStatus.YearNotFinishedNoDraftsActive);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }

        var specialAuctionForGame = await _gameAcquisitionService.GetActiveSpecialAuctionForGame(leagueYearRecord.ValidResult!.LeagueYear, request.MasterGameID);
        if (specialAuctionForGame is null)
        {
            return BadRequest();
        }

        Result result = await _gameAcquisitionService.CancelSpecialAuction(leagueYearRecord.ValidResult!.LeagueYear, specialAuctionForGame);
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
    public async Task<IActionResult> SetUnderReviewStatus([FromBody] SetUnderReviewStatusRequest request)
    {
        var leagueYearRecord = await GetExistingLeagueYear(request.LeagueID, request.Year, ActionProcessingModeBehavior.Ban,
            RequiredRelationship.LeagueManager, RequiredYearStatus.YearFinishedNoDraftsActive);
        if (leagueYearRecord.FailedResult is not null)
        {
            return leagueYearRecord.FailedResult;
        }

        var result = await _fantasyCriticService.SetUnderReview(leagueYearRecord.ValidResult!.LeagueYear, request.UnderReview);
        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok();
    }
}
