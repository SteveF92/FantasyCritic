using System.Globalization;
using CsvHelper.Configuration;
using FantasyCritic.Lib.SharedSerialization.Database;

namespace FantasyCritic.FakeRepo.TestUtilities;

public sealed class LeagueYearEntityMap : ClassMap<LeagueYearEntity>
{
    public LeagueYearEntityMap()
    {
        AutoMap(CultureInfo.InvariantCulture);
        Map(m => m.LeagueYearName).Constant(null);
        Map(m => m.EnableBids).Constant(true);
        Map(m => m.ReleaseSystem).Optional().Default("MustBeReleased");
        Map(m => m.IneligibleGameSystem).Constant("CaseByCase");
        Map(m => m.MightReleaseDroppableMonth).Constant(null);
        Map(m => m.MightReleaseDroppableDay).Constant(null);
        Map(m => m.AllowMoveIntoIneligible).Constant(false);
        Map(m => m.BidsOnlyBeforeNextScheduledDraft).Constant(false);
        Map(m => m.ConferenceLocked).Constant(false);
        Map(m => m.UnderReview).Constant(false);
    }
}
