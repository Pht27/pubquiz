import { describe, expect, it } from 'vitest'
import { joinIndexes, parseIndexes } from './answers'

describe('indexes', () => {
  it('reads an empty answer as no choice', () => expect(parseIndexes('')).toEqual([]))
  it('sorts by number, not by text', () => expect(joinIndexes([10, 2, 5])).toBe('2,5,10'))
  it('survives a round trip', () => expect(parseIndexes(joinIndexes([3, 0]))).toEqual([0, 3]))
})
