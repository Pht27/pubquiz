import { ItemContent, Label } from '../../components/Item'
import { parseIndexes } from '../../lib/answers'
import { formatPoints, sum } from '../../lib/format'
import type { Matching } from '../../lib/types'
import { OwnResultCards } from '../shared/OwnResultCards'
import { hitColor } from '../shared/points'
import { Items, Line, ReviewSlot, pick } from '../shared/ReviewSlot'
import type { AnswerProps, QuestionWith, SlotProps } from '../types'

type Props = AnswerProps<QuestionWith<'matching'>>

/** The letters of the chosen options. */
export const optionLabels = ({ options }: Matching, value: string) =>
  parseIndexes(value).map((i) => options[i].label).join(' + ')

/** The phone does not show the options during the reveal, so letters alone would say little. */
const optionNames = ({ options }: Matching, indexes: number[]) =>
  indexes.map((i) => options[i].text ?? options[i].alt ?? options[i].label).join(' + ')

export function OwnResult(props: Props) {
  const { matching } = props.question
  return (
    <OwnResultCards
      {...props}
      solution={(i) => matching.solutions && [matching.prompts[i].name, optionNames(matching, matching.solutions[i])].filter(Boolean).join(': ')}
      given={(value) => optionNames(matching, parseIndexes(value))}
    />
  )
}

export function Review({ question: { fields, matching }, answer: { values, points } }: Props) {
  return matching.prompts.map((prompt, i) => (
    <ReviewSlot key={i} label={<ItemContent item={prompt} imageClass="h-12" />} points={points[i]} max={fields[i].points}>
      <Line label="Eure Antwort">
        <Items items={pick(matching.options, parseIndexes(values[i]))} />
      </Line>
      {points[i] < fields[i].points && matching.solutions && (
        <Line label="Lösung">
          <Items items={pick(matching.options, matching.solutions[i])} />
        </Line>
      )}
    </ReviewSlot>
  ))
}

/** Short enough for one line. */
export function TeamAnswer({ question: { matching }, answer: { values, points } }: Props) {
  return (
    <p className="flex flex-wrap items-baseline gap-x-6 text-2xl font-bold">
      {values.map((value, i) => (
        <span key={i} className={hitColor(points[i])}>
          {i + 1}: {optionLabels(matching, value) || '–'}
        </span>
      ))}
      <span className="ml-auto">+{formatPoints(sum(points))}</span>
    </p>
  )
}

export function SlotSolution({ question: { matching }, slot }: SlotProps<QuestionWith<'matching'>>) {
  return (
    <p className="flex flex-wrap items-center gap-3">
      <Label>{matching.prompts[slot].label}</Label>
      <ItemContent item={matching.prompts[slot]} imageClass="h-10" />
      <span aria-hidden>→</span>
      {matching.solutions?.[slot].map((option) => (
        <span key={option} className="flex items-center">
          <Label>{matching.options[option].label}</Label>
          <ItemContent item={matching.options[option]} imageClass="h-8" />
        </span>
      ))}
    </p>
  )
}
