using System.Globalization;
using System.Text.RegularExpressions;

namespace Pubquiz.Api;

/// <summary>Suggests how much a picked color ("#rrggbb") is worth, by how different the two colors look to people.</summary>
public static partial class ColorMatcher
{
    /// <summary>Up to here, a color counts fully. Phones differ in how they show colors, so this is lenient:
    /// yellow passes for a yellowish orange, but dark gray not for black.</summary>
    private const double Close = 17;
    /// <summary>Up to here, it is the right color in a wrong shade, which gives half the points.
    /// Much higher, and gray would get them for almost any color.</summary>
    private const double Similar = 28;

    public static bool IsColor(string text) => ColorPattern().IsMatch(text);

    /// <summary>1, 0.5 or 0.</summary>
    public static double Share(string solution, string answer) =>
        !IsColor(answer) ? 0 : Difference(solution, answer) switch { <= Close => 1, <= Similar => 0.5, _ => 0 };

    /// <summary>The standard formula CIEDE2000: 0 is identical, about 2 is just noticeable, black and white are 100 apart.</summary>
    public static double Difference(string first, string second) => Difference(ToLab(first), ToLab(second));

    public static double Difference((double L, double A, double B) x, (double L, double A, double B) y)
    {
        static double Pow7(double c) => Math.Pow(c, 7) / (Math.Pow(c, 7) + Math.Pow(25, 7));
        static double Cos(double degrees) => Math.Cos(double.DegreesToRadians(degrees));
        static double Sin(double degrees) => Math.Sin(double.DegreesToRadians(degrees));
        static double Hue(double a, double b) => (double.RadiansToDegrees(Math.Atan2(b, a)) + 360) % 360;

        var stretch = 1 + 0.5 * (1 - Math.Sqrt(Pow7((double.Hypot(x.A, x.B) + double.Hypot(y.A, y.B)) / 2)));
        var (a1, a2) = (x.A * stretch, y.A * stretch);
        var (c1, c2) = (double.Hypot(a1, x.B), double.Hypot(a2, y.B));
        var (h1, h2) = (Hue(a1, x.B), Hue(a2, y.B));
        // Without chroma there is no hue.
        var isGray = c1 * c2 == 0;
        var turn = isGray ? 0 : (h2 - h1 + 540) % 360 - 180;

        var deltaL = y.L - x.L;
        var deltaC = c2 - c1;
        var deltaH = 2 * Math.Sqrt(c1 * c2) * Sin(turn / 2);
        var l = (x.L + y.L) / 2;
        var c = (c1 + c2) / 2;
        var h = isGray ? h1 + h2 : (h1 + turn / 2 + 360) % 360;

        var t = 1 - 0.17 * Cos(h - 30) + 0.24 * Cos(2 * h) + 0.32 * Cos(3 * h + 6) - 0.2 * Cos(4 * h - 63);
        var partL = deltaL / (1 + 0.015 * Math.Pow(l - 50, 2) / Math.Sqrt(20 + Math.Pow(l - 50, 2)));
        var partC = deltaC / (1 + 0.045 * c);
        var partH = deltaH / (1 + 0.015 * c * t);
        var rotation = -2 * Math.Sqrt(Pow7(c)) * Sin(60 * Math.Exp(-Math.Pow((h - 275) / 25, 2)));
        return Math.Sqrt(partL * partL + partC * partC + partH * partH + rotation * partC * partH);
    }

    private static (double L, double A, double B) ToLab(string color)
    {
        double Channel(int start)
        {
            var value = int.Parse(color.AsSpan(start, 2), NumberStyles.HexNumber) / 255.0;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }
        static double Curve(double t) => t > 216.0 / 24389 ? Math.Cbrt(t) : (24389.0 / 27 * t + 16) / 116;

        var (r, g, b) = (Channel(1), Channel(3), Channel(5));
        var x = Curve((0.4124564 * r + 0.3575761 * g + 0.1804375 * b) / 0.95047);
        var y = Curve(0.2126729 * r + 0.7151522 * g + 0.0721750 * b);
        var z = Curve((0.0193339 * r + 0.1191920 * g + 0.9503041 * b) / 1.08883);
        return (116 * y - 16, 500 * (x - y), 200 * (y - z));
    }

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex ColorPattern();
}
