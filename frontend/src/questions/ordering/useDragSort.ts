import { useRef, useState, type PointerEvent } from 'react'

export interface Drag {
  from: number
  /** Where the row would land now. */
  to: number
  offset: number
  /** How far the other rows move to make room. */
  step: number
}

/** Lets a list be reordered by dragging a handle with finger or mouse. The order changes only on release. */
export function useDragSort(disabled: boolean, onMove: (from: number, to: number) => void) {
  const list = useRef<HTMLOListElement>(null)
  const start = useRef<{ y: number; rows: DOMRect[] } | null>(null)
  const [drag, setDrag] = useState<Drag | null>(null)

  const stop = () => {
    start.current = null
    setDrag(null)
  }
  const handle = (index: number) => ({
    onPointerDown: (e: PointerEvent<HTMLElement>) => {
      if (disabled || start.current || e.button !== 0) return
      e.currentTarget.setPointerCapture(e.pointerId)
      const rows = [...list.current!.children].map((row) => row.getBoundingClientRect())
      start.current = { y: e.clientY, rows }
      const gap = rows.length > 1 ? rows[1].top - rows[0].bottom : 0
      setDrag({ from: index, to: index, offset: 0, step: rows[index].height + gap })
    },
    onPointerMove: (e: PointerEvent<HTMLElement>) => {
      if (!start.current || !drag) return
      const { y, rows } = start.current
      const middle = (row: DOMRect) => row.top + row.height / 2
      // Stay within the list.
      const offset = Math.min(
        rows[rows.length - 1].bottom - rows[drag.from].bottom,
        Math.max(rows[0].top - rows[drag.from].top, e.clientY - y),
      )
      // A row makes room as soon as the leading edge of the dragged one passes its middle.
      const { top, bottom } = rows[drag.from]
      const to =
        offset > 0
          ? drag.from + rows.filter((row, i) => i > drag.from && bottom + offset > middle(row)).length
          : drag.from - rows.filter((row, i) => i < drag.from && top + offset < middle(row)).length
      setDrag({ ...drag, offset, to })
    },
    onPointerUp: () => {
      if (drag && drag.to !== drag.from) onMove(drag.from, drag.to)
      stop()
    },
    onPointerCancel: stop,
  })
  const shift = (index: number) => {
    if (!drag) return undefined
    if (index === drag.from) return drag.offset
    if (index > drag.from && index <= drag.to) return -drag.step
    if (index < drag.from && index >= drag.to) return drag.step
    return 0
  }
  return { list, drag, handle, shift }
}

/** How many places a row moves while another one is dragged past it. */
export const position = (index: number, { from, to }: Drag) =>
  index === from ? to - from : index > from && index <= to ? -1 : index < from && index >= to ? 1 : 0
