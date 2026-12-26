import { FieldSolution } from '../shared/FieldSolution'
import { OwnResultCards } from '../shared/OwnResultCards'
import type { QuestionType, QuestionWith } from '../types'
import { ColoringImage } from './ColoringImage'
import { Input } from './Input'
import { Review, Swatch, TeamAnswer, solutionColors } from './results'

/** A picture to color. Every area is a slot with a color such as "#e1020c". */
export const coloring: QuestionType<QuestionWith<'coloring'>> = {
  Input,
  OwnResult: (props) => (
    <OwnResultCards
      {...props}
      solution={(i) => <Swatch color={props.question.fields[i].solution} />}
      given={(value) => <Swatch color={value} />}
    />
  ),
  Review,
  instruction: () => 'Malt das Bild auf dem Handy aus!',
  Board: ({ question }) => (
    <ColoringImage url={question.coloring} className="mx-auto min-h-0 w-full max-w-[110vh] flex-1 rounded-2xl p-[4vh]" />
  ),
  Solution: ({ question }) => (
    <ColoringImage url={question.coloring} colors={solutionColors(question)} className="h-[55vh] rounded-2xl p-[4vh]" />
  ),
  TeamAnswer,
  Thumbnail: ({ question }) => (
    <ColoringImage url={question.coloring} colors={solutionColors(question)} className="h-28 w-40 rounded-lg p-2" />
  ),
  SlotSolution: ({ question, slot }) => (
    <FieldSolution field={question.fields[slot]}>
      <Swatch color={question.fields[slot].solution} />
    </FieldSolution>
  ),
  SlotAnswer: ({ value }) => <Swatch color={value} />,
}
