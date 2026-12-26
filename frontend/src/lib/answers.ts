import type { Question } from './types'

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

/** One slot of an answer as readable text; empty if there is no answer. */
export function formatSlot(question: Question, slot: number, value: string) {
  if (question.matching) {
    const { options } = question.matching
    return parseIndexes(value).map((i) => options[i].label).join(' + ')
  }
  if (question.grouping && slot % 2 === 0) {
    const { items } = question.grouping
    return parseIndexes(value).map((i) => items[i].text ?? `Bild ${items[i].label}`).join(', ')
  }
  if (question.ordering) return parseIndexes(value).map((i) => question.ordering!.items[i].label).join(' – ')
  return value.trim()
}
