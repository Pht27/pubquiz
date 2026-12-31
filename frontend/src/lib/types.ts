// Mirrors backend/Pubquiz.Api/Views.cs

export type Role = 'screen' | 'team' | 'master'
export type Phase = 'lobby' | 'rules' | 'question' | 'grading' | 'reveal' | 'standings' | 'final' | 'picking'
export type MediaAction = 'play' | 'pause' | 'restart'
export type MediaTarget = 'files' | 'youTube'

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
  /** Null plays the video to its end. */
  endSeconds: number | null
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
  /** What the picture shows, if everybody may know. */
  alt: string | null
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
  /** The titles to choose from; null means that teams have to come up with them. */
  titleOptions: { title: string; image: string | null }[] | null
  solutions: { title: string; items: number[]; image: string | null }[] | null
}

export interface Ordering {
  items: Item[]
  /** Indexes of the items in the right order. */
  solution: number[] | null
  /** Whether teams have to name the items as well; slot i + 1 is the name of item i. */
  nameItems: boolean
}

export interface Parliament {
  /** Everything to choose from, including parties without seats. */
  parties: { name: string; color: string }[]
  /** One entry per slot, from left to right. */
  seats: number[]
  /** Members of tiny parties or without a parliamentary group; nobody has to guess them. */
  others: number
  othersShare: string
  /** The index of the party for each slot. */
  solution: number[] | null
}

export interface Question {
  text: string | null
  cloze: string | null
  /** A text to recognize, and what it is based on; the latter only once solutions may be seen. */
  passage: string | null
  original: string | null
  media: Media[]
  solutionMedia: Media[]
  solutionVideo: YouTubeVideo | null
  /** One entry per slot of an answer. */
  fields: Field[]
  /** Each answer may be in any of the fields. */
  anyOrder: boolean
  matching: Matching | null
  grouping: Grouping | null
  ordering: Ordering | null
  hints: Hints | null
  /** An SVG to color; answers and solutions are colors, one per area. */
  coloring: string | null
  parliament: Parliament | null
  solutionText: string | null
  note: string | null
}

export interface Answer {
  teamId: string
  values: string[]
  points: number[]
  graded: boolean[]
  /** For ordering: the chosen items that are in the right order among themselves. Only set along with points. */
  inOrder: number[] | null
}

export interface CategoryReview {
  category: Category
  /** As graded, before they are converted to points for the standings. */
  rawPoints: number
  maxRawPoints: number
  points: number
  questions: { question: Question; answer: Answer }[]
}

/** Points by team id, converted and doubled by the joker. */
export interface Results {
  playedAt: string
  categories: { id: string; title: string; points: Record<string, number> }[]
  /** The quizmaster's manual corrections by team id. */
  adjustments: Record<string, number>
}

export interface Team {
  id: string
  name: string
  connected: boolean
  hasAnswered: boolean
  total: number
  /** Converted and doubled by the joker, unlike the points of single answers. */
  categoryPoints: number
  /** The category that counts twice. */
  jokerCategoryId: string | null
  /** Not used up yet, so it can still be set, moved or taken back before a category begins. */
  jokerAvailable: boolean
}

/** Whatever is not the target falls silent, so that only one thing plays at a time. */
export interface MediaCommand {
  action: MediaAction
  target: MediaTarget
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
  /** If teams pick: what the quizmaster chose to start with; null means by lot. */
  firstCategoryId: string | null
  plannedCount: number
  /** How many categories will be played; the pool may be larger. */
  roundCount: number
  pickerId: string | null
  /** Ids of the categories drawn for the team to pick from. */
  pickOptions: string[]
  category: Category | null
  question: Question | null
  inputOpen: boolean
  timer: { remainingMs: number; totalMs: number } | null
  /** The screen shows the standings on top of the current step. */
  standingsShown: boolean
  mediaCommand: MediaCommand | null
  soundCommand: SoundCommand | null
  teams: Team[]
  answers: Answer[]
  /** The team's own answers to everything that was played; only for teams at the very end. */
  review: { categories: CategoryReview[]; adjustment: number } | null
  /** Only set at the very end. */
  results: Results | null
  master: {
    /** How many categories are played or running and can no longer be changed. */
    settledCount: number
    catalog: Category[]
    /** Only filled while categories can be chosen. */
    options: QuestionOptions[]
    grading: { questionIndex: number; question: Question; answers: Answer[] }[]
  } | null
}
