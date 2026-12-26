import type { Team } from './types'

/** Answers count as soon as they arrive, so the standings during a category would tell which ones are right. */
export const withoutCategory = (teams: Team[]) => teams.map((team) => ({ ...team, total: team.total - team.categoryPoints }))

/** Teams by total points; equal points share a rank. */
export function rankTeams(teams: Team[]) {
  return teams
    .map((team) => ({ ...team, rank: 1 + teams.filter((other) => other.total > team.total).length }))
    .sort((a, b) => a.rank - b.rank)
}
