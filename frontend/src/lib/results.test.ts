import { expect, it } from 'vitest'
import { bestCategories } from './results'
import type { Results, Team } from './types'

const results = {
  categories: [
    { id: 'a', title: 'A', points: { x: 10, y: 0 } },
    { id: 'b', title: 'B', points: { x: 8, y: 0 } },
    { id: 'c', title: 'C', points: { x: 8, y: 0 } },
  ],
} as unknown as Results
const best = (id: string, jokerCategoryId: string | null) => bestCategories(results, { id, jokerCategoryId } as Team)

it('finds the best category', () => expect(best('x', null)).toEqual(['A']))
it('does not count the joker', () => expect(best('x', 'a')).toEqual(['B', 'C']))
it('finds none without points', () => expect(best('y', null)).toEqual([]))
