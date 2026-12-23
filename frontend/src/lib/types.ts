// Mirrors backend/Pubquiz.Api/Views.cs

export type Role = 'screen' | 'team' | 'master'
export type Phase = 'lobby' | 'rules' | 'question' | 'grading' | 'reveal' | 'standings' | 'final'
export type MediaAction = 'play' | 'pause' | 'restart'

export interface Category {
  id: string
  title: string
  subtitle: string | null
  rules: string[]
  questionCount: number
}

export interface Media {
  type: 'image' | 'audio' | 'video'
  url: string
}

export interface Field {
  label: string
  points: number
  solution: string | null
}

export interface Question {
  text: string | null
  cloze: string | null
  media: Media[]
  solutionMedia: Media[]
  fields: Field[]
  note: string | null
}

export interface Answer {
  teamId: string
  values: string[]
  points: number[]
  graded: boolean[]
}

export interface Team {
  id: string
  name: string
  connected: boolean
  hasAnswered: boolean
  total: number
  categoryPoints: number
}

export interface MediaCommand {
  action: MediaAction
  nonce: number
}

export interface QuizView {
  quizId: string
  version: number
  step: string
  phase: Phase
  categoryIndex: number
  questionIndex: number
  categories: Category[]
  category: Category | null
  question: Question | null
  inputOpen: boolean
  timer: { remainingMs: number; totalMs: number } | null
  mediaCommand: MediaCommand | null
  teams: Team[]
  answers: Answer[]
  master: {
    catalog: Category[]
    grading: { questionIndex: number; question: Question; answers: Answer[] }[]
  } | null
}
