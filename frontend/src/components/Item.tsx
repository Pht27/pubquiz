import type { Item } from '../lib/types'

/** Pictures and text of an item, plus its name once that is known. */
export function ItemContent({ item, imageClass }: { item: Item; imageClass: string }) {
  return (
    <span className="flex min-w-0 flex-wrap items-center gap-2">
      {item.images.map((url) => (
        <img key={url} src={url} alt={item.alt ?? ''} className={`rounded-sm object-contain ${imageClass}`} />
      ))}
      {item.text && <span className="min-w-0 break-words">{item.text}</span>}
      {item.name && <span className="text-brass font-bold">{item.name}</span>}
    </span>
  )
}

export function Label({ children }: { children: string }) {
  return <span className="font-display text-brass w-[1.4em] shrink-0 text-center">{children}</span>
}

/** For places where a picture cannot be shown. */
export const itemName = (item: Item) => item.text ?? item.alt ?? `Bild ${item.label}`
