using Pubquiz.Api;

namespace Pubquiz.Tests;

public class QuestionTests
{
    private static string Indexes(int[] indexes) => string.Join(',', indexes);

    [Fact]
    public void Question_keys_ignore_solutions()
    {
        var question = new Question([new Field("Stadt", "TODO")], Text: "Wo?");
        Assert.Equal(question.Key, new Question([new Field("Stadt", "Kairo", ["Cairo"])], Text: "Wo?").Key);
        Assert.NotEqual(question.Key, new Question([new Field("Stadt", "TODO")], Text: "Wer?").Key);
    }

    [Fact]
    public void Gaps_may_repeat_and_fields_may_have_no_gap()
    {
        Assert.Equal([0, 1], new Question([], Cloze: "___ und ___").Gaps);
        Assert.Equal([0, 0], new Question([], Cloze: "___1 war stark. ___1 lachte.").Gaps);
    }

    [Fact]
    public void Any_order_accepts_swapped_answers_but_each_only_once()
    {
        var question = new Question([new("1", "Markus Söder", ["Söder"]), new("2", "Robert Habeck")], AnyOrder: true);
        Assert.Equal([1, 1], question.Kind.Suggest(["Robert Habeck", "Söder"], 1));
        Assert.Equal([1, 0], question.Kind.Suggest(["Söder", "Markus Söder"], 1));
        Assert.Equal([0, 1], question.Kind.Suggest(["", "Söder"], 1));
    }

    [Theory]
    [InlineData("1996", 1, 3)]
    [InlineData("1996", 3, 1)]
    [InlineData("1994", 1, 2.5)]
    [InlineData("1998", 2, 1.5)]
    [InlineData(" 1997 ", 3, 0.5)]
    [InlineData("1993", 1, 0)]
    [InlineData("", 1, 0)]
    public void Years_may_be_slightly_off(string answer, int hints, double expected) =>
        Assert.Equal([expected], new Question([new Field("Jahr", "1996", Points: 3, Tolerance: 2)]).Kind.Suggest([answer], hints));

    [Theory]
    [InlineData("#e1020c", "#ff0000", 1)]
    [InlineData("#0066b1", "#0000ff", 0.5)]
    [InlineData("#0066b1", "#00a651", 0)]
    [InlineData("#ffffff", "#eeeeee", 1)]
    [InlineData("#ffb114", "#ffe000", 1)]
    [InlineData("#000000", "#404040", 0.5)]
    [InlineData("#f0282d", "#808080", 0)]
    [InlineData("#ffffff", "#000000", 0)]
    [InlineData("#ffffff", "", 0)]
    [InlineData("#ffffff", "weiß", 0)]
    public void Similar_colors_get_points(string solution, string answer, double expected) =>
        Assert.Equal([expected * 2], new Question([new Field("x", solution, Points: 2)], Coloring: "x.svg").Kind.Suggest([answer], 1));

    [Fact]
    public void Matching_counts_correct_options_and_ignores_surplus_ones()
    {
        var question = new Question(Matching: new Matching(
            [new(new("Kind 1"), [new("Mama"), new("Papa")]), new(new("Kind 2"), [new("Oma")])], [new("Fremder")]));
        var board = MatchBoard.From(question.Matching!);
        Assert.Equal(4, board.Options.Length);

        var wrong = board.Options.ToList().FindIndex(o => o.Text == "Fremder");
        Assert.Equal([2, 0], question.Kind.Suggest([Indexes(board.Solutions[0]), $"{wrong},{board.Solutions[1][0]}"], 1));
        Assert.Equal([1, 1], question.Kind.Suggest([$"{board.Solutions[0][1]}", Indexes(board.Solutions[1])], 1));
        Assert.Equal([0, 0], question.Kind.Suggest(["", "x"], 1));
    }

