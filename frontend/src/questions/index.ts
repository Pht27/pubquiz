import type { Question } from '../lib/types'
import { coloring } from './coloring'
import { grouping } from './grouping'
import { matching } from './matching'
import { ordering } from './ordering'
import { parliament } from './parliament'
import { text } from './text'
import type { QuestionType, QuestionWith, SpecialKind } from './types'

const special: { [K in SpecialKind]: QuestionType<QuestionWith<K>> } = { matching, grouping, ordering, coloring, parliament }

/** The only place that finds out what kind a question is. */
export function typeOf(question: Question) {
  const kind = (Object.keys(special) as SpecialKind[]).find((k) => question[k])
  // Its parts only ever get this question, so they may rely on the data of their kind.
  return kind ? (special[kind] as QuestionType) : text
}
