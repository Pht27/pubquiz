import type { QuestionType, QuestionWith } from '../types'
import { MatchingBoard } from './Board'
import { Input } from './Input'
import { OwnResult, Review, SlotSolution, TeamAnswer, optionLabels } from './results'

const Board = ({ question }: { question: QuestionWith<'matching'> }) => <MatchingBoard matching={question.matching} />

/** Options that belong to prompts. Every prompt is a slot with the indexes of its options. */
export const matching: QuestionType<QuestionWith<'matching'>> = {
  Input,
  OwnResult,
  Review,
  instruction: () => 'Ordnet zu!',
  Board,
  Solution: Board,
  TeamAnswer,
  wideSolution: true,
  SlotSolution,
  SlotAnswer: ({ question, value }) => optionLabels(question.matching, value),
}
