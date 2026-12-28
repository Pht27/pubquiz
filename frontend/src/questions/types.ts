import type { ComponentType } from 'react'
import type { Answer, Question } from '../lib/types'

export type SpecialKind = 'matching' | 'grouping' | 'ordering' | 'coloring' | 'parliament'

/** A question for which the part of the given kind is known to exist. */
export type QuestionWith<K extends SpecialKind> = Question & { [P in K]: NonNullable<Question[P]> }

export interface InputProps<Q = Question> {
  question: Q
  /** One entry per slot. */
  values: string[]
  disabled: boolean
  onChange: (values: string[]) => void
}

export interface AnswerProps<Q = Question> {
  question: Q
  answer: Answer
}

export interface SlotProps<Q = Question> {
  question: Q
  slot: number
}

/**
 * Everything that differs between the kinds of questions. The pages show what all have in common,
 * such as text, media and hints.
 */
export interface QuestionType<Q = Question> {
  /** Phone: to answer the question. */
  Input: ComponentType<InputProps<Q>>
  /** Phone: the team's answer and points during the reveal. */
  OwnResult: ComponentType<AnswerProps<Q>>
  /** Phone: the same at the very end, in detail. */
  Review: ComponentType<AnswerProps<Q>>

  /** Screen: tells the teams what to do. */
  instruction: (question: Q) => string
  /** Screen: what there is to see apart from text, media and hints. */
  Board: ComponentType<{ question: Q }>
  /** Screen: the right answer during the reveal. */
  Solution: ComponentType<{ question: Q }>
  /** Screen: a team's answer and points during the reveal. */
  TeamAnswer: ComponentType<AnswerProps<Q>>
  /** Screen: the solution needs more room than usual, the answers less. */
  wideSolution?: boolean

  /** Quizmaster: the solution as a whole, if single slots do not say enough. */
  Overview?: ComponentType<{ question: Q }>
  /** Quizmaster: a picture of the solution. */
  Thumbnail?: ComponentType<{ question: Q }>
  /** Quizmaster: the solution of one slot. */
  SlotSolution: ComponentType<SlotProps<Q>>
  /** Quizmaster: a team's answer to one slot; only for answers that are not empty. */
  SlotAnswer: ComponentType<SlotProps<Q> & { value: string }>
}
