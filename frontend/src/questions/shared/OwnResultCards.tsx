import type { ReactNode } from 'react'
import { formatPoints } from '../../lib/format'
import type { AnswerProps } from '../types'
import { hitColor } from './points'

interface Props extends AnswerProps {
  /** Null if the solution does not belong to a single slot. */
  solution: (slot: number) => ReactNode
  /** Only called for answers that are not empty. */
  given: (value: string, slot: number) => ReactNode
}

/** One card per slot with solution, answer and points. */
export function OwnResultCards({ question, answer: { values, points }, solution, given }: Props) {
  return question.fields.map((field, i) => {
    const right = solution(i)
    return (
      <div key={i} className="border-rail bg-bar space-y-1 rounded-xl border-2 p-4">
        <p className="text-muted">{field.label}</p>
        {right && <p className="text-xl font-bold">{right}</p>}
        <p className="flex justify-between gap-4">
          <span className="min-w-0 break-words">Eure Antwort: {values[i].trim() ? given(values[i], i) : 'keine'}</span>
          <span className={`shrink-0 font-bold ${hitColor(points[i])}`}>+{formatPoints(points[i])}</span>
        </p>
      </div>
    )
  })
}
