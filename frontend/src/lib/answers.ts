// Chosen options and items travel as "2,5"; see backend/Pubquiz.Api/Scoring.cs
export const parseIndexes = (value: string) => (value ? value.split(',').map(Number) : [])
export const joinIndexes = (indexes: number[]) => [...indexes].sort((a, b) => a - b).join(',')

/**
 * The most items of an answer that are in the right order among themselves; the points depend on how many there are.
 * Mirrors Scoring.SuggestOrder in the backend.
 */
export function itemsInOrder(chosen: number[], solution: number[]) {
  const best: number[][] = []
  chosen.forEach((item, i) => {
    const before = best.filter((_, j) => solution.indexOf(chosen[j]) < solution.indexOf(item))
    best[i] = [...before.reduce((a, b) => (b.length > a.length ? b : a), []), item]
  })
  return best.reduce((a, b) => (b.length > a.length ? b : a), [])
}
