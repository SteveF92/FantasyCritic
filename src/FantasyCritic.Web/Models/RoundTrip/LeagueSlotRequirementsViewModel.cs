using System.Text.Json.Serialization;

namespace FantasyCritic.Web.Models.RoundTrip;

public class LeagueSlotRequirementsViewModel
{
    [JsonConstructor]
    public LeagueSlotRequirementsViewModel(List<string> requiredTags)
    {
        RequiredTags = requiredTags;
    }

    public LeagueSlotRequirementsViewModel(LeagueSlot domain)
    {
        RequiredTags = domain.RequiredTags.Select(x => x.Name).ToList();
    }

    public List<string> RequiredTags { get; }

    public Result<IReadOnlyList<MasterGameTag>> GetRequiredTags(IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        var invalidTags = RequiredTags.Where(x => !tagDictionary.ContainsKey(x)).ToList();
        if (invalidTags.Any())
        {
            return Result.Failure<IReadOnlyList<MasterGameTag>>($"The following tags are invalid: {string.Join(", ", invalidTags)}");
        }

        return RequiredTags.Select(x => tagDictionary[x]).ToList();
    }
}
