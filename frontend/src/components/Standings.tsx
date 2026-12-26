import { formatPoints } from '../lib/format'
import type { Team } from '../lib/types'

/** Teams by total points; equal points share a rank. */
export function rankTeams(teams: Team[]) {
  return teams
    .map((team) => ({ ...team, rank: 1 + teams.filter((other) => other.total > team.total).length }))
    .sort((a, b) => a.rank - b.rank)
}

export function JokerBadge() {
  return (
    <span className="bg-brass text-bottle shrink-0 rounded px-[0.4em] font-bold" title="Joker: Diese Kategorie zählt doppelt">
      ×2
    </span>
  )
}

/** With `categoryId`, also shows the points from that category. */
export function Standings({ teams, categoryId }: { teams: Team[]; categoryId?: string }) {
  return (
    <ol className="w-full space-y-3">
      {rankTeams(teams).map((team) => (
        <li
          key={team.id}
          className={`flex items-baseline gap-5 rounded-xl border-2 px-6 py-4 ${team.rank === 1 ? 'border-brass bg-bar' : 'border-rail'}`}
        >
          <span className="font-display text-brass text-3xl">{team.rank}</span>
          <span className="min-w-0 flex-1 text-3xl font-bold break-words">{team.name}</span>
          {categoryId && team.jokerCategoryId === categoryId && (
            <span className="text-xl">
              <JokerBadge />
            </span>
          )}
          {categoryId && <span className="text-muted text-xl">+{formatPoints(team.categoryPoints)}</span>}
          <span className="font-display text-4xl tabular-nums">{formatPoints(team.total)}</span>
        </li>
      ))}
    </ol>
  )
}
