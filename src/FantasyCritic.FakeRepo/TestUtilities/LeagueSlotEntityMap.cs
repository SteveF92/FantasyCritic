using System.Globalization;
using CsvHelper.Configuration;
using FantasyCritic.Lib.SharedSerialization.Database;

namespace FantasyCritic.FakeRepo.TestUtilities;

/// <summary>
/// The LeagueSlots.csv files are from before slots had anything but a name and required tags, so the newer columns are optional.
/// </summary>
internal sealed class LeagueSlotEntityMap : ClassMap<LeagueSlotEntity>
{
    public LeagueSlotEntityMap()
    {
        AutoMap(CultureInfo.InvariantCulture);
        Map(m => m.SlotName).TypeConverterOption.NullValues(string.Empty);
        Map(m => m.SlotShortName).Optional().TypeConverterOption.NullValues(string.Empty);
        Map(m => m.SlotDescription).Optional().TypeConverterOption.NullValues(string.Empty);
        Map(m => m.SlotColor).Optional().TypeConverterOption.NullValues(string.Empty);
        Map(m => m.UsesCustomScores).Optional();
        Map(m => m.OpensStartingWithDraftID).Optional();
        Map(m => m.CanBeFilledStartingOnDate).Optional();
        Map(m => m.CannotBeFilledStartingOnDate).Optional();
        Map(m => m.MustBeReleasedBeforeOrOnDate).Optional();
        Map(m => m.MustBeReleasedAfterOrOnDate).Optional();
    }
}
