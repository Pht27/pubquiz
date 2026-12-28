import { sum } from '../../lib/format'
import type { QuestionWith } from '../types'
import { textOn, toSlices } from './slices'

// Neighbors differ, so that the slices can be told apart without colors.
const GRAYS = ['#8a8a8a', '#adadad', '#707070']
const OTHERS = '#a8a294'

interface Props {
  question: QuestionWith<'parliament'>
  /** The index of the party for each slot; slices without a party stay gray. */
  chosen?: (number | undefined)[]
  active?: number
  className: string
  onSelect?: (slot: number) => void
}

/** The seats as a half circle, like in the news. */
export function Chart({ question: { fields, parliament }, chosen = [], active, className, onSelect }: Props) {
  const { parties, seats, others, othersShare } = parliament
  const slices = toSlices(others > 0 ? [...seats, others] : seats)
  return (
    <div className={`bg-cream text-bottle flex flex-col ${className}`}>
      <svg
        viewBox="-139 -122 278 136"
        className="min-h-0 w-full flex-1 font-bold"
        role="img"
        aria-label={fields.map((field, i) => `${field.label}: ${parties[chosen[i] ?? -1]?.name ?? 'offen'}`).join(', ')}
      >
        {slices.map(({ path, name, share }, i) => {
          const party = parties[chosen[i] ?? -1]
          const isSlot = i < seats.length
          const isNarrow = (seats[i] ?? 0) < 0.07 * sum(seats)
          const color = !isSlot ? OTHERS : (party?.color ?? GRAYS[i % GRAYS.length])
          return (
            <g key={i} className={onSelect && isSlot ? 'cursor-pointer' : ''} onClick={() => isSlot && onSelect?.(i)}>
              <path d={path} fill={color} stroke="var(--color-cream)" strokeWidth={1.2} className="transition-[fill] duration-500" />
              {party && (
                <text x={name.x} y={name.y} fontSize={isNarrow ? 8 : 10} textAnchor="middle" dominantBaseline="central" fill={textOn(color)}>
                  {party.name}
                </text>
              )}
              {isSlot ? (
                <text x={share.x} y={share.y} fontSize={10} textAnchor="middle" dominantBaseline="central" fill="currentColor">
                  {fields[i].label}
                </text>
              ) : (
                // Too small for a label next to it, so it goes below the end of the half circle.
                <text x={100} y={9} fontSize={8} textAnchor="end" fill="currentColor">
                  Andere {othersShare}
                </text>
              )}
            </g>
          )
        })}
        {active !== undefined && (
          <path d={slices[active].path} fill="none" stroke="var(--color-brass)" strokeWidth={3} strokeLinejoin="round" className="pointer-events-none" />
        )}
      </svg>
    </div>
  )
}
