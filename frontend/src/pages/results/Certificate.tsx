import { formatPoints } from '../../lib/format'
import type { rankTeams } from '../../lib/ranking'
import { bestCategories } from '../../lib/results'
import type { Results } from '../../lib/types'

type RankedTeam = ReturnType<typeof rankTeams>[number]

interface Props {
  team: RankedTeam
  /** Whether another team has the same rank. */
  isShared: boolean
  results: Results
  occasion: string
  date: string
}

export function Certificate({ team, isShared, results, occasion, date }: Props) {
  const best = bestCategories(results, team)
  const { length } = team.name
  const longestWord = Math.max(...team.name.split(/[\s-]/).map((word) => word.length))
  const nameSize = longestWord > 22 ? 'text-[4cqw]' : length <= 14 ? 'text-[7.5cqw]' : length <= 18 ? 'text-[6.5cqw]' : 'text-[5.4cqw]'
  return (
    <article className="sheet">
      <div className="border-bottle absolute inset-[5cqw] border-[0.7cqw]" />
      <div className="border-brass absolute inset-[6.6cqw] border-[0.25cqw]" />
      <div className="absolute inset-[6.6cqw] flex flex-col items-center px-[6cqw] pt-[15cqw] pb-[9cqw] text-center text-[3.3cqw] leading-normal">
        <h1 className="font-display text-[12.5cqw] leading-none">Urkunde</h1>
        <p className="mt-[14cqw]">Das Team</p>
        <p className={`font-display my-[2.5cqw] max-w-full leading-tight text-balance break-words ${nameSize}`}>{team.name}</p>
        <p>
          hat beim {occasion} mit {formatPoints(team.total)} {team.total === 1 ? 'Punkt' : 'Punkten'}
        </p>
        <p className={`font-display my-[3cqw] leading-tight whitespace-nowrap ${isShared ? 'text-[5.6cqw]' : 'text-[7.5cqw]'}`}>
          {isShared ? 'den geteilten ' : 'den '}
          {team.rank}. Platz
        </p>
        <p>belegt.</p>
        {best.length > 0 && best.length <= 3 && (
          <p className="mt-[7cqw] text-balance">
            {best.length === 1 ? 'Beste Kategorie' : 'Beste Kategorien'}: {best.join(', ')}
          </p>
        )}
        <div className="mt-auto flex w-full items-end justify-between gap-[8cqw] text-[2.4cqw]">
          <p>{date}</p>
          <p className="border-bottle w-[30cqw] border-t-[0.15cqw] pt-[1cqw]">Quizmaster</p>
        </div>
      </div>
    </article>
  )
}
