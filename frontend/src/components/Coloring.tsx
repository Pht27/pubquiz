import { useEffect, useRef, useState, type CSSProperties, type KeyboardEvent, type PointerEvent } from 'react'
import type { Field } from '../lib/types'

const files = new Map<string, Promise<string>>()

function loadSvg(url: string) {
  if (!files.has(url)) {
    const file = fetch(url).then((response) => {
      if (!response.ok) throw new Error(`HTTP ${response.status}`)
      return response.text()
    })
    // Try again next time instead of remembering the failure.
    file.catch(() => files.delete(url))
    files.set(url, file)
  }
  return files.get(url)!
}

interface ImageProps {
  url: string
  /** One per area; areas without a color stay gray. */
  colors?: (string | null)[]
  className: string
  onSelect?: (area: number) => void
}

/** The picture is part of our content, and it has to be inline, so that its areas can take on the colors. */
export function ColoringImage({ url, colors = [], className, onSelect }: ImageProps) {
  const [svg, setSvg] = useState('')
  useEffect(() => {
    let current = true
    const load = () =>
      loadSvg(url).then(
        (text) => current && setSvg(text),
        () => current && setTimeout(load, 1500),
      )
    void load()
    return () => {
      current = false
    }
  }, [url])

  const style = Object.fromEntries(colors.flatMap((color, i) => (color ? [[`--c${i + 1}`, color]] : []))) as CSSProperties
  return (
    <div
      className={`bg-cream [&>svg]:size-full ${className}`}
      style={style}
      onClick={(e) => {
        const area = (e.target as Element).closest('[data-area]')?.getAttribute('data-area')
        if (area) onSelect?.(Number(area) - 1)
      }}
      dangerouslySetInnerHTML={{ __html: svg }}
    />
  )
}

export function Swatch({ color }: { color?: string | null }) {
  if (!color) return <>keine</>
  return (
    <span
      role="img"
      aria-label={`Farbe ${color}`}
      className="border-cream inline-block h-6 w-12 rounded border-2 align-middle"
      style={{ backgroundColor: color }}
    />
  )
}

/** Tap an area, then pick its color; the picture shows the result right away. */
export function ColoringInput({ url, fields, values, disabled, onChange }: {
  url: string
  fields: Field[]
  values: string[]
  disabled: boolean
  onChange: (values: string[]) => void
}) {
  const [active, setActive] = useState(0)
  const used = [...new Set(values.filter((v) => v && v !== values[active]))]
  const pick = (color: string) => onChange(values.with(active, color))

  return (
    <div className="space-y-4">
      <ColoringImage url={url} colors={values} className="h-[30dvh] rounded-xl p-3" onSelect={setActive} />
      <div className="flex flex-wrap gap-2" role="group" aria-label="Fläche wählen">
        {fields.map((field, i) => (
          <button
            key={i}
            type="button"
            aria-pressed={active === i}
            className={`btn flex items-center gap-2 px-3 ${active === i ? 'border-brass' : ''}`}
            onClick={() => setActive(i)}
          >
            <span
              aria-hidden
              className={`size-5 rounded-full border-2 ${values[i] ? 'border-cream' : 'border-muted border-dashed'}`}
              style={{ backgroundColor: values[i] || undefined }}
            />
            {field.label}
          </button>
        ))}
      </div>
      <ColorPicker key={active} color={values[active]} disabled={disabled} onChange={pick} />
      {used.length > 0 && (
        <div className="flex flex-wrap items-center gap-2">
          <span className="text-muted">Schon benutzt:</span>
          {used.map((color) => (
            <button
              key={color}
              type="button"
              disabled={disabled}
              aria-label={`Farbe ${color} übernehmen`}
              className="border-cream size-10 rounded-lg border-2"
              style={{ backgroundColor: color }}
              onClick={() => pick(color)}
            />
          ))}
        </div>
      )}
    </div>
  )
}

/** Hue in degrees, saturation and brightness from 0 to 1. */
interface Hsv {
  h: number
  s: number
  v: number
}

function toHex({ h, s, v }: Hsv) {
  const channel = (n: number) => {
    const k = (n + h / 60) % 6
    return Math.round((v - v * s * Math.max(0, Math.min(k, 4 - k, 1))) * 255)
      .toString(16)
      .padStart(2, '0')
  }
  return `#${channel(5)}${channel(3)}${channel(1)}`
}

function toHsv(hex: string): Hsv {
  const [r, g, b] = [1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16) / 255)
  const v = Math.max(r, g, b)
  const range = v - Math.min(r, g, b)
  const h = range === 0 ? 0 : v === r ? ((g - b) / range + 6) % 6 : v === g ? (b - r) / range + 2 : (r - g) / range + 4
  return { h: h * 60, s: v === 0 ? 0 : range / v, v }
}

const clamp = (n: number) => Math.min(1, Math.max(0, n))
const KEY_STEPS: Record<string, [number, number]> = { ArrowLeft: [-1, 0], ArrowRight: [1, 0], ArrowUp: [0, 1], ArrowDown: [0, -1] }

function ColorPicker({ color, disabled, onChange }: { color: string; disabled: boolean; onChange: (color: string) => void }) {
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
