import { useState } from 'react'
import { JokerBadge } from '../../components/Standings'
import { formatPoints } from '../../lib/format'
import type { Call } from '../../lib/hub'
import type { Team } from '../../lib/types'

export function Teams({ teams, categoryId, showAnswered, call }: { teams: Team[]; categoryId?: string; showAnswered: boolean; call: Call }) {
  const [editing, setEditing] = useState(false)

  const rename = (team: Team) => {
    const name = prompt('Neuer Teamname', team.name)
    if (name) void call('RenameTeam', team.id, name)
  }
  const remove = (team: Team) => {
    if (confirm(`Team „${team.name}“ mit allen Antworten entfernen?`)) void call('RemoveTeam', team.id)
  }

  return (
    <section className="border-rail space-y-3 rounded-xl border-2 p-4">
      <div className="flex items-center justify-between">
        <h2 className="text-xl font-bold">Teams</h2>
        {teams.length > 0 && (
          <button className="text-brass font-semibold" onClick={() => setEditing(!editing)}>
            {editing ? 'Fertig' : 'Bearbeiten'}
          </button>
        )}
      </div>
      {teams.length === 0 && <p className="text-muted">Noch hat sich kein Team angemeldet.</p>}
      {teams.map((team) => (
        <div key={team.id} className="space-y-2">
          <div className="flex items-baseline gap-2">
            <span className="min-w-0 flex-1 font-semibold break-words">{team.name}</span>
            {categoryId && team.jokerCategoryId === categoryId && <JokerBadge />}
            {!team.connected && <span className="text-wrong text-sm">offline</span>}
            {showAnswered && team.hasAnswered && <span className="text-correct text-sm">hat geantwortet</span>}
            <span className="font-display text-xl">{formatPoints(team.total)}</span>
          </div>
          {editing && (
            <div className="flex flex-wrap gap-1 text-sm">
              <button className="btn" onClick={() => call('Adjust', team.id, -0.5)}>
                −0,5
              </button>
              <button className="btn" onClick={() => call('Adjust', team.id, 0.5)}>
                +0,5
              </button>
              <button className="btn" onClick={() => rename(team)}>
                Umbenennen
              </button>
              <button className="btn" onClick={() => remove(team)}>
                Entfernen
              </button>
            </div>
          )}
        </div>
      ))}
    </section>
  )
}
