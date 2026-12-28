import { parseIndexes } from '../../lib/answers'
import { Items, Line, ReviewSlot, pick } from '../shared/ReviewSlot'
import type { AnswerProps, QuestionWith } from '../types'
import { isItemSlot } from './slots'

export function Review({ question: { fields, grouping }, answer: { values, points } }: AnswerProps<QuestionWith<'grouping'>>) {
  return (
    <>
      {fields.map((field, i) => (
        <ReviewSlot key={i} label={field.label} points={points[i]} max={field.points}>
          <Line label="Eure Antwort">
            {isItemSlot(i) ? <Items items={pick(grouping.items, parseIndexes(values[i]))} /> : values[i].trim() || 'keine'}
          </Line>
        </ReviewSlot>
      ))}
      {/* Teams enter the groups in any order, so the solutions do not belong to single slots. */}
      <p className="font-semibold">Lösung</p>
      <ul className="space-y-3">
        {grouping.solutions?.map((group) => (
          <li key={group.title} className="space-y-1">
            <p className="flex items-center gap-3 font-bold">
              {group.image && <img src={group.image} alt="" className={grouping.titleOptions ? 'h-12 rounded-sm' : 'h-16'} />}
              {group.title}
            </p>
            <Items items={pick(grouping.items, group.items)} />
          </li>
        ))}
      </ul>
    </>
  )
}
