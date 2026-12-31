namespace Pubquiz.Api;

// Drawing and choosing the next category.
public partial class Quiz
{
    private const int PickOptionCount = 3;

    /// <summary>
    /// The quizmaster may also choose a category that was not drawn, or choose during the standings.
    /// Then nothing is drawn at all, and a fixed order continues with that category.
    /// </summary>
    public void PickCategory(string expectedStep, string categoryId)
    {
        if (expectedStep != Step || state.Phase is not (Phase.Picking or Phase.Standings)) return;
        var position = SettledCount;
        if (state.CategoryIds.IndexOf(categoryId) < position) throw new QuizException("Diese Kategorie steht nicht zur Wahl.");
        state.CategoryIds.Remove(categoryId);
        state.CategoryIds.Insert(position, categoryId);
        if (state.Phase == Phase.Standings) (state.PickerId, state.PickOptions) = (null, []);
        if (state.TeamsPick) state.PickedCount++;
        Go(Phase.Rules, position);
    }

    /// <summary>Ends the quiz although there are categories left.</summary>
    public void Finish()
    {
        if (state.Phase != Phase.Standings && (state.Phase != Phase.Picking || state.PickedCount == 0)) throw new QuizException("Das Quiz kann gerade nicht beendet werden.");
        Go(Phase.Final, state.Phase == Phase.Picking ? state.PickedCount - 1 : state.CategoryIndex);
        PlaySound(Sound.Winner);
    }

    /// <summary>
    /// There is no last team yet, so the quizmaster or the lot decides. The lot keeps a category that already has answers.
    /// </summary>
    private void StartFirstCategory()
    {
        var index = state.CategoryIds.FindIndex(id => id == state.FirstCategoryId);
        if (index < 0) index = state.CategoryIds.FindIndex(HasAnswers);
        if (index < 0) index = Random.Shared.Next(state.CategoryIds.Count);
        var id = state.CategoryIds[index];
        state.CategoryIds.RemoveAt(index);
        state.CategoryIds.Insert(0, id);
        state.PickedCount = 1;
    }

    private void StartPicking()
    {
        Go(Phase.Picking, state.PickedCount);
        DrawPicker();
        state.PickOptions = [];
        DrawPickOptions();
    }

    /// <summary>Fills up the options with random unplayed categories; options that are still available stay.</summary>
    private void DrawPickOptions()
    {
        var unplayed = state.CategoryIds.Skip(state.PickedCount).ToArray();
        Random.Shared.Shuffle(unplayed);
        state.PickOptions = state.PickOptions.Intersect(unplayed).Union(unplayed).Take(PickOptionCount).ToList();
    }

    /// <summary>The team with the fewest points picks; ties are decided by lot.</summary>
    private void DrawPicker()
    {
        var last = state.Teams.GroupBy(Scores.Total).MinBy(g => g.Key)?.ToArray() ?? [];
        state.PickerId = last.Length == 0 ? null : last[Random.Shared.Next(last.Length)].Id;
    }
}
