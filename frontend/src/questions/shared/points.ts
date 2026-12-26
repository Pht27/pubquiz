export const pointsColor = (points: number, max: number) =>
  points >= max ? 'text-correct' : points > 0 ? 'text-brass' : 'text-wrong'

/** For places that only tell right from wrong. */
export const hitColor = (points: number | undefined) => (points ? 'text-correct' : 'text-wrong')
