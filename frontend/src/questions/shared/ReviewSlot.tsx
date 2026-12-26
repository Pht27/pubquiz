import type { ReactNode } from 'react'
import { ItemContent } from '../../components/Item'
import { signed } from '../../lib/format'
import type { Item } from '../../lib/types'
import { pointsColor } from './points'

export function ReviewSlot({ label, points, max, children }: { label: ReactNode; points: number; max: number; children: ReactNode }) {
  return (
    <div className="border-rail flex justify-between gap-4 border-l-4 pl-3">
      <div className="min-w-0 space-y-1">
        <div className="text-muted">{label}</div>
        {children}
      </div>
      <span className={`shrink-0 font-bold ${pointsColor(points, max)}`}>{signed(points)}</span>
    </div>
  )
}

export function Line({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="flex flex-wrap items-center gap-x-2 gap-y-1">
      <span>{label}:</span>
      <span className="min-w-0 font-bold break-words">{children}</span>
    </div>
  )
}

export function Items({ items }: { items: Item[] }) {
  if (items.length === 0) return <>keine</>
  return (
    <span className="flex flex-wrap items-center gap-x-4 gap-y-2">
      {items.map((item) => (
        <ItemContent key={item.label} item={item} imageClass="h-10" />
      ))}
    </span>
  )
}

/** Skips indexes that no longer exist. */
export const pick = (items: Item[], indexes: number[]) => indexes.flatMap((i) => items[i] ?? [])
