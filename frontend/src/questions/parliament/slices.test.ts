import { describe, expect, it } from 'vitest'
import { textOn, toSlices } from './slices'

describe('slices', () => {
  it('fills the half circle from left to right', () => {
    const [left, right] = toSlices([1, 1])
    expect(left.path).toMatch(/^M-100\.00 .* 0 0 1 -?0\.00 -100\.00 /)
    expect(right.path).toMatch(/^M-?0\.00 -100\.00 .* 0 0 1 100\.00 /)
    expect(left.name.x).toBeCloseTo(-right.name.x)
    expect(left.name.y).toBeLessThan(0)
  })
  it('gives each party room according to its seats', () => {
    const [large, small] = toSlices([3, 1])
    expect(large.share.x).toBeLessThan(0)
    expect(small.share.x).toBeGreaterThan(0)
  })
})

it('keeps names readable', () => {
  expect(['#000000', '#e3000f', '#ffed00'].map(textOn)).toEqual(['#ffffff', '#ffffff', '#000000'])
})
