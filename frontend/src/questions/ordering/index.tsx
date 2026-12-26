import { parseIndexes } from '../../lib/answers'
import { pointsLabel } from '../../lib/format'
import { FieldSolution } from '../shared/FieldSolution'
import type { QuestionType, QuestionWith } from '../types'
import { OrderingBoard } from './Board'
import { Input } from './Input'
import { Overview, Review, TeamAnswer } from './results'

const Board = ({ question }: { question: QuestionWith<'ordering'> }) => <OrderingBoard ordering={question.ordering} />

/** Items to put in order. The only slot has their indexes in the chosen order. */
export const ordering: QuestionType<QuestionWith<'ordering'>> = {
  Input,
  OwnResult: (props) => (
    <>
      <p className="text-xl font-bold">+{pointsLabel(props.answer.points[0])}</p>
      <Review {...props} />
    </>
  ),
  Review,
  instruction: () => 'Bringt alles in die richtige Reihenfolge!',
  Board,
  Solution: Board,
  TeamAnswer,
  Overview,
  SlotSolution: ({ question, slot }) => <FieldSolution field={question.fields[slot]} />,
  SlotAnswer: ({ question, value }) => parseIndexes(value).map((i) => question.ordering.items[i].label).join(' – '),
}
