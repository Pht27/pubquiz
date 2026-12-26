import { useEffect, useRef, useState, type CSSProperties, type KeyboardEvent, type PointerEvent } from 'react'
import { toHex, toHsv, type Hsv } from '../../lib/color'

const clamp = (n: number) => Math.min(1, Math.max(0, n))
const KEY_STEPS: Record<string, [number, number]> = { ArrowLeft: [-1, 0], ArrowRight: [1, 0], ArrowUp: [0, 1], ArrowDown: [0, -1] }

export function ColorPicker({ color, disabled, onChange }: { color: string; disabled: boolean; onChange: (color: string) => void }) {
  // Black, white and gray have no hue of their own, so the position is kept apart from the color.
  const [hsv, setHsv] = useState<Hsv>(() => (color ? toHsv(color) : { h: 0, s: 0.85, v: 0.9 }))
  const last = useRef(color)
  const field = useRef<HTMLDivElement>(null)
  useEffect(() => {
    if (color && color !== last.current) setHsv(toHsv(color))
    last.current = color
  }, [color])

  const change = (next: Hsv) => {
    if (disabled) return
    setHsv(next)
    last.current = toHex(next)
    onChange(last.current)
  }
  const drag = (e: PointerEvent<HTMLDivElement>) => {
    const box = field.current!.getBoundingClientRect()
    change({ ...hsv, s: clamp((e.clientX - box.left) / box.width), v: clamp(1 - (e.clientY - box.top) / box.height) })
  }
  const step = (e: KeyboardEvent) => {
    const direction = KEY_STEPS[e.key]
    if (!direction) return
    e.preventDefault()
    change({ ...hsv, s: clamp(hsv.s + direction[0] * 0.02), v: clamp(hsv.v + direction[1] * 0.02) })
  }

  return (
    <div className={`space-y-4 ${disabled ? 'pointer-events-none opacity-50' : ''}`}>
      <input
        type="range"
        min={0}
        max={359}
        value={Math.round(hsv.h)}
        disabled={disabled}
        aria-label="Farbton"
        className="hue-slider"
        style={{ '--thumb': `hsl(${hsv.h} 100% 50%)` } as CSSProperties}
        onChange={(e) => change({ ...hsv, h: Number(e.target.value) })}
      />
      {/* Black and white are in the corners, so touches next to the field count as well. */}
      <div
        role="slider"
        tabIndex={disabled ? -1 : 0}
        aria-label="Sättigung und Helligkeit"
        aria-valuenow={Math.round(hsv.v * 100)}
        aria-valuetext={`Sättigung ${Math.round(hsv.s * 100)} %, Helligkeit ${Math.round(hsv.v * 100)} %`}
        className="relative -mx-4 -my-3 touch-none px-4 py-3"
        onPointerDown={(e) => {
          e.currentTarget.setPointerCapture(e.pointerId)
          drag(e)
        }}
        onPointerMove={(e) => e.currentTarget.hasPointerCapture(e.pointerId) && drag(e)}
        onKeyDown={step}
      >
        <div
          ref={field}
          className="relative h-44 rounded-lg"
          style={{
            background: `linear-gradient(to top, #000, transparent), linear-gradient(to right, #fff, transparent), hsl(${hsv.h} 100% 50%)`,
          }}
        >
          {color && (
            <span
              aria-hidden
              className="pointer-events-none absolute size-9 -translate-1/2 rounded-full border-4 border-white shadow-[0_0_0_2px_#000]"
              style={{ left: `${hsv.s * 100}%`, top: `${(1 - hsv.v) * 100}%`, backgroundColor: color }}
            />
          )}
        </div>
      </div>
    </div>
  )
}
