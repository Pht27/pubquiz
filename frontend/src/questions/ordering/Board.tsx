import { ItemContent, Label } from '../../components/Item'
import type { Ordering } from '../../lib/types'

/** Items to put in order; the reveal shows them in the right one. */
export function OrderingBoard({ ordering }: { ordering: Ordering }) {
  const { items, solution } = ordering
  return (
    <ol className="space-y-[1.5vh]">
      {(solution ?? items.map((_, i) => i)).map((i) => (
        <li key={i} className="border-rail bg-bar flex items-center gap-4 rounded-xl border-2 px-5 py-[1.8vh] text-4xl font-bold">
          <Label>{items[i].label}</Label>
          <span className="min-w-0 flex-1">
            <ItemContent item={{ ...items[i], name: null }} imageClass="h-[8vh]" />
          </span>
          {items[i].name && <span className="text-brass shrink-0 tabular-nums">{items[i].name}</span>}
        </li>
      ))}
    </ol>
  )
}
