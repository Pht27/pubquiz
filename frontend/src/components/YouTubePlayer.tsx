import { useEffect, useRef } from 'react'
import type { MediaCommand, YouTubeVideo } from '../lib/types'

/** YouTube video in the page, started and paused by the quizmaster. Its own controls work as well. */
export function YouTubePlayer({ video, command }: { video: YouTubeVideo; command: MediaCommand | null }) {
  const frame = useRef<HTMLIFrameElement>(null)
  // A command from before this page was opened must not start any sound.
  const handled = useRef(command?.nonce)

  useEffect(() => {
    if (!command || handled.current === command.nonce) return
    handled.current = command.nonce
    const send = (func: string, ...args: unknown[]) =>
      frame.current?.contentWindow?.postMessage(JSON.stringify({ event: 'command', func, args }), '*')
    if (command.action === 'pause') return send('pauseVideo')
    if (command.action === 'restart') send('seekTo', video.startSeconds, true)
    send('playVideo')
  }, [command, video.startSeconds])

  const params = new URLSearchParams({
    start: String(video.startSeconds),
    enablejsapi: '1',
    origin: location.origin,
    rel: '0',
  })
  return (
    <iframe
      ref={frame}
      src={`https://www.youtube-nocookie.com/embed/${video.id}?${params}`}
      title="Video zur Auflösung"
      allow="autoplay; encrypted-media; fullscreen"
      referrerPolicy="strict-origin-when-cross-origin"
      className="aspect-video max-h-[55vh] w-full rounded-xl"
    />
  )
}
