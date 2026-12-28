import { parseIndexes } from '../../lib/answers'
import { formatPoints, sum } from '../../lib/format'
import { hitColor } from '../shared/points'
import { Line, ReviewSlot } from '../shared/ReviewSlot'
import type { AnswerProps, QuestionWith } from '../types'
import { Chart } from './Chart'

type Props = AnswerProps<QuestionWith<'parliament'>>

const toChosen = (values: string[]) => values.map((value) => parseIndexes(value).at(0))

export const partyName = ({ parliament }: QuestionWith<'parliament'>, value: string) =>
  parliament.parties[parseIndexes(value).at(0) ?? -1]?.name

export function Review({ question, answer: { values, points } }: Props) {
  const charts = [
    { title: 'Eure Torte', chosen: toChosen(values) },
    { title: 'Lösung', chosen: question.parliament.solution ?? [] },
  ]
  return (
    <>
      {charts.map(({ title, chosen }) => (
        <div key={title} className="space-y-1 text-center">
          <Chart question={question} chosen={chosen} className="rounded-lg p-2" />
          <p className="text-muted">{title}</p>
        </div>
      ))}
      {question.fields.map((field, i) => (
        <ReviewSlot key={i} label={field.label} points={points[i]} max={field.points}>
          <Line label="Eure Antwort">{partyName(question, values[i]) ?? 'keine'}</Line>
          {points[i] < field.points && <Line label="Lösung">{field.solution}</Line>}
        </ReviewSlot>
      ))}
    </>
  )
}

export function TeamAnswer({ question, answer: { values, points } }: Props) {
  return (
    <div className="flex items-center gap-5">
      <Chart question={question} chosen={toChosen(values)} className="h-[17vh] w-1/2 rounded-lg p-[0.5vh] text-sm" />
      <ul className="grid flex-1 grid-cols-2 gap-x-3 text-xl font-bold">
        {values.map((value, i) => (
          <li key={i} className={hitColor(points[i])}>
            {partyName(question, value) ?? '–'}
          </li>
        ))}
      </ul>
      <span className={`text-2xl font-bold ${hitColor(sum(points))}`}>+{formatPoints(sum(points))}</span>
    </div>
  )
}
