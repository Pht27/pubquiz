import { formatPoints } from '../lib/format'
import type { Team } from '../lib/types'

/** Teams by total points; equal points share a rank. */
export function rankTeams(teams: Team[]) {
  return teams
    .map((team) => ({ ...team, rank: 1 + teams.filter((other) => other.total > team.total).length }))
    .sort((a, b) => a.rank - b.rank)
}

export function Standings({ teams, showCategory = false }: { teams: Team[]; showCategory?: boolean }) {
  return (
    <ol className="w-full space-y-3">
      {rankTeams(teams).map((team) => (
        <li
          key={team.id}
          className={`flex items-baseline gap-5 rounded-xl border-2 px-6 py-4 ${team.rank === 1 ? 'border-brass bg-bar' : 'border-rail'}`}
        >
          <span className="font-display text-brass text-3xl">{team.rank}</span>
          <span className="min-w-0 flex-1 text-3xl font-bold break-words">{team.name}</span>
          {showCategory && <span className="text-muted text-xl">+{formatPoints(team.categoryPoints)}</span>}
          <span className="font-display text-4xl tabular-nums">{formatPoints(team.total)}</span>
        </li>
      ))}
    </ol>
  )
}
