using System.Globalization;
using System.Text;

namespace Pubquiz.Api;

/// <summary>Suggests whether a free-text answer is correct. The quizmaster has the final say.</summary>
public static class AnswerMatcher
{
    public static bool Matches(Field field, string answer)
    {
        var given = Normalize(answer);
        if (given.Length == 0) return false;
        return (field.Accepted ?? []).Prepend(field.Solution).Select(Normalize).Any(expected => IsClose(expected, given));
    }

    /// <summary>Points to deduct for a correct or nearly correct answer; null if it is wrong.</summary>
    public static double? Deduction(Field field, string answer)
    {
        if (Matches(field, answer)) return 0;
        if (field.Tolerance is not { } tolerance || !int.TryParse(answer.Trim(), out var given)) return null;
        var difference = Math.Abs((long)given - int.Parse(field.Solution));
        if (difference <= field.FullTolerance) return 0;
        return difference <= tolerance ? field.ToleranceDeduction : null;
    }

    private static bool IsClose(string expected, string given)
    {
        if (expected == given) return true;
        // Never tolerate typos in numbers: 1983 is not 1984.
        if (expected.Any(char.IsDigit) || given.Any(char.IsDigit)) return false;
        var tolerance = expected.Length switch { < 5 => 0, < 9 => 1, _ => 2 };
        return Math.Abs(expected.Length - given.Length) <= tolerance && Distance(expected, given) <= tolerance;
    }

    private static string Normalize(string text)
    {
        var expanded = text.ToLowerInvariant()
            .Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss")
            .Normalize(NormalizationForm.FormD);
        var result = new StringBuilder();
        foreach (var c in expanded)
            if (char.IsLetterOrDigit(c) && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                result.Append(c);
        return result.ToString();
    }

    private static int Distance(string a, string b)
    {
        var previous = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++)
        {
            var current = new int[b.Length + 1];
            current[0] = i;
            for (var j = 1; j <= b.Length; j++)
                current[j] = Math.Min(
                    Math.Min(current[j - 1], previous[j]) + 1,
                    previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            previous = current;
        }
        return previous[b.Length];
    }
}
