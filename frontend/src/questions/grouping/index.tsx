import { itemName } from '../../components/Item'
import { parseIndexes } from '../../lib/answers'
import type { Grouping } from '../../lib/types'
import { FieldSolution } from '../shared/FieldSolution'
import { OwnResultCards } from '../shared/OwnResultCards'
import { TeamAnswerLines } from '../shared/TeamAnswerLines'
import type { QuestionType, QuestionWith } from '../types'
import { GroupingBoard } from './Board'
import { Input } from './Input'
import { Review } from './Review'
import { isItemSlot } from './slots'

const Board = ({ question }: { question: QuestionWith<'grouping'> }) => <GroupingBoard grouping={question.grouping} />

const formatSlot = ({ items }: Grouping, slot: number, value: string) =>
  isItemSlot(slot) ? parseIndexes(value).map((i) => itemName(items[i])).join(', ') : value.trim()

/** Items to sort into groups, plus what those have in common. */
export const grouping: QuestionType<QuestionWith<'grouping'>> = {
  Input,
  // Teams enter the groups in any order, so no solution belongs to a single slot.
  OwnResult: (props) => <OwnResultCards {...props} solution={() => null} given={(value, i) => formatSlot(props.question.grouping, i, value)} />,
  Review,
  instruction: ({ grouping: { groupCount, titleLabel, titleOptions } }) =>
    titleOptions ? `Bildet ${groupCount} Gruppen! Wählt zu jeder aus: ${titleLabel ?? 'Gemeinsamkeit'}` : `Bildet ${groupCount} Gruppen und ${titleLabel ? `nennt jeweils: ${titleLabel}` : 'sagt, was sie verbindet'}!`,
  Board,
  Solution: Board,
  TeamAnswer: (props) => <TeamAnswerLines {...props} className="text-xl" format={(value, i) => formatSlot(props.question.grouping, i, value)} />,
  Overview: Board,
  SlotSolution: ({ question, slot }) => <FieldSolution field={question.fields[slot]} />,
  SlotAnswer: ({ question, slot, value }) => formatSlot(question.grouping, slot, value),
}
