import { expect, it } from 'vitest'
import { rankTeams, withoutCategory } from './ranking'
import type { Team } from './types'

const team = (id: string, total: number, categoryPoints = 0) => ({ id, total, categoryPoints }) as Team

it('shares ranks between equal teams and skips the next one', () => {
  const ranked = rankTeams([team('a', 5), team('b', 20), team('c', 20), team('d', 10)])
  expect(ranked.map((t) => [t.id, t.rank])).toEqual([['b', 1], ['c', 1], ['d', 3], ['a', 4]])
})

it('leaves out the points of the current category', () =>
  expect(withoutCategory([team('a', 12, 5), team('b', 8)]).map((t) => t.total)).toEqual([7, 8]))