    [Theory]
    [InlineData("275", 1)]
    [InlineData("288", 1)]
    [InlineData("262", 1)]
    [InlineData("289", 0.5)]
    [InlineData("248", 0.5)]
    [InlineData("303", 0)]
    [InlineData("247", 0)]
    public void Full_tolerance_gives_all_points(string answer, double expected) =>
        Assert.Equal([expected], new Question([new Field("Pisten", "275", Tolerance: 27, FullTolerance: 13)]).Kind.Suggest([answer], 1));

    [Theory]
    [InlineData("0 1 2", "1 1 1")]
    [InlineData("0 2 1", "1 1 1")] // B and C have equally many seats
    [InlineData("0 1 1", "1 1 0")]
    [InlineData("1 0 3", "0 0 0")] // D is not in the parliament
    [InlineData("  9", "0 0 0")]
    public void Parties_with_equally_many_seats_may_be_swapped(string answer, string expected)
    {
        var question = new Question(Parliament: new Parliament(
            new() { ["A"] = "#000000", ["B"] = "#111111", ["C"] = "#222222", ["D"] = "#333333" }, new() { ["A"] = 5, ["B"] = 2, ["C"] = 2 }, 1));
        Assert.Equal(expected.Split(' ').Select(double.Parse), question.Kind.Suggest(answer.Split(' '), 1));

        var hidden = question.Kind.AddTo(new QuestionView(null, null, [], false), new ViewContext("x", ShowSolution: false));
        Assert.Equal(["50,0 %", "20,0 %", "20,0 %"], hidden.Fields.Select(f => f.Label));
        Assert.All(hidden.Fields, f => Assert.Null(f.Solution));
        Assert.Null(hidden.Parliament!.Solution);
        var shown = question.Kind.AddTo(hidden, new ViewContext("x", ShowSolution: true));
        Assert.Equal(["A", "B oder C", "B oder C"], shown.Fields.Select(f => f.Solution));
        Assert.Equal("A 50,0 % · B 20,0 % · C 20,0 %", question.Kind.Summary);
    }

    [Fact]
    public void Groups_count_in_any_order_and_only_once()
    {
        var question = new Question(Grouping: new Grouping(
            [new("Farben", [new("rot"), new("blau"), new("gelb")]), new("Tiere", [new("Hund"), new("Katze"), new("Maus")])]));
        var colors = GroupBoard.From(question.Grouping!).Solutions[0];
        var animals = GroupBoard.From(question.Grouping!).Solutions[1];

        Assert.Equal([1, 1, 1, 0], question.Kind.Suggest([Indexes(animals), "Tier", Indexes(colors), "Autos"], 1));
        Assert.Equal([1, 1, 0, 0], question.Kind.Suggest([Indexes(colors), "Farben", Indexes(colors), "Farben"], 1));
        // Two of three are enough to recognize what the title refers to.
        Assert.Equal([0, 1, 0, 0], question.Kind.Suggest([$"{colors[0]},{colors[1]},{animals[0]}", "Farben", "", ""], 1));
    }

    [Fact]
    public void Titles_to_choose_include_decoys_and_have_to_match_exactly()
    {
        var question = new Question(Grouping: new Grouping(
            [new("Mars", [new("a"), new("b")], Image: "m.svg"), new("Henkel", [new("c"), new("d")])], TitleDecoys: [new("Edeka")]));
        var solutions = GroupBoard.From(question.Grouping!).Solutions;
        Assert.Equal([1, 1, 1, 0], question.Kind.Suggest([Indexes(solutions[0]), "Mars", Indexes(solutions[1]), "Edeka"], 1));
        Assert.Equal([1, 0, 0, 0], question.Kind.Suggest([Indexes(solutions[1]), "Henkl", "", ""], 1));

        var view = question.Kind.AddTo(new QuestionView(null, null, [], false), new ViewContext("x", ShowSolution: false)).Grouping!;
        Assert.Equal([new("Edeka"), new("Henkel"), new("Mars", "/media/x/m.svg")], view.TitleOptions!);
        Assert.Null(view.Solutions);
    }

