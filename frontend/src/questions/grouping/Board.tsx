import { ItemContent, Label } from '../../components/Item'
import type { Grouping } from '../../lib/types'

/** All items for the screen, or the groups once the solution is known. */
export function GroupingBoard({ grouping }: { grouping: Grouping }) {
  const { items, solutions, groupSize, titleLabel, titleOptions } = grouping
  if (solutions)
    return (
      <ul className="space-y-4">
        {solutions.map((group) => (
          <li key={group.title} className="border-rail bg-bar flex items-center gap-6 rounded-xl border-2 p-4">
            {group.image && <img src={group.image} alt={group.title} className={titleOptions ? 'h-[12vh] rounded-sm' : 'h-[18vh]'} />}
            <div className="space-y-2">
              {!(titleOptions && group.image) && <p className="text-4xl font-bold">{group.title}</p>}
              <ul className={`flex flex-wrap gap-y-1 text-2xl ${titleOptions ? 'gap-x-3' : 'gap-x-8'}`}>
                {group.items.map((i) => (
                  <li key={i} className="flex items-center gap-1">
                    {!items[i].alt && <Label>{items[i].label}</Label>}
                    <ItemContent item={items[i]} imageClass={items[i].alt ? 'h-[9vh]' : 'h-[8vh]'} />
                  </li>
                ))}
              </ul>
            </div>
          </li>
        ))}
      </ul>
    )
  const board = (
    <ul className="grid min-h-0 flex-1 auto-rows-fr gap-5" style={{ gridTemplateColumns: `repeat(${groupSize}, minmax(0, 1fr))` }}>
      {items.map((item) => (
        <li key={item.label} className={`border-rail bg-bar flex min-h-0 items-center gap-4 rounded-xl border-2 text-[min(3rem,2.7vw)] font-bold ${item.alt ? 'justify-center p-2' : 'p-5'}`}>
          {!item.alt && <Label>{item.label}</Label>}
          <ItemContent item={item} imageClass={item.alt ? 'h-[14vh]' : 'h-[19vh]'} />
        </li>
      ))}
    </ul>
  )
  if (!titleOptions) return board
  return (
    <>
      {board}
      <ul className="flex justify-center gap-4 text-2xl font-bold" aria-label={titleLabel ?? undefined}>
        {titleOptions.map(({ title, image }) => (
          <li key={title} className="border-brass flex items-center rounded-xl border-2 p-2">
            {image && <img src={image} alt={title} className="h-[7vh] rounded-sm" />}
            {!image && title}
          </li>
        ))}
      </ul>
    </>
  )
}
