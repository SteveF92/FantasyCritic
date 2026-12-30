using FantasyCritic.Lib.Domain.Results;
using FantasyCritic.Lib.Extensions;

namespace FantasyCritic.Lib.Domain;

public class MasterGameWithEligibilityFactors
{
    public MasterGameWithEligibilityFactors(MasterGame masterGame, LeagueOptions options, bool? overridenEligibility,
        IReadOnlyList<MasterGameTag> tagOverrides, LocalDate dateAcquired, SupportedYear supportedYear)
    {
        MasterGame = masterGame;
        Options = options;
        OverridenEligibility = overridenEligibility;
        TagOverrides = tagOverrides;
        DateAcquired = dateAcquired;
        SupportedYear = supportedYear;
    }

    public MasterGame MasterGame { get; }
    public LeagueOptions Options { get; }
    public bool? OverridenEligibility { get; }
    public IReadOnlyList<MasterGameTag> TagOverrides { get; }
    public LocalDate DateAcquired { get; }
    public SupportedYear SupportedYear { get; }

    public bool GameIsSpecificallyAllowed => OverridenEligibility.HasValue && OverridenEligibility.Value;
    public bool GameIsSpecificallyBanned => OverridenEligibility.HasValue && !OverridenEligibility.Value;

    public IReadOnlyList<ClaimError> CheckGameAgainstTags(IEnumerable<LeagueTagStatus> leagueTags, IEnumerable<LeagueTagStatus> slotTags, bool allowCancelledGames)
    {
        var tagsToUse = TagOverrides.Any() ? TagOverrides : MasterGame.Tags;
        return LeagueTagExtensions.GameHasValidTags(leagueTags, slotTags, MasterGame, tagsToUse, DateAcquired, allowCancelledGames);
    }

    public IReadOnlyList<ClaimError> CheckGameAgainstSlotReleaseDateRequirements(LeagueSlotRequirements slotRequirements)
    {
        List<ClaimError> claimErrors = [];

        bool gameWillReleaseTooEarly = MasterGame.MaximumReleaseDate < slotRequirements.MustBeReleasedAfterOrOnDate;
        bool gameWillReleaseTooLate = MasterGame.MinimumReleaseDate > slotRequirements.MustBeReleasedBeforeOrOnDate;

        if (slotRequirements.MustBeReleasedAfterOrOnDate.HasValue && slotRequirements.MustBeReleasedBeforeOrOnDate.HasValue && (gameWillReleaseTooEarly || gameWillReleaseTooLate))
        {
            claimErrors.Add(new ClaimError("That game is not scheduled to be released during the valid range of dates for that slot.", true));
        }
        else if (gameWillReleaseTooEarly)
        {
            claimErrors.Add(new ClaimError("That game is not scheduled to be released after or on the minimum release date for that slot.", true));
        }
        else if (gameWillReleaseTooLate)
        {
            claimErrors.Add(new ClaimError("That game is not scheduled to be released before or on the maximum release date for that slot.", true));
        }

        return claimErrors;
    }

    public override string ToString() => MasterGame.GameName;
}
