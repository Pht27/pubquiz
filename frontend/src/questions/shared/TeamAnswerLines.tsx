import { formatPoints } from '../../lib/format'
import type { AnswerProps } from '../types'
import { hitColor } from './points'

/** One line per slot with answer and points. */
export function TeamAnswerLines({ answer, format, className }: AnswerProps & {
  format: (value: string, slot: number) => string
  className: string
}) {
  return answer.values.map((value, i) => (
    <p key={i} className={`flex justify-between gap-4 ${className}`}>
      <span className="min-w-0 break-words">{format(value, i) || 'keine Antwort'}</span>
      <span className={`font-bold ${hitColor(answer.points[i])}`}>+{formatPoints(answer.points[i])}</span>
    </p>
  ))
}
