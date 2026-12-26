namespace Pubquiz.Api;

// Teams, their corrections and jokers.
public partial class Quiz
{
    public Team Join(string name)
    {
        var team = new Team { Id = Guid.NewGuid().ToString("N"), Name = CheckName(name, null) };
        state.Teams.Add(team);
        return team;
    }

    public void Rename(string teamId, string name) => FindTeam(teamId).Name = CheckName(name, teamId);

    public void RemoveTeam(string teamId)
    {
        state.Teams.Remove(FindTeam(teamId));
        foreach (var key in state.Answers.Keys.Where(a => a.TeamId == teamId).ToList()) state.Answers.Remove(key);
        if (state.PickerId == teamId) DrawPicker();
    }

    public void Adjust(string teamId, double delta)
    {
        if (!double.IsFinite(delta)) throw new QuizException("Ungültige Punktzahl.");
        FindTeam(teamId).Adjustment += delta;
    }

    /// <summary>
    /// Once per quiz, a team may let a category count twice, before it sees the questions.
    /// The joker is only used up once somebody has answered, so it is not lost if the category is skipped after all.
    /// </summary>
    public void SetJoker(string teamId, string categoryId, bool enabled)
    {
        var team = FindTeam(teamId);
        if (state.Phase != Phase.Rules || Category!.Id != categoryId || HasAnswers(categoryId))
            throw new QuizException("Der Joker geht nur vor der ersten Frage.");
        if (!JokerAvailable(team)) throw new QuizException("Euer Joker ist schon eingesetzt.");
        if (enabled) team.JokerCategoryId = categoryId;
        else if (team.JokerCategoryId == categoryId) team.JokerCategoryId = null;
    }

    public bool JokerAvailable(Team team) => team.JokerCategoryId is not { } id || !HasAnswers(id);

    private string CheckName(string name, string? ownId)
    {
        name = name.Trim();
        if (name.Length is 0 or > 30) throw new QuizException("Der Teamname muss 1 bis 30 Zeichen haben.");
        if (state.Teams.Any(t => t.Id != ownId && string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase)))
            throw new QuizException("Diesen Teamnamen gibt es schon.");
        return name;
    }

    public Team FindTeam(string teamId) =>
        state.Teams.Find(t => t.Id == teamId) ?? throw new QuizException("Dieses Team gibt es nicht mehr.");
}
