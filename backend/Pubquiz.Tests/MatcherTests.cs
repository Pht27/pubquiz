using Pubquiz.Api;

namespace Pubquiz.Tests;

public class MatcherTests
{
    [Theory]
    [InlineData("Ägypten", "aegypten", true)]
    [InlineData("Coca-Cola", "coca cola", true)]
    [InlineData("Tschechisch", "Tschechich", true)]
    [InlineData("Madrid", "", false)]
    [InlineData("Madrid", "Mailand", false)]
    [InlineData("Wind", "Kind", false)]
    [InlineData("1983", "1984", false)]
    public void Suggests(string solution, string answer, bool expected) =>
        Assert.Equal(expected, AnswerMatcher.Matches(new Field("x", solution), answer));

    [Fact]
    public void Accepts_alternatives() => Assert.True(AnswerMatcher.Matches(new Field("x", "Kairo", ["Cairo"]), "cairo"));

    // From the reference data by Sharma, Wu and Dalal.
    [Theory]
    [InlineData(50, 2.6772, -79.7751, 50, 0, -82.7485, 2.0425)]
    [InlineData(50, 2.5, 0, 50, 0, -2.5, 4.3065)]
    [InlineData(50, 2.5, 0, 58, 24, 15, 19.4535)]
    [InlineData(22.7233, 20.0904, -46.6940, 23.0331, 14.9730, -42.5619, 2.0373)]
    [InlineData(90.9257, -0.5406, -0.9208, 88.6381, -0.8985, -0.7239, 1.5381)]
    [InlineData(2.0776, 0.0795, -1.1350, 0.9033, -0.0636, -0.5514, 0.9082)]
    public void Difference_follows_the_standard(double l1, double a1, double b1, double l2, double a2, double b2, double expected)
    {
        Assert.Equal(expected, ColorMatcher.Difference((l1, a1, b1), (l2, a2, b2)), 4);
        Assert.Equal(expected, ColorMatcher.Difference((l2, a2, b2), (l1, a1, b1)), 4);
    }
}
