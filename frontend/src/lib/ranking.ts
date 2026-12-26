import type { Team } from './types'

/** Teams by total points; equal points share a rank. */
export function rankTeams(teams: Team[]) {
  return teams
    .map((team) => ({ ...team, rank: 1 + teams.filter((other) => other.total > team.total).length }))
    .sort((a, b) => a.rank - b.rank)
}
