import { ItemContent, Label } from '../../components/Item'
import { parseIndexes } from '../../lib/answers'
import { formatPoints } from '../../lib/format'
import { hitColor } from '../shared/points'
import type { AnswerProps, QuestionWith } from '../types'

type Props = AnswerProps<QuestionWith<'ordering'>>

/** The team's order, with those items marked that spoil it, and the right one. */
export function Review({ question: { ordering }, answer }: Props) {
  const { items } = ordering
  const solution = ordering.solution ?? []
  const chosen = parseIndexes(answer.values[0]).filter((i) => items[i])
  const kept = answer.inOrder ?? []
  const list = (indexes: number[], color: (i: number) => string) => (
    <ol className="space-y-1">
      {indexes.map((i) => (
        <li key={i} className="flex justify-between gap-4">
          <span className={`min-w-0 font-semibold ${color(i)}`}>
            <ItemContent item={{ ...items[i], name: null }} imageClass="h-12" />
          </span>
          <span className="text-brass shrink-0 font-bold">{items[i].name}</span>
        </li>
      ))}
    </ol>
  )
  if (ordering.nameItems) {
    const row = 'flex items-center justify-between gap-4'
    return (
      <>
        <p className="text-muted">
          Eure Reihenfolge{chosen.length === 0 && ': keine'} (+{formatPoints(answer.points[0])})
        </p>
        <ol className="space-y-1">
          {chosen.map((i) => (
            <li key={i} className={`${row} font-semibold ${kept.includes(i) ? 'text-correct' : 'text-wrong'}`}>
              <ItemContent item={{ ...items[i], name: null }} imageClass="h-12" />
              <span className="min-w-0 break-words">{answer.values[i + 1].trim() || 'kein Name'}</span>
            </li>
          ))}
        </ol>
        <p className="text-muted">Lösung und eure Namen</p>
        <ol className="space-y-1">
          {solution.map((i) => (
            <li key={i} className={row}>
              <ItemContent item={items[i]} imageClass="h-12" />
              <span className={`min-w-0 font-semibold break-words ${hitColor(answer.points[i + 1])}`}>
                {answer.values[i + 1].trim() || 'kein Name'} +{formatPoints(answer.points[i + 1])}
              </span>
            </li>
          ))}
        </ol>
      </>
    )
  }
  return (
    <>
      <p className="text-muted">Eure Reihenfolge{chosen.length === 0 && ': keine'}</p>
      {list(chosen, (i) => (kept.includes(i) ? 'text-correct' : 'text-wrong'))}
      {kept.length < items.length && (
        <>
          <p className="text-muted">Lösung</p>
          {list(solution, () => '')}
        </>
      )}
    </>
  )
}

export function TeamAnswer({ question: { ordering }, answer }: Props) {
  const { items } = ordering
  const chosen = parseIndexes(answer.values[0])
  const kept = answer.inOrder ?? []
  const named = answer.points.slice(1)
  return (
    <>
      <p className={`flex items-baseline text-3xl font-bold ${ordering.nameItems ? 'gap-3' : 'gap-5'}`}>
        {chosen.length === 0 && 'keine Antwort'}
        {chosen.map((i) => (
          <span key={i} className={kept.includes(i) ? 'text-correct' : 'text-wrong'}>
            {items[i].label}
          </span>
        ))}
        <span className="ml-auto text-2xl">+{formatPoints(answer.points[0])}</span>
      </p>
      {ordering.nameItems && (
        <p className="flex justify-between gap-4 text-2xl">
          <span>
            {named.filter((p) => p > 0).length} von {named.length} Namen
          </span>
          <span className="font-bold">+{formatPoints(named.reduce((a, b) => a + b, 0))}</span>
        </p>
      )}
    </>
  )
}

/** The items in the right order, for the quizmaster. */
export function Overview({ question: { ordering } }: { question: QuestionWith<'ordering'> }) {
  return ordering.solution?.map((i) => {
    const { label, text, name } = ordering.items[i]
    return (
      <p key={i} className="flex items-center gap-2">
        <Label>{label}</Label>
        <strong>{text}</strong>
        <span className="text-brass">{name}</span>
      </p>
    )
  })
}
