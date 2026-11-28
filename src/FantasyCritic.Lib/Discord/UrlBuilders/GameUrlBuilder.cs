namespace FantasyCritic.Lib.Discord.UrlBuilders;

public class GameUrlBuilder : UrlBuilder
{
    private const string BaseAddressKeyword = "{{BASEADDRESS}}";
    private const string GameIdKeyword = "{{MASTERGAMEID}}";

    public GameUrlBuilder(string baseAddress, Guid masterGameId)
    {
        UrlTemplate = $"{BaseAddressKeyword}/master-game/{GameIdKeyword}";

        UrlTemplateKeywordMapping.Add(BaseAddressKeyword, baseAddress);
        UrlTemplateKeywordMapping.Add(GameIdKeyword, masterGameId.ToString());
    }
}
