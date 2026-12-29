namespace Pubquiz.Api;

// If teams pick: drawing and choosing the next category.
public partial class Quiz
{
    private const int PickOptionCount = 3;

    /// <summary>The quizmaster may also choose a category that was not drawn.</summary>
    public void PickCategory(string expectedStep, string categoryId)
    {
        if (expectedStep != Step || state.Phase != Phase.Picking) return;
        if (state.CategoryIds.IndexOf(categoryId) < state.PickedCount) throw new QuizException("Diese Kategorie steht nicht zur Wahl.");
        state.CategoryIds.Remove(categoryId);
        state.CategoryIds.Insert(state.PickedCount, categoryId);
        Go(Phase.Rules, state.PickedCount++);
    }

    /// <summary>Ends the quiz although there are categories left to pick.</summary>
    public void Finish()
    {
        if (state.Phase != Phase.Picking || state.PickedCount == 0) throw new QuizException("Das Quiz kann gerade nicht beendet werden.");
        Go(Phase.Final, state.PickedCount - 1);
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
