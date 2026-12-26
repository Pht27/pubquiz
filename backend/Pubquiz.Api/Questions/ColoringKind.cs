namespace Pubquiz.Api;

/// <summary>A picture to color. Every area is a slot with a color like "#e1020c".</summary>
public class ColoringKind(string picture, Field[] fields) : QuestionKind
{
    public override double[] MaxPoints { get; } = fields.Select(f => f.Points).ToArray();

    public override double[] Suggest(string[] values, int hintsUsed) =>
        fields.Select((field, i) => field.Points * ColorMatcher.Share(field.Solution, values[i])).ToArray();

    public override string Summary => string.Join(" · ", fields.Select(f => f.Label));

    public override IEnumerable<string> Files => [picture];

    public override string? FindProblem(string folder)
    {
        if (!fields.All(f => ColorMatcher.IsColor(f.Solution))) return "coloring needs fields with colors like #e1020c";
        var svg = File.ReadAllText(Path.Combine(folder, picture));
        for (var i = 1; i <= fields.Length; i++)
            if (!svg.Contains($"data-area=\"{i}\"") || !svg.Contains($"var(--c{i},")) return $"{picture} has no area {i}";
        return null;
    }

    public override QuestionView AddTo(QuestionView view, ViewContext context) =>
        view with { Fields = TextKind.ToViews(fields, context), Coloring = context.Url(picture) };
}
