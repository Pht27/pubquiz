import type { MediaAction, MediaTarget, Sound } from './types'

/** What pages may call on the server. Mirrors backend/Pubquiz.Api/QuizHub.cs; only useQuiz calls Watch. */
export interface HubMethods {
  // Team
  Join: (name: string) => string
  Submit: (teamId: string, categoryId: string, questionIndex: number, values: string[]) => void
  SetJoker: (teamId: string, categoryId: string, enabled: boolean) => void
  PickCategory: (step: string, categoryId: string) => void

  // Quizmaster
  DeleteQuiz: () => void
  SetCategories: (ids: string[]) => void
  SetTeamsPick: (enabled: boolean) => void
  /** Null draws it by lot. */
  SetFirstCategory: (categoryId: string | null) => void
  /** Null plays the whole pool. */
  SetRounds: (rounds: number | null) => void
  /** Null selects all questions. */
  SelectQuestions: (categoryId: string, keys: string[] | null) => void
  ToggleQuestion: (categoryId: string, key: string, selected: boolean) => void
  // These return the names of all templates.
  SaveTemplate: (name: string) => string[]
  LoadTemplate: (name: string) => string[]
  DeleteTemplate: (name: string) => string[]
  Finish: () => void
  Next: (step: string) => void
  Previous: (step: string) => void
  JumpToCategory: (index: number) => void
  StartTimer: () => void
  ExtendTimer: (seconds: number) => void
  LockInput: () => void
  ShowNextHint: () => void
  ControlMedia: (action: MediaAction, target: MediaTarget) => void
  ShowStandings: (shown: boolean) => void
  PlaySound: (sound: Sound) => void
  StopSound: () => void
  Grade: (teamId: string, categoryId: string, questionIndex: number, slot: number, points: number) => void
  Adjust: (teamId: string, delta: number) => void
  RenameTeam: (teamId: string, name: string) => void
  RemoveTeam: (teamId: string) => void
}

type Method = keyof HubMethods
type Args<M extends Method> = Parameters<HubMethods[M]>
type Result<M extends Method> = ReturnType<HubMethods[M]>

/** Calls the server. Shows errors to the user and returns undefined in that case. */
export type Call = <M extends Method>(method: M, ...args: Args<M>) => Promise<Result<M> | undefined>

/** Like `Call`, but leaves error handling to the caller. */
export type CallOrThrow = <M extends Method>(method: M, ...args: Args<M>) => Promise<Result<M>>
