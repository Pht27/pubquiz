import type { Results, Team } from './types'

/** Where a team did best, not counting the joker. Empty without any points; several if they are equal. */
export function bestCategories({ categories }: Results, team: Team) {
  const scored = categories.map(({ id, title, points }) => ({
    title,
    points: (points[team.id] ?? 0) / (team.jokerCategoryId === id ? 2 : 1),
  }))
  const best = Math.max(0, ...scored.map((c) => c.points))
  return best > 0 ? scored.filter((c) => c.points === best).map((c) => c.title) : []
}
