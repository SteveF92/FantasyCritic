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

    public IReadOnlyList<MasterGameTag> GetRequiredTags(IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        List<MasterGameTag> tags = [];
        foreach (var tag in RequiredTags)
        {
            var foundTag = tagDictionary.GetValueOrDefault(tag);
            if (foundTag is null)
            {
                continue;
            }

            tags.Add(foundTag);
        }

        return tags;
    }
}
