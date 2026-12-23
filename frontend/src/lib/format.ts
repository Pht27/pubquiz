import type { QuizView } from './types'

export const formatPoints = (points: number) => points.toLocaleString('de-DE', { maximumFractionDigits: 2 })

export const pointsLabel = (points: number) => `${formatPoints(points)} ${points === 1 ? 'Punkt' : 'Punkte'}`

/** The categories drawn for the team to pick from. */
export const pickOptions = (view: QuizView) => view.categories.filter((c) => view.pickOptions.includes(c.id))

/** Teams that pick may stop early, so the number of rounds is only known for a fixed order. */
export const roundLabel = ({ categoryIndex, categories, teamsPick }: QuizView) =>
  teamsPick ? `Runde ${categoryIndex + 1}` : `Runde ${categoryIndex + 1} von ${categories.length}`
