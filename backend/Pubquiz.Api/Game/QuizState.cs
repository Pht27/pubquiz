namespace Pubquiz.Api;

/// <summary>Saved as numbers, so new phases go to the end.</summary>
public enum Phase { Lobby, Rules, Question, Grading, Reveal, Standings, Final, Picking }

public class Team
{
    public required string Id { get; init; }
    public required string Name { get; set; }
    /// <summary>Manual correction by the quizmaster, on top of the graded answers.</summary>
    public double Adjustment { get; set; }
    /// <summary>The category that counts twice for this team.</summary>
    public string? JokerCategoryId { get; set; }
}

/// <summary>One team's answer to one question; one entry per slot, see <see cref="QuestionKind"/>.</summary>
public class Answer
{
    public required string[] Values { get; set; }
    /// <summary>Points set by the quizmaster; null means the automatic suggestion counts.</summary>
    public required double?[] Points { get; init; }
    /// <summary>How many hints were visible when the answer was last changed.</summary>
    public int HintsUsed { get; set; } = 1;
}

/// <summary>The persisted state of the running quiz.</summary>
public class QuizState
{
    public required string Code { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    /// <summary>Quizzes are often prepared days before; null until the start.</summary>
    public DateTimeOffset? StartedAt { get; set; }
    /// <summary>Increases with every change, so clients can drop outdated views.</summary>
    public long Version { get; set; }
    public Phase Phase { get; set; }
    /// <summary>In playing order. If teams pick, those after <see cref="PickedCount"/> are still up for choice.</summary>
    public List<string> CategoryIds { get; set; } = [];
    /// <summary>The last team picks the next category, instead of a fixed order.</summary>
    public bool TeamsPick { get; set; }
    /// <summary>If teams pick: the category to start with; null draws it by lot.</summary>
    public string? FirstCategoryId { get; set; }
    public int PickedCount { get; set; }
    /// <summary>If teams pick: how many categories to play from the pool; null means all.</summary>
    public int? Rounds { get; set; }
    /// <summary>The team that picks now or picked last; null if there are no teams.</summary>
    public string? PickerId { get; set; }
    /// <summary>The categories drawn for the team to pick from.</summary>
    public List<string> PickOptions { get; set; } = [];
    /// <summary>Keys of the questions to play per category. Categories without an entry use all questions.</summary>
    public Dictionary<string, string[]> Selections { get; set; } = [];
    public int CategoryIndex { get; set; }
    public int QuestionIndex { get; set; }
    public bool Locked { get; set; }
    public DateTimeOffset? TimerEndsAt { get; set; }
    public double TimerTotalSeconds { get; set; }
    public List<Team> Teams { get; init; } = [];
    public Dictionary<AnswerId, Answer> Answers { get; init; } = [];
    /// <summary>Number of visible hints per question; the first is always visible.</summary>
    public Dictionary<QuestionId, int> HintsShown { get; init; } = [];
    /// <summary>
    /// Keys of all questions, selected or not, that a category had when the first answer came in.
    /// So points and order stay the same if the content changes.
    /// </summary>
    public Dictionary<string, string[]> QuestionKeys { get; init; } = [];
    /// <summary>Whether the screen shows the standings on top of the current step.</summary>
    public bool StandingsShown { get; set; }
    /// <summary>Last play/pause command for the screen.</summary>
    public MediaCommand? MediaCommand { get; set; }
    /// <summary>Last sound effect for the screen.</summary>
    public SoundCommand? SoundCommand { get; set; }

    /// <summary>The category with only the questions of this quiz.</summary>
    public Category Played(Category category) =>
        category.With(Selections.GetValueOrDefault(category.Id), QuestionKeys.GetValueOrDefault(category.Id));

    public void RememberQuestions(Category category) => QuestionKeys.TryAdd(category.Id, category.Questions.Select(q => q.Key).ToArray());

    /// <summary>Moves everything that is stored for a question to another key.</summary>
    public void RenameQuestion(string categoryId, string from, string to)
    {
        var (source, target) = (new QuestionId(categoryId, from), new QuestionId(categoryId, to));
        foreach (var id in Answers.Keys.Where(a => a.Question == source).ToList())
            if (Answers.Remove(id, out var answer)) Answers[id with { Question = target }] = answer;
        if (HintsShown.Remove(source, out var shown)) HintsShown[target] = shown;
        foreach (var keys in new[] { Selections, QuestionKeys }.Select(d => d.GetValueOrDefault(categoryId)).OfType<string[]>())
            keys.AsSpan().Replace(from, to);
    }
}

public enum MediaAction { Play, Pause, Restart }

/// <summary>The reveal may have both sounds of the question and a YouTube video.</summary>
public enum MediaTarget { Files, YouTube }

/// <summary>Whatever is not the <paramref name="Target"/> falls silent, so that only one thing plays at a time.</summary>
public record MediaCommand(MediaAction Action, long Nonce, MediaTarget Target = MediaTarget.Files);

/// <summary>Files in frontend/public/sounds.</summary>
public enum Sound { Intro, Think1, Think2, InputClosed, Grading, Winner }

/// <summary>Replaces whatever sound is playing; null means silence.</summary>
public record SoundCommand(Sound? Sound, long Nonce);
