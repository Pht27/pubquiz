import { expect, it } from 'vitest'
import { rankTeams } from './ranking'
import type { Team } from './types'

const team = (id: string, total: number) => ({ id, total }) as Team

it('shares ranks between equal teams and skips the next one', () => {
  const ranked = rankTeams([team('a', 5), team('b', 20), team('c', 20), team('d', 10)])
  expect(ranked.map((t) => [t.id, t.rank])).toEqual([['b', 1], ['c', 1], ['d', 3], ['a', 4]])
})
