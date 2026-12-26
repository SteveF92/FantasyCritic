using System.Globalization;
using CsvHelper.Configuration;
using FantasyCritic.Lib.Enums;
using FantasyCritic.Lib.SharedSerialization.Database;

namespace FantasyCritic.FakeRepo.TestUtilities;

/// <summary>
/// The LeagueSlotRequiresTags.csv files are from before slots could ban tags, so a row with no status is a required tag.
/// </summary>
internal sealed class LeagueSlotEnforcesTagEntityMap : ClassMap<LeagueSlotEnforcesTagEntity>
{
    public LeagueSlotEnforcesTagEntityMap()
    {
        AutoMap(CultureInfo.InvariantCulture);
        Map(m => m.Status).Optional().Default(TagStatus.Required.Value);
    }
}
