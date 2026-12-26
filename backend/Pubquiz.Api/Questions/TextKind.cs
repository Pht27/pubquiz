namespace Pubquiz.Api;

/// <summary>Text or numbers to type in, one slot per field.</summary>
public class TextKind(Field[] fields, bool anyOrder) : QuestionKind
{
    public override double[] MaxPoints { get; } = fields.Select(f => f.Points).ToArray();

    public override double[] Suggest(string[] values, int hintsUsed)
    {
        // Every field can be solved only once, so naming the same solution twice does not count twice.
        var open = fields.ToList();
        return values.Select((value, i) =>
        {
            var field = anyOrder
                ? open.Find(f => AnswerMatcher.Deduction(f, value) is not null)
                : fields[i];
            if (field is null || AnswerMatcher.Deduction(field, value) is not { } deduction) return 0;
            open.Remove(field);
            return Math.Max(0, field.Points - deduction - (hintsUsed - 1));
        }).ToArray();
    }

    public override string Summary => string.Join(" · ", fields.Select(f => f.Solution));

    public override string? FindProblem(string folder) =>
        fields.Any(f => f.Tolerance is not null && !int.TryParse(f.Solution, out _)) ? "tolerance needs a whole number as solution" : null;

    public override QuestionView AddTo(QuestionView view, ViewContext context) => view with { Fields = ToViews(fields, context) };

    public static FieldView[] ToViews(Field[] fields, ViewContext context) =>
        fields.Select(f => new FieldView(f.Label, f.Points, context.ShowSolution ? f.Solution : null, f.Tolerance is not null)).ToArray();
}
