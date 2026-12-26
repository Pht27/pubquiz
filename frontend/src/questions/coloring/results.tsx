import { formatPoints } from '../../lib/format'
import type { Question } from '../../lib/types'
import { hitColor } from '../shared/points'
import { Line, ReviewSlot } from '../shared/ReviewSlot'
import type { AnswerProps, QuestionWith } from '../types'
import { ColoringImage } from './ColoringImage'

type Props = AnswerProps<QuestionWith<'coloring'>>

export const solutionColors = ({ fields }: Question) => fields.map((f) => f.solution)

export function Swatch({ color }: { color?: string | null }) {
  if (!color) return <>keine</>
  return (
    <span
      role="img"
      aria-label={`Farbe ${color}`}
      className="border-cream inline-block h-6 w-12 rounded border-2 align-middle"
      style={{ backgroundColor: color }}
    />
  )
}

export function Review({ question, answer: { values, points } }: Props) {
  const pictures = [
    { title: 'Euer Bild', colors: values },
    { title: 'Lösung', colors: solutionColors(question) },
  ]
  return (
    <>
      <div className="grid grid-cols-2 gap-3 text-center">
        {pictures.map(({ title, colors }) => (
          <figure key={title} className="space-y-1">
            <ColoringImage url={question.coloring} colors={colors} className="h-36 rounded-lg p-2" />
            <figcaption className="text-muted">{title}</figcaption>
          </figure>
        ))}
      </div>
      {question.fields.map((field, i) => (
        <ReviewSlot key={i} label={field.label} points={points[i]} max={field.points}>
          <Line label="Eure Antwort">
            <Swatch color={values[i]} />
          </Line>
          {points[i] < field.points && (
            <Line label="Lösung">
              <Swatch color={field.solution} />
            </Line>
          )}
        </ReviewSlot>
      ))}
    </>
  )
}

export function TeamAnswer({ question, answer: { values, points } }: Props) {
  return (
    <div className="flex items-center gap-5">
      <ColoringImage url={question.coloring} colors={values} className="h-[17vh] w-1/2 rounded-lg p-[1vh]" />
      <ul className="flex-1 text-xl">
        {question.fields.map((field, i) => (
          <li key={i} className="flex justify-between gap-3">
            <span>{field.label}</span>
            <span className={`font-bold ${hitColor(points[i])}`}>+{formatPoints(points[i])}</span>
          </li>
        ))}
      </ul>
    </div>
  )
}
