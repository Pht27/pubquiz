import type { Call } from '../../lib/hub'
import type { ReceivedView } from '../../lib/useQuiz'

/** If teams pick, how many categories of the pool are played. */
export function Rounds({ view, call }: { view: ReceivedView; call: Call }) {
  const { roundCount, plannedCount, phase } = view
  const pool = view.categories.length
  if (!view.teamsPick || pool === 0) return null
  // Rounds that are over or being picked cannot be taken back.
  const min = Math.max(1, plannedCount + (phase === 'picking' ? 1 : 0))
  return (
    <label className="border-rail flex flex-wrap items-center gap-3 rounded-xl border-2 p-4 text-lg font-semibold">
      Gespielt werden
      <select
        className="border-rail bg-bar rounded-lg border-2 px-3 py-2"
        value={roundCount}
        onChange={(e) => call('SetRounds', Number(e.target.value) === pool ? null : Number(e.target.value))}
      >
        {Array.from({ length: Math.max(0, pool - min + 1) }, (_, i) => min + i).map((n) => (
          <option key={n} value={n}>
            {n === pool ? `alle (${n})` : n}
          </option>
        ))}
      </select>
      von {pool} {pool === 1 ? 'Kategorie' : 'Kategorien'} im Pool
    </label>
  )
}
