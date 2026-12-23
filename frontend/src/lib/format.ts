export const formatPoints = (points: number) => points.toLocaleString('de-DE', { maximumFractionDigits: 2 })

export const pointsLabel = (points: number) => `${formatPoints(points)} ${points === 1 ? 'Punkt' : 'Punkte'}`
