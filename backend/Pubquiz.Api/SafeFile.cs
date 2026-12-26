namespace Pubquiz.Api;

public static class SafeFile
{
    /// <summary>Writes to a temporary file first, so that a crash cannot leave a half-written file behind.</summary>
    public static async Task WriteAsync(string file, string text)
    {
        await File.WriteAllTextAsync(file + ".tmp", text);
        File.Move(file + ".tmp", file, overwrite: true);
    }
}
