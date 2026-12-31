namespace Pubquiz.Api;

public enum Role { Screen, Team, Master }

public record CategoryView(string Id, string Title, string? Subtitle, string[] Rules, int QuestionCount);
// Solutions and item names are only set for the quizmaster and during the reveal.
public record FieldView(string Label, double Points, string? Solution, bool IsNumber = false);
public record ItemView(string Label, string? Text, string[] Images, string? Name, string? Alt);
/// <summary><paramref name="Counts"/>: how many options belong to each prompt.</summary>
public record MatchingView(ItemView[] Prompts, ItemView[] Options, int[] Counts, int[][]? Solutions);
public record GroupSolutionView(string Title, int[] Items, string? Image);
/// <summary><paramref name="TitleOptions"/>: the titles to choose from, or null if teams have to come up with them.</summary>
public record GroupingView(ItemView[] Items, int GroupCount, int GroupSize, string? TitleLabel, TitleOption[]? TitleOptions, GroupSolutionView[]? Solutions);
/// <summary><paramref name="Solution"/> lists the indexes of the items in the right order.</summary>
public record OrderingView(ItemView[] Items, int[]? Solution, bool NameItems);
public record PartyView(string Name, string Color);
/// <summary>
/// <paramref name="Seats"/> has one entry per slot; <paramref name="Solution"/> the index of the party for each.
/// <paramref name="OthersShare"/> is the percentage of the <paramref name="Others"/>, which are no slot.
/// </summary>
public record ParliamentView(PartyView[] Parties, int[] Seats, int Others, string OthersShare, int[]? Solution);
/// <summary>
/// <paramref name="Items"/> has only the visible hints unless solutions may be seen;
/// <paramref name="Worth"/> is what an answer given now is worth.
/// </summary>
public record HintsView(ItemView[] Items, int Shown, int Total, double Worth, bool Auto);
public record MediaView(MediaType Type, string Url);
public record QuestionView(string? Text, string? Cloze, MediaView[] Media, bool AnyOrder)
{
    public MediaView[] SolutionMedia { get; init; } = [];
    public YouTubeVideo? SolutionVideo { get; init; }
    public string? SolutionText { get; init; }
    public string? Passage { get; init; }
    public string? Original { get; init; }
    public HintsView? Hints { get; init; }
    public string? Note { get; init; }

    // Set by the kind of the question; Fields has one entry per slot.
    public FieldView[] Fields { get; init; } = [];
    public MatchingView? Matching { get; init; }
    public GroupingView? Grouping { get; init; }
    public OrderingView? Ordering { get; init; }
    public string? Coloring { get; init; }
    public ParliamentView? Parliament { get; init; }
}
public record TimerView(double RemainingMs, double TotalMs);
/// <summary><paramref name="InOrder"/>: for ordering, the chosen items that are in the right order among themselves.</summary>
public record AnswerView(string TeamId, string[] Values, double[] Points, bool[] Graded, int[]? InOrder);
/// <summary><paramref name="CategoryPoints"/> are converted and doubled by the joker, unlike the points of single answers.</summary>
public record TeamView(string Id, string Name, bool Connected, bool HasAnswered, double Total, double CategoryPoints,
    string? JokerCategoryId, bool JokerAvailable);
public record GradingView(int QuestionIndex, QuestionView Question, AnswerView[] Answers);
public record QuestionReviewView(QuestionView Question, AnswerView Answer);
public record CategoryReviewView(CategoryView Category, double RawPoints, double MaxRawPoints, double Points, QuestionReviewView[] Questions);
/// <summary>A team's own answers to everything that was played. <paramref name="Adjustment"/> is the quizmaster's manual correction.</summary>
public record ReviewView(CategoryReviewView[] Categories, double Adjustment);
/// <summary><paramref name="Points"/> by team id, converted and doubled by the joker.</summary>
public record CategoryResultView(string Id, string Title, Dictionary<string, double> Points);
/// <summary>For the summary and the certificates. <paramref name="Adjustments"/> are the quizmaster's manual corrections by team id.</summary>
public record ResultsView(DateTimeOffset PlayedAt, CategoryResultView[] Categories, Dictionary<string, double> Adjustments);
/// <summary><paramref name="Selected"/>: whether the question is played in this quiz.</summary>
public record QuestionOptionView(string Key, string Title, string? Detail, string? Image, bool Selected);
public record QuestionOptionsView(string CategoryId, QuestionOptionView[] Questions);
/// <summary><paramref name="Options"/> is only filled while categories can be chosen.</summary>
public record MasterView(int SettledCount, CategoryView[] Catalog, QuestionOptionsView[] Options, GradingView[] Grading);

/// <summary><paramref name="FirstCategoryId"/> is null if the lot decides; teams and screen only get it once the quiz has started.</summary>
public record QuizView(
    string Code,
    long Version,
    string Step,
    Phase Phase,
    int CategoryIndex,
    int QuestionIndex,
    CategoryView[] Categories,
    bool TeamsPick,
    string? FirstCategoryId,
    int PlannedCount,
    int RoundCount,
    string? PickerId,
    string[] PickOptions,
    CategoryView? Category,
    QuestionView? Question,
    bool InputOpen,
    TimerView? Timer,
    bool StandingsShown,
    MediaCommand? MediaCommand,
    SoundCommand? SoundCommand,
    TeamView[] Teams,
    AnswerView[] Answers,
    ReviewView? Review,
    ResultsView? Results,
    MasterView? Master);
