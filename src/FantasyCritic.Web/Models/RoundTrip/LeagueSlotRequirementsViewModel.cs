using System.Text.Json.Serialization;

namespace FantasyCritic.Web.Models.RoundTrip;

public class LeagueSlotRequirementsViewModel
{
    [JsonConstructor]
    public LeagueSlotRequirementsViewModel(LocalDate? mustBeReleasedBeforeOrOnDate, LocalDate? mustBeReleasedAfterOrOnDate,
        List<string> requiredTags, List<string> bannedTags)
    {
        MustBeReleasedBeforeOrOnDate = mustBeReleasedBeforeOrOnDate;
        MustBeReleasedAfterOrOnDate = mustBeReleasedAfterOrOnDate;
        RequiredTags = requiredTags;
        BannedTags = bannedTags;
    }

    public LeagueSlotRequirementsViewModel(LeagueSlot domain)
    {
        MustBeReleasedBeforeOrOnDate = domain.MustBeReleasedBeforeOrOnDate;
        MustBeReleasedAfterOrOnDate = domain.MustBeReleasedAfterOrOnDate;
        RequiredTags = domain.RequiredTags.Select(x => x.Name).ToList();
        BannedTags = domain.BannedTags.Select(x => x.Name).ToList();
    }

    public LocalDate? MustBeReleasedBeforeOrOnDate { get; set; }
    public LocalDate? MustBeReleasedAfterOrOnDate { get; set; }
    public List<string> RequiredTags { get; }
    public List<string> BannedTags { get; }

    public Result<IReadOnlyList<MasterGameTag>> GetRequiredTags(IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        var invalidTags = RequiredTags.Where(x => !tagDictionary.ContainsKey(x)).ToList();
        if (invalidTags.Any())
        {
            return Result.Failure<IReadOnlyList<MasterGameTag>>($"The following tags are invalid: {string.Join(", ", invalidTags)}");
        }

        return RequiredTags.Select(x => tagDictionary[x]).ToList();
    }

    public Result<IReadOnlyList<MasterGameTag>> GetBannedTags(IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        var invalidTags = BannedTags.Where(x => !tagDictionary.ContainsKey(x)).ToList();
        if (invalidTags.Any())
        {
            return Result.Failure<IReadOnlyList<MasterGameTag>>($"The following tags are invalid: {string.Join(", ", invalidTags)}");
        }

        return BannedTags.Select(x => tagDictionary[x]).ToList();
    }
}
