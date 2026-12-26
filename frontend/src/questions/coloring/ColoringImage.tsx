import { useEffect, useState, type CSSProperties } from 'react'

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
