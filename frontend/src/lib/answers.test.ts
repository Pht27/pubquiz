import { describe, expect, it } from 'vitest'
import { itemsInOrder, joinIndexes, parseIndexes } from './answers'

describe('indexes', () => {
  it('reads an empty answer as no choice', () => expect(parseIndexes('')).toEqual([]))
  it('sorts by number, not by text', () => expect(joinIndexes([10, 2, 5])).toBe('2,5,10'))
  it('survives a round trip', () => expect(parseIndexes(joinIndexes([3, 0]))).toEqual([0, 3]))
})

describe('itemsInOrder', () => {
  const solution = [2, 0, 3, 1]
  it('keeps everything if the order is right', () => expect(itemsInOrder(solution, solution)).toEqual(solution))
  it('takes out only the item that spoils the order', () => expect(itemsInOrder([1, 2, 0, 3], solution)).toEqual([2, 0, 3]))
  it('keeps a single item if the order is reversed', () => expect(itemsInOrder([1, 3, 0, 2], solution)).toHaveLength(1))
  it('handles incomplete and empty answers', () => {
    expect(itemsInOrder([2, 1], solution)).toEqual([2, 1])
    expect(itemsInOrder([], solution)).toEqual([])
  })
})
