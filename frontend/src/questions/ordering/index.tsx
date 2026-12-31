import { parseIndexes } from '../../lib/answers'
import { pointsLabel } from '../../lib/format'
import { FieldSolution } from '../shared/FieldSolution'
import type { QuestionType, QuestionWith } from '../types'
import { OrderingBoard } from './Board'
import { Input } from './Input'
import { Overview, Review, TeamAnswer } from './results'

const Board = ({ question }: { question: QuestionWith<'ordering'> }) => <OrderingBoard ordering={question.ordering} />

/** Items to put in order. The first slot has their indexes in the chosen order, further ones their names if asked for. */
export const ordering: QuestionType<QuestionWith<'ordering'>> = {
  Input,
  OwnResult: (props) => (
    <>
      <p className="text-xl font-bold">+{pointsLabel(props.answer.points.reduce((a, b) => a + b, 0))}</p>
      <Review {...props} />
    </>
  ),
  Review,
  instruction: ({ ordering }) => ordering.nameItems ? 'Benennt alles und bringt es in die richtige Reihenfolge!' : 'Bringt alles in die richtige Reihenfolge!',
  Board,
  Solution: Board,
  TeamAnswer,
  Overview,
  SlotSolution: ({ question, slot }) => <FieldSolution field={question.fields[slot]} />,
  SlotAnswer: ({ question, slot, value }) => slot > 0 ? value.trim() : parseIndexes(value).map((i) => question.ordering.items[i].label).join(' – '),
}
