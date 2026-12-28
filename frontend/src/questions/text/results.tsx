import type { Question } from '../../lib/types'
import { Line, ReviewSlot } from '../shared/ReviewSlot'
import type { AnswerProps } from '../types'

/** A cloze or passage already shows the solutions in its gaps or below. */
export function Solution({ question }: { question: Question }) {
  if (question.cloze ?? question.passage) return null
  return (
    <dl className="space-y-3">
      {question.fields.map((field, i) => (
        <div key={i}>
          <dt className="text-muted text-2xl">{field.label}</dt>
          <dd className="text-5xl font-bold">{field.solution}</dd>
        </div>
      ))}
    </dl>
  )
}

export function Review({ question: { fields, anyOrder }, answer: { values, points } }: AnswerProps) {
  return (
    <>
      {fields.map((field, i) => (
        <ReviewSlot key={i} label={field.label} points={points[i]} max={field.points}>
          <Line label="Eure Antwort">{values[i].trim() || 'keine'}</Line>
          {!anyOrder && points[i] < field.points && <Line label="Lösung">{field.solution}</Line>}
        </ReviewSlot>
      ))}
      {anyOrder && <Line label="Lösung">{fields.map((f) => f.solution).join(', ')}</Line>}
    </>
  )
}
