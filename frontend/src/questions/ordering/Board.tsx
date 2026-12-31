import { ItemContent, Label } from '../../components/Item'
import type { Ordering } from '../../lib/types'

/** Items to put in order; the reveal shows them in the right one. */
export function OrderingBoard({ ordering }: { ordering: Ordering }) {
  const { items, solution, nameItems } = ordering
  if (nameItems)
    return (
      <ol className="grid grid-cols-4 gap-[2vh]">
        {(solution ?? items.map((_, i) => i)).map((i) => (
          <li key={i} className="border-rail bg-bar flex flex-col items-center gap-[1vh] rounded-xl border-2 p-[1.5vh] text-3xl font-bold">
            <ItemContent item={{ ...items[i], name: null }} imageClass="h-[20vh]" />
            <span className="flex max-w-full items-center gap-2">
              <Label>{items[i].label}</Label>
              {items[i].name && <span className="text-brass min-w-0 break-words">{items[i].name}</span>}
            </span>
          </li>
        ))}
      </ol>
    )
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
