using System.Text.RegularExpressions;

namespace Pubquiz.Api;

public partial record YouTubeVideo(string Id, int StartSeconds, string Url)
{
    /// <summary>Understands the usual links (watch, shorts, youtu.be) with an optional start like t=90 or t=1m30s.</summary>
    public static YouTubeVideo? Parse(string url)
    {
        if (IdPattern().Match(url) is not { Success: true } id) return null;
        var start = StartPattern().Match(url);
        int Number(string group) => start.Groups[group].Success ? int.Parse(start.Groups[group].Value) : 0;
        return new YouTubeVideo(id.Groups[1].Value, Number("h") * 3600 + Number("m") * 60 + Number("s"), url);
    }

    [GeneratedRegex(@"^https://(?:www\.|m\.)?(?:youtube\.com/(?:watch\?(?:.*&)?v=|shorts/)|youtu\.be/)([\w-]{11})(?![\w-])")]
    private static partial Regex IdPattern();

    [GeneratedRegex(@"[?&]t=(?:(?<h>\d{1,2})h)?(?:(?<m>\d{1,3})m)?(?:(?<s>\d{1,5})s?)?(?:&|$)")]
    private static partial Regex StartPattern();
}
