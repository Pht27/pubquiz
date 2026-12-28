import { FieldSolution } from '../shared/FieldSolution'
import { OwnResultCards } from '../shared/OwnResultCards'
import type { QuestionType, QuestionWith } from '../types'
import { Chart } from './Chart'
import { Input } from './Input'
import { Review, TeamAnswer, partyName } from './results'

type Props = { question: QuestionWith<'parliament'> }

/** No colors here, so that the chart stays gray until the reveal. */
function Board({ question }: Props) {
  return (
    <>
      <Chart question={question} className="mx-auto min-h-0 w-full max-w-[125vh] flex-1 rounded-2xl p-[2vh] text-3xl" />
      <ul className="flex flex-wrap justify-center gap-4 text-3xl font-bold" aria-label="Parteien zur Auswahl">
        {question.parliament.parties.map(({ name }) => (
          <li key={name} className="border-rail bg-bar rounded-xl border-2 px-5 py-2">
            {name}
          </li>
        ))}
      </ul>
    </>
  )
}

const solutionOf = ({ parliament }: Props['question']) => parliament.solution ?? []

/** Parties to assign to their share of the seats. Every slice is a slot with the index of its party. */
export const parliament: QuestionType<QuestionWith<'parliament'>> = {
  Input,
  OwnResult: (props) => (
    <OwnResultCards
      {...props}
      solution={(i) => props.question.fields[i].solution}
      given={(value) => partyName(props.question, value)}
    />
  ),
  Review,
  instruction: () => 'Welche Partei gehört zu welchem Tortenstück?',
  Board,
  Solution: ({ question }) => <Chart question={question} chosen={solutionOf(question)} className="h-[55vh] rounded-2xl p-[2vh] text-2xl" />,
  TeamAnswer,
  Thumbnail: ({ question }) => <Chart question={question} chosen={solutionOf(question)} className="w-52 rounded-lg p-1 text-xs" />,
  SlotSolution: ({ question, slot }) => <FieldSolution field={question.fields[slot]} />,
  SlotAnswer: ({ question, value }) => partyName(question, value),
}
