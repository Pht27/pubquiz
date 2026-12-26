import type { QuizView } from './types'

export const formatPoints = (points: number) => points.toLocaleString('de-DE', { maximumFractionDigits: 2 })

export const pointsLabel = (points: number) => `${formatPoints(points)} ${points === 1 ? 'Punkt' : 'Punkte'}`

/** The categories drawn for the team to pick from. */
export const pickOptions = (view: QuizView) => view.categories.filter((c) => view.pickOptions.includes(c.id))

export const roundLabel = ({ categoryIndex, roundCount }: QuizView) => `Runde ${categoryIndex + 1} von ${roundCount}`

export const signed = (points: number) => `${points < 0 ? '−' : '+'}${formatPoints(Math.abs(points))}`

export const sum = (points: number[]) => points.reduce((total, p) => total + p, 0)
