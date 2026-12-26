import type { Call } from '../../lib/hub'
import type { Sound } from '../../lib/types'

const SOUND_LABELS: [Sound, string][] = [
  ['intro', 'Intro'],
  ['think1', 'Denken 1'],
  ['think2', 'Denken 2'],
  ['inputClosed', 'Lock In 1'],
  ['grading', 'Lock In 2'],
  ['winner', 'Sieger'],
]

export function Soundboard({ playing, call }: { playing: Sound | null; call: Call }) {
  return (
    <section className="border-rail space-y-3 rounded-xl border-2 p-4">
      <h2 className="text-xl font-bold">Soundboard</h2>
      <div className="grid grid-cols-2 gap-2">
        {SOUND_LABELS.map(([sound, label]) => (
          <button key={sound} className="btn px-2" onClick={() => call('PlaySound', sound)}>
            {label}
          </button>
        ))}
      </div>
      <button className="btn w-full" disabled={!playing} onClick={() => call('StopSound')}>
        Ton stoppen
      </button>
    </section>
  )
}
