import { useRef } from 'react'
import type { Sound, SoundCommand } from '../lib/types'
import { useCommand } from '../lib/useCommand'

const SOUNDS: Sound[] = ['intro', 'think1', 'think2', 'inputClosed', 'grading', 'winner']

/** Quieter than the rest, so that teams can talk over it. */
const THINKING_VOLUME = 0.7

/** Plays the sound effects on the screen, one at a time. */
export function SoundPlayer({ command }: { command: SoundCommand | null }) {
  const container = useRef<HTMLDivElement>(null)
  useCommand(command, ({ sound }) => {
    container.current?.querySelectorAll('audio').forEach((audio) => {
      audio.pause()
      if (audio.dataset.sound !== sound) return
      audio.currentTime = 0
      audio.volume = audio.loop ? THINKING_VOLUME : 1
      audio.play().catch((e) => console.error('Sound failed', e))
    })
  })

  return (
    <div ref={container} hidden>
      {SOUNDS.map((sound) => (
        <audio key={sound} data-sound={sound} src={`/sounds/${sound}.mp3`} preload="auto" loop={sound.startsWith('think')} />
      ))}
    </div>
  )
}
