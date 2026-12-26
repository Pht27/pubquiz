import { expect, it } from 'vitest'
import { toHex, toHsv } from './color'

it.each(['#000000', '#ffffff', '#808080', '#ff0000', '#00ff00', '#0000ff', '#e1020c', '#1c69d4', '#f0a1f3'])(
  'converts %s to HSV and back',
  (color) => expect(toHex(toHsv(color))).toBe(color),
)

it('finds hue, saturation and brightness', () => {
  expect(toHsv('#00ff00')).toEqual({ h: 120, s: 1, v: 1 })
  expect(toHsv('#000000')).toEqual({ h: 0, s: 0, v: 0 })
})
