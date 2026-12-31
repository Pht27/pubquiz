import type { Question } from '../../lib/types'
import { FieldSolution } from '../shared/FieldSolution'
import { OwnResultCards } from '../shared/OwnResultCards'
import { TeamAnswerLines } from '../shared/TeamAnswerLines'
import type { QuestionType } from '../types'
import { Board, hasNothingToSee } from './Board'
import { Input } from './Input'
import { Review, Solution } from './results'

function instruction(question: Question) {
  if (hasNothingToSee(question)) return 'Tippt eure Antworten auf dem Handy ein'
  const { fields, hints } = question
  const labels = fields.map((f) => f.label).join(' · ')
  return hints?.auto && hints.shown < hints.total ? `${labels} · Nach Ablauf der Zeit kommt der nächste Hinweis` : labels
}

/** Text or numbers to type in, also for a cloze or hints. */
export const text: QuestionType = {
  Input,
  OwnResult: (props) => <OwnResultCards {...props} solution={(i) => props.question.fields[i].solution} given={(value) => value.trim()} />,
  Review,
  instruction,
  Board,
  Solution,
  TeamAnswer: (props) => <TeamAnswerLines {...props} className="text-2xl" format={(value) => value.trim()} />,
  SlotSolution: ({ question, slot }) => <FieldSolution field={question.fields[slot]} />,
  SlotAnswer: ({ value }) => value.trim(),
}
