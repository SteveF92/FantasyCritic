namespace FantasyCritic.MySQL.Entities;

internal class MyGameNewsEntity
{
    public Guid MasterGameID { get; set; }
    public bool CounterPick { get; set; }
    public Guid LeagueID { get; set; }
    public string LeagueName { get; set; } = null!;
    //Not returned by sp_gethomepagedata, so null for the home page.
    public string? LeagueYearName { get; set; }
    public int Year { get; set; }
    public Guid PublisherID { get; set; }
    public string PublisherName { get; set; } = null!;

    public static IReadOnlyList<SingleGameNews> BuildMyGameNewsFromEntities(IEnumerable<MyGameNewsEntity> myGameNewsEntities, IReadOnlyDictionary<MasterGameYearKey, MasterGameYear> masterGameYears)
    {
        List<SingleGameNews> domains = [];

        var groupedByMasterGame = myGameNewsEntities.GroupBy(x => x.MasterGameID);

        foreach (var masterGameGroup in groupedByMasterGame)
        {
            var highestYear = masterGameGroup.Select(x => x.Year).Max();
            var masterGameYear = masterGameYears[new MasterGameYearKey(masterGameGroup.Key, highestYear)];
            var publisherInfos = masterGameGroup.Select(x => new PublisherInfo(x.LeagueID, x.LeagueName, x.LeagueYearName, x.Year, x.PublisherID, x.PublisherName, x.CounterPick)).ToList();
            domains.Add(new SingleGameNews(masterGameYear, publisherInfos));
        }

        return domains;
    }
}
