import type { Grouping, Hints, Item, Matching, Ordering } from '../lib/types'

/** Pictures and text of an item, plus its name once that is known. */
export function ItemContent({ item, imageClass }: { item: Item; imageClass: string }) {
  return (
    <span className="flex min-w-0 flex-wrap items-center gap-2">
      {item.images.map((url) => (
        <img key={url} src={url} alt="" className={`rounded-sm object-contain ${imageClass}`} />
      ))}
      {item.text && <span className="min-w-0 break-words">{item.text}</span>}
      {item.name && <span className="text-brass font-bold">{item.name}</span>}
    </span>
  )
}

export function Label({ children }: { children: string }) {
  return <span className="font-display text-brass w-[1.4em] shrink-0 text-center">{children}</span>
}

/** Prompts and options side by side for the screen; the options move to their prompts during the reveal. */
export function MatchingBoard({ matching }: { matching: Matching }) {
  const { prompts, options, solutions } = matching
  // Few items get more room.
  const dense = options.length > 6
  const large = prompts.length <= 3
  const imageClass = (count: number) => (large && count === 1 ? 'h-[22vh]' : count === 1 ? 'h-[14vh]' : count === 2 ? 'h-[9vh]' : 'h-[5vh]')
  const cell = `border-rail bg-bar flex min-h-0 items-center gap-3 rounded-xl border-2 px-4 py-1 ${dense ? 'text-3xl' : 'text-4xl'}`

  if (solutions)
    return (
      <ul className="grid content-center gap-2">
        {prompts.map((prompt, i) => (
          <li key={prompt.label} className={cell}>
            <Label>{prompt.label}</Label>
            <ItemContent item={prompt} imageClass={large ? 'h-[20vh]' : 'h-[7vh]'} />
            <span className="text-muted" aria-hidden>
              →
            </span>
            {solutions[i].map((option) => (
              <span key={option} className="flex min-w-0 items-center">
                <Label>{options[option].label}</Label>
                <ItemContent item={options[option]} imageClass={options[option].images.length > 3 ? 'h-[4vh]' : 'h-[7vh]'} />
              </span>
            ))}
          </li>
        ))}
      </ul>
    )

  return (
    <div className="grid min-h-0 flex-1 grid-cols-2 gap-10">
      {[prompts, options].map((items, column) => (
        <ul key={column} className={`grid min-h-0 auto-rows-fr gap-2 ${items.length > 4 ? 'grid-cols-2' : ''}`}>
          {items.map((item) => (
            <li key={item.label} className={cell}>
              <Label>{item.label}</Label>
              <ItemContent item={item} imageClass={item.text ? 'h-[8vh]' : imageClass(item.images.length)} />
            </li>
          ))}
        </ul>
      ))}
    </div>
  )
}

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
    <ul className="grid min-h-0 flex-1 auto-rows-fr gap-5" style={{ gridTemplateColumns: `repeat(${groupSize}, 1fr)` }}>
      {items.map((item) => (
        <li key={item.label} className="border-rail bg-bar flex min-h-0 items-center gap-4 rounded-xl border-2 p-5 text-5xl font-bold">
          <Label>{item.label}</Label>
          <ItemContent item={item} imageClass="h-[19vh]" />
        </li>
      ))}
    </ul>
  )
}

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

/** Hints one below the other, or side by side if they are pictures; hidden ones keep their place. */
export function HintsBoard({ hints, compact = false }: { hints: Hints; compact?: boolean }) {
  const slots = Array.from({ length: hints.total }, (_, i) => hints.items[i] as Item | undefined)

  if (hints.items.some((item) => item.images.length > 0))
    return (
      <ol className="grid gap-6" style={{ gridTemplateColumns: `repeat(${hints.total}, minmax(0, 1fr))` }}>
        {slots.map((item, i) => (
          <li key={i} className={`flex flex-col items-center justify-center gap-3 text-center ${compact ? '' : 'h-[55vh]'}`}>
            {item ? (
              <>
                {item.images.map((url) => (
                  <img key={url} src={url} alt="" className={`w-full object-contain ${compact ? 'h-[32vh]' : 'min-h-0 flex-1'}`} />
                ))}
                {item.text && <span className="text-3xl font-bold">{item.text}</span>}
                {item.name && <span className="text-brass text-2xl font-bold">{item.name}</span>}
              </>
            ) : (
              <span className="border-rail text-rail font-display grid h-full w-full place-content-center rounded-xl border-2 text-8xl">
                {i + 1}
              </span>
            )}
          </li>
        ))}
      </ol>
    )

  if (compact) return <p className="text-3xl">{hints.items.map((item) => item.text).join(' · ')}</p>
  return (
    <ol className="space-y-5 text-5xl font-bold">
      {slots.map((item, i) => (
        <li key={i} className="border-rail flex gap-6 rounded-xl border-2 px-6 py-4">
          <span className="text-brass">{i + 1}</span>
          {item?.text ?? <span className="text-rail">…</span>}
        </li>
      ))}
    </ol>
  )
}
