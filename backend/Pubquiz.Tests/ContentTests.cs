using Pubquiz.Api;

namespace Pubquiz.Tests;

public class ContentTests
{
    [Fact]
    public void All_categories_are_valid()
    {
        var dir = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(dir, "content"))) dir = Path.GetDirectoryName(dir)!;
        Assert.NotEmpty(ContentLoader.Load(Path.Combine(dir, "content")));
    }

    [Theory]
    [InlineData("""{ "text": "Leer" }""", "exactly one of")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "B" }], "ordering": ["A", "B"] }""", "exactly one of")]
    [InlineData("""{ "fields": [] }""", "no fields")]
    [InlineData("""{ "fields": [{ "label": "Jahr", "solution": "früher", "tolerance": 2 }] }""", "whole number")]
    [InlineData("""{ "ordering": ["A", "B"], "hints": ["C"] }""", "hints need")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "B" }], "autoHints": true }""", "autoHints needs hints")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "B" }], "solutionVideo": "https://example.com" }""", "not a YouTube link")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "B" }], "cloze": "Ohne" }""", "cloze needs gaps")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "B" }], "cloze": "___ und ___" }""", "cloze needs gaps")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "B" }], "media": [{ "type": "image", "file": "fehlt.jpg" }] }""", "fehlt.jpg is missing")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "#000000" }], "coloring": "fehlt.svg" }""", "fehlt.svg is missing")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "schwarz" }], "coloring": "bild.svg" }""", "coloring needs fields")]
    [InlineData("""{ "ordering": ["A", "B"], "coloring": "bild.svg" }""", "coloring needs fields")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "#000000" }, { "label": "B", "solution": "#000000" }], "coloring": "bild.svg" }""", "no area 2")]
    [InlineData("""{ "matching": { "pairs": [] } }""", "matching needs pairs")]
    [InlineData("""{ "matching": { "pairs": [{ "prompt": "A", "answers": [] }] } }""", "matching needs pairs")]
    [InlineData("""{ "matching": { "pairs": [{ "prompt": { "name": "A" }, "answers": ["B"] }] } }""", "neither text nor images")]
    [InlineData("""{ "matching": { "pairs": [{ "prompt": { "images": ["fehlt.png"] }, "answers": ["B"] }] } }""", "fehlt.png is missing")]
    [InlineData("""{ "grouping": { "groups": [] } }""", "grouping needs groups")]
    [InlineData("""{ "grouping": { "groups": [{ "title": "X", "items": ["A"] }, { "title": "Y", "items": ["A"] }] } }""", "all different")]
    [InlineData("""{ "grouping": { "groups": [{ "title": "X", "items": ["A"], "image": "fehlt.png" }] } }""", "fehlt.png is missing")]
    [InlineData("""{ "ordering": ["A", "B"], "passage": "C" }""", "passage needs fields")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "B" }], "original": "bild.svg" }""", "original needs a passage")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "B" }], "passage": "C", "original": "fehlt.txt" }""", "fehlt.txt is missing")]
    [InlineData("""{ "parliament": { "parties": { "A": "#000000" }, "seats": {} } }""", "needs parties with seats")]
    [InlineData("""{ "parliament": { "parties": { "A": "#000000" }, "seats": { "B": 1 } } }""", "B is missing in parties")]
    [InlineData("""{ "parliament": { "parties": { "A": "rot" }, "seats": { "A": 1 } } }""", "need colors")]
    [InlineData("""{ "grouping": { "groups": [{ "title": "X", "items": ["A"] }], "titleDecoys": [{ "title": "X" }] } }""", "titles that are all different")]
    [InlineData("""{ "grouping": { "groups": [{ "title": "X", "items": ["A"] }], "titleDecoys": [{ "title": "Y", "image": "fehlt.png" }] } }""", "fehlt.png is missing")]
    [InlineData("""{ "ordering": ["A"] }""", "at least two items")]
    [InlineData("""{ "ordering": ["A", "A"] }""", "at least two items")]
    [InlineData("""{ "ordering": ["A", "B"], "nameItems": true }""", "a name for every item")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "B" }], "nameItems": true }""", "nameItems needs ordering")]
    public void Explains_problems_with_the_content(string question, string problem)
    {
        var root = Directory.CreateTempSubdirectory("pubquiz-test-");
        try
        {
            var folder = root.CreateSubdirectory("a").FullName;
            File.WriteAllText(Path.Combine(folder, "bild.svg"), """<svg><path data-area="1" fill="var(--c1, #999)"/></svg>""");
            File.WriteAllText(Path.Combine(folder, "category.json"), $$"""{ "title": "A", "questions": [{{question}}] }""");
            var message = Assert.Throws<InvalidDataException>(() => ContentLoader.Load(root.FullName)).Message;
            Assert.Contains("content/a/category.json: question 1:", message);
            Assert.Contains(problem, message);
        }
        finally { root.Delete(recursive: true); }
    }

    [Theory]
    [InlineData("Zeile 1\nZeile 2\n", "Zeile 1\nZeile 2")]
    [InlineData("\n", null)]
    public void Reads_the_original_of_a_passage_unless_it_is_empty(string file, string? expected)
    {
        var root = Directory.CreateTempSubdirectory("pubquiz-test-");
        try
        {
            var folder = root.CreateSubdirectory("a").FullName;
            File.WriteAllText(Path.Combine(folder, "a.txt"), file);
            File.WriteAllText(Path.Combine(folder, "category.json"),
                """{ "title": "A", "questions": [{ "passage": "P", "original": "a.txt", "fields": [{ "label": "A", "solution": "B" }] }] }""");
            Assert.Equal(expected, ContentLoader.Load(root.FullName)[0].Questions[0].OriginalText);
        }
        finally { root.Delete(recursive: true); }
    }

    [Theory]
    [InlineData("[\"A\", \"B\"]", "[\"C\", \"D\"]", true)]
    [InlineData("[\"A\", \"B\"]", "[\"C\"]", false)]
    public void Groups_must_be_equally_large(string first, string second, bool valid)
    {
        var root = Directory.CreateTempSubdirectory("pubquiz-test-");
        try
        {
            File.WriteAllText(Path.Combine(root.CreateSubdirectory("a").FullName, "category.json"),
                $$"""{ "title": "A", "questions": [{ "grouping": { "groups": [{ "title": "X", "items": {{first}} }, { "title": "Y", "items": {{second}} }] } }] }""");
            if (valid) Assert.Single(ContentLoader.Load(root.FullName));
            else Assert.Contains("equally large", Assert.Throws<InvalidDataException>(() => ContentLoader.Load(root.FullName)).Message);
        }
        finally { root.Delete(recursive: true); }
    }

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=ymtTUPqSFcM&t=4m10s", "ymtTUPqSFcM", 250)]
    [InlineData("https://www.youtube.com/watch?v=YiWllGdMITE&t=2m23s&end=172", "YiWllGdMITE", 143, 172)]
    [InlineData("https://www.youtube.com/watch?t=250&v=ymtTUPqSFcM", "ymtTUPqSFcM", 250)]
    [InlineData("https://youtu.be/_o6-JyISBcA?si=abc&t=90", "_o6-JyISBcA", 90)]
    [InlineData("https://www.youtube.com/shorts/1WLAn6QohjQ", "1WLAn6QohjQ", 0)]
    public void Understands_youtube_links(string url, string id, int start, int? end = null) =>
        Assert.Equal(new YouTubeVideo(id, start, end, url), YouTubeVideo.Parse(url));

    [Fact]
    public void Rejects_other_links() => Assert.Null(YouTubeVideo.Parse("https://example.com/watch?v=ymtTUPqSFcM"));
}
