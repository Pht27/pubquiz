import { useRef } from 'react'
import type { MediaCommand, YouTubeVideo } from '../lib/types'
import { useCommand } from '../lib/useCommand'

/** YouTube video in the page, started and paused by the quizmaster. Its own controls work as well. */
export function YouTubePlayer({ video, command }: { video: YouTubeVideo; command: MediaCommand | null }) {
  const frame = useRef<HTMLIFrameElement>(null)
  useCommand(command, ({ action, target }) => {
    const send = (func: string, ...args: unknown[]) =>
      frame.current?.contentWindow?.postMessage(JSON.stringify({ event: 'command', func, args }), '*')
    if (action === 'pause' || target !== 'youTube') return send('pauseVideo')
    if (action === 'play') return send('playVideo')
    // Unlike seekTo, this keeps the end.
    send('loadVideoById', { videoId: video.id, startSeconds: video.startSeconds, endSeconds: video.endSeconds ?? undefined })
  })

  const params = new URLSearchParams({
    start: String(video.startSeconds),
    ...(video.endSeconds && { end: String(video.endSeconds) }),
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
      className="aspect-video max-h-[55vh] w-full min-w-0 rounded-xl"
    />
  )
}
