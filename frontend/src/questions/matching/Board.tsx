import { ItemContent, Label } from '../../components/Item'
import type { Matching } from '../../lib/types'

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
            <ItemContent item={prompt} imageClass={!large ? 'h-[7vh]' : prompt.text ? 'h-[14vh]' : 'h-[20vh]'} />
            <span className="text-muted" aria-hidden>
              →
            </span>
            {solutions[i].map((option) => (
              <span key={option} className="flex min-w-0 items-center">
                <Label>{options[option].label}</Label>
                <ItemContent item={options[option]} imageClass={options[option].images.length > 3 ? 'h-[4vh]' : options[option].alt ? 'h-[11vh]' : 'h-[7vh]'} />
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
              <ItemContent item={item} imageClass={item.alt ? 'h-[13vh]' : !item.text ? imageClass(item.images.length) : large && items === prompts ? 'h-[16vh]' : 'h-[8vh]'} />
            </li>
          ))}
        </ul>
      ))}
    </div>
  )
}