    [Theory]
    [InlineData("ABCDE", 4)]
    [InlineData("BCDEA", 3)] // only A is out of place
    [InlineData("BADCE", 2)]
    [InlineData("EDCBA", 0)]
    [InlineData("ACE", 2)] // not placed counts like taken out
    [InlineData("AAB", 1)]
    [InlineData("C", 0)]
    [InlineData("", 0)]
    public void Order_loses_a_point_for_each_item_in_the_way(string answer, double expected)
    {
        var question = new Question(Ordering: "ABCDE".Select(c => new Item(c.ToString())).ToArray());
        var items = OrderBoard.From(question.Ordering!).Items.Select(i => i.Text![0]).ToList();
        Assert.Equal([4], question.Kind.MaxPoints);
        Assert.Equal([expected], question.Kind.Suggest([string.Join(',', answer.Select(c => items.IndexOf(c)))], 1));
    }

    [Theory]
    [InlineData("ABCD", "ABCD")]
    [InlineData("DABC", "ABC")] // only D is out of place
    [InlineData("DCBA", "D")]
    [InlineData("AD", "AD")]
    [InlineData("?A?D", "AD")] // does not exist
    [InlineData("", "")]
    public void Finds_the_items_in_order(string answer, string expected)
    {
        var question = new Question(Ordering: "ABCD".Select(c => new Item(c.ToString())).ToArray());
        var items = string.Concat(OrderBoard.From(question.Ordering!).Items.Select(i => i.Text));
        var value = string.Join(',', answer.Select(c => c == '?' ? 9 : items.IndexOf(c)));
        Assert.Equal(expected, string.Concat(question.Kind.ItemsInOrder([value])!.Select(i => items[i])));
    }

    [Theory]
    [InlineData("123", "Mars,Jupiter,Saturn", 2, 3)]
    [InlineData("123", ",,", 2, 0)]
    [InlineData("123", "Mars,Pluto,Saturn", 2, 2)] // an unknown name leaves the picture where it belongs
    [InlineData("132", "Mars,Saturn,Jupiter", 2, 1)] // mixed up, but in order by the given names
    [InlineData("123", "Mars,Saturn,Jupiter", 1, 1)]
    [InlineData("123", "Mars,Mars,Mars", 0, 1)]
    [InlineData("", "Mars,Jupiter,Saturn", 0, 3)]
    public void Order_counts_by_the_names_that_were_given(string order, string names, double orderPoints, double namePoints)
    {
        string[] planets = ["Mars", "Jupiter", "Saturn"];
        var question = new Question(Ordering: planets.Select((p, i) => new Item(Images: [$"{i + 1}.webp"], Name: p)).ToArray(), NameItems: true);
        var items = OrderBoard.From(question.Ordering!).Items.Select(i => i.Images![0][0]).ToList();
        var given = names.Split(',');
        var points = question.Kind.Suggest([string.Join(',', order.Select(c => items.IndexOf(c))), .. items.Select(c => given[c - '1'])], 1);

        Assert.Equal([2, 1, 1, 1], question.Kind.MaxPoints);
        Assert.Equal(orderPoints, points[0]);
        Assert.Equal(namePoints, points[1..].Sum());
    }

    [Fact]
    public void Names_to_guess_are_hidden_until_the_solution_is_shown()
    {
        var question = new Question(Ordering: [new Item("A", Name: "Eins"), new Item("B", Name: "Zwei")], NameItems: true);
        FieldView[] Fields(bool showSolution) => question.Kind.AddTo(new QuestionView(null, null, [], false), new ViewContext("x", showSolution)).Fields;
        Assert.All(Fields(false), f => Assert.Null(f.Solution));
        Assert.Equal(["Eins", "Zwei"], Fields(true)[1..].Select(f => f.Solution).Order());
    }
}
