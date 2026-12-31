import { formatPoints, signed } from '../../lib/format'
import type { rankTeams } from '../../lib/ranking'
import type { Results } from '../../lib/types'

interface Props {
  teams: ReturnType<typeof rankTeams>
  results: Results
  occasion: string
  date: string
}

/** All teams side by side, the best one first. */
export function Summary({ teams, results, occasion, date }: Props) {
  const { categories, adjustments } = results
  // Names stand upright if a word would not fit into its column.
  const longestWord = Math.max(...teams.flatMap((t) => t.name.split(/[\s-]/)).map((word) => word.length))
  const isUpright = teams.length > 5 || longestWord * teams.length > 40
  // So that every category there is fits on one page.
  const isDense = categories.length > 14
  const cell = `${isDense ? 'py-[0.2cqw]' : 'py-[0.75cqw]'} text-right tabular-nums`
  return (
    <article className="sheet">
      <div className={`absolute inset-[8cqw] ${isDense ? 'text-[1.8cqw] leading-tight' : 'text-[2.1cqw] leading-snug'}`}>
        <header className="border-bottle flex items-end justify-between gap-[4cqw] border-b-[0.7cqw] pb-[2cqw]">
          <h1 className="font-display min-w-0 text-[6cqw] leading-none break-words">{occasion}</h1>
          <p className="shrink-0">{date}</p>
        </header>
        <table className="mt-[4cqw] w-full table-fixed border-collapse">
          <thead>
            <tr className="align-bottom">
              <th className="w-[30cqw]" />
              {teams.map((team) => (
                <th key={team.id} className="pb-[1cqw] pl-[1cqw] text-right font-bold">
                  <span className={isUpright ? 'inline-block rotate-180 text-left [writing-mode:vertical-rl]' : 'break-words'}>
                    {team.name}
                  </span>
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {categories.map(({ id, title, points }) => {
              const best = Math.max(...teams.map((t) => points[t.id]))
              return (
                <tr key={id} className="border-bottle/25 border-t-[0.12cqw]">
                  <th className="text-left font-normal">{title}</th>
                  {teams.map((team) => (
                    <td key={team.id} className={`${cell} ${best > 0 && points[team.id] === best ? 'font-bold' : ''}`}>
                      {formatPoints(points[team.id])}
                      {team.jokerCategoryId === id && '*'}
                    </td>
                  ))}
                </tr>
              )
            })}
            {teams.some((t) => adjustments[t.id] !== 0) && (
              <tr className="border-bottle/25 border-t-[0.12cqw]">
                <th className="text-left font-normal">Korrektur</th>
                {teams.map((team) => (
                  <td key={team.id} className={cell}>
                    {adjustments[team.id] !== 0 && signed(adjustments[team.id])}
                  </td>
                ))}
              </tr>
            )}
          </tbody>
          <tfoot className={`font-bold ${teams.length > 6 ? 'text-[2cqw]' : 'text-[2.6cqw]'}`}>
            <tr className="border-bottle border-t-[0.35cqw]">
              <th className="text-left">Punkte</th>
              {teams.map((team) => (
                <td key={team.id} className={cell}>
                  {formatPoints(team.total)}
                </td>
              ))}
            </tr>
            <tr>
              <th className="text-left">Platz</th>
              {teams.map((team) => (
                <td key={team.id} className={cell}>
                  {team.rank}.
                </td>
              ))}
            </tr>
          </tfoot>
        </table>
        <p className="mt-[3cqw] text-[1.8cqw]">
          Fett: beste Wertung der Kategorie.
          {teams.some((t) => categories.some((c) => c.id === t.jokerCategoryId)) && ' * Joker, zählt doppelt.'}
        </p>
      </div>
    </article>
  )
}
