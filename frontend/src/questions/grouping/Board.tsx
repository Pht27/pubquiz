import { ItemContent, Label } from '../../components/Item'
import type { Grouping } from '../../lib/types'

/** All items for the screen, or the groups once the solution is known. */
export function GroupingBoard({ grouping }: { grouping: Grouping }) {
  const { items, solutions, groupSize } = grouping
  if (solutions)
    return (
      <ul className="space-y-4">
        {solutions.map((group) => (
          <li key={group.title} className="border-rail bg-bar flex items-center gap-6 rounded-xl border-2 p-4">
            {group.image && <img src={group.image} alt="" className="h-[18vh]" />}
            <div className="space-y-2">
              <p className="text-4xl font-bold">{group.title}</p>
              <ul className="flex flex-wrap gap-x-8 gap-y-1 text-2xl">
                {group.items.map((i) => (
                  <li key={i} className="flex items-center gap-1">
                    <Label>{items[i].label}</Label>
                    <ItemContent item={items[i]} imageClass="h-[8vh]" />
                  </li>
                ))}
              </ul>
            </div>
          </li>
        ))}
      </ul>
    )
  return (
    <ul className="grid min-h-0 flex-1 auto-rows-fr gap-5" style={{ gridTemplateColumns: `repeat(${groupSize}, minmax(0, 1fr))` }}>
      {items.map((item) => (
        <li key={item.label} className="border-rail bg-bar flex min-h-0 items-center gap-4 rounded-xl border-2 p-5 text-[min(3rem,2.7vw)] font-bold">
          <Label>{item.label}</Label>
          <ItemContent item={item} imageClass="h-[19vh]" />
        </li>
      ))}
    </ul>
  )
}
