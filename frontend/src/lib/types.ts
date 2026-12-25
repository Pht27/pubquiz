// Mirrors backend/Pubquiz.Api/Views.cs

export type Role = 'screen' | 'team' | 'master'
export type Phase = 'lobby' | 'rules' | 'question' | 'grading' | 'reveal' | 'standings' | 'final' | 'picking'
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

export interface YouTubeVideo {
  id: string
  startSeconds: number
  url: string
}

export interface Field {
  label: string
  points: number
  solution: string | null
  isNumber: boolean
}

export interface Item {
  label: string
  text: string | null
  images: string[]
  name: string | null
}

export interface Matching {
  prompts: Item[]
  options: Item[]
  counts: number[]
  solutions: number[][] | null
}

export interface Hints {
  items: Item[]
  shown: number
  total: number
  worth: number
  auto: boolean
}

export interface Grouping {
  items: Item[]
  groupCount: number
  groupSize: number
  /** What to name for each group; null means what its items have in common. */
  titleLabel: string | null
  solutions: { title: string; items: number[]; image: string | null }[] | null
}

export interface Question {
  text: string | null
  cloze: string | null
  media: Media[]
  solutionMedia: Media[]
  solutionVideo: YouTubeVideo | null
  /** One entry per slot of an answer. */
  fields: Field[]
  matching: Matching | null
  grouping: Grouping | null
  hints: Hints | null
  /** An SVG to color; answers and solutions are colors, one per area. */
  coloring: string | null
  solutionText: string | null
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

export type Sound = 'intro' | 'think1' | 'think2' | 'inputClosed' | 'grading' | 'winner'

export interface SoundCommand {
  sound: Sound | null
  nonce: number
}

export interface QuizSummary {
  code: string
  createdAt: string
  phase: Phase
  teams: string[]
}

export interface QuestionOption {
  key: string
  title: string
  detail: string | null
  image: string | null
  /** Whether the question is played in this quiz. */
  selected: boolean
}

export interface QuestionOptions {
  categoryId: string
  questions: QuestionOption[]
}

export interface QuizView {
  code: string
  version: number
  step: string
  phase: Phase
  categoryIndex: number
  questionIndex: number
  categories: Category[]
  /** The last team picks the next category; those after plannedCount are still up for choice. */
  teamsPick: boolean
  plannedCount: number
  pickerId: string | null
  /** Ids of the categories drawn for the team to pick from. */
  pickOptions: string[]
  category: Category | null
  question: Question | null
  inputOpen: boolean
  timer: { remainingMs: number; totalMs: number } | null
  mediaCommand: MediaCommand | null
  soundCommand: SoundCommand | null
  teams: Team[]
  answers: Answer[]
  master: {
    catalog: Category[]
    /** Only filled while categories can be chosen. */
    options: QuestionOptions[]
    grading: { questionIndex: number; question: Question; answers: Answer[] }[]
  } | null
}
