const OUTER = 100
const INNER = 42

/** On the half circle, 0 is on the left and 1 on the right. */
const point = (share: number, radius: number) => ({
  x: -Math.cos(share * Math.PI) * radius,
  y: -Math.sin(share * Math.PI) * radius,
})

const coordinates = (share: number, radius: number) => {
  const { x, y } = point(share, radius)
  return `${x.toFixed(2)} ${y.toFixed(2)}`
}

/** Slices of a half circle around the origin, with places for the name inside and the percentage outside. */
export function toSlices(seats: number[]) {
  const total = seats.reduce((a, b) => a + b, 0)
  let before = 0
  return seats.map((count) => {
    const start = before / total
    before += count
    const end = before / total
    const middle = (start + end) / 2
    return {
      // No slice is larger than the half circle, so the short arc is always the right one.
      path: `M${coordinates(start, OUTER)} A${OUTER} ${OUTER} 0 0 1 ${coordinates(end, OUTER)} L${coordinates(end, INNER)} A${INNER} ${INNER} 0 0 0 ${coordinates(start, INNER)} Z`,
      name: point(middle, 73),
      // Percentages are wider than high, so they need more room at the sides.
      share: { x: point(middle, 121).x, y: point(middle, 112).y },
    }
  })
}

/** Black or white, whichever is easier to read on the color. */
export function textOn(color: string) {
  const [r, g, b] = [1, 3, 5].map((i) => parseInt(color.slice(i, i + 2), 16))
  return r * 0.299 + g * 0.587 + b * 0.114 > 150 ? '#000000' : '#ffffff'
}
