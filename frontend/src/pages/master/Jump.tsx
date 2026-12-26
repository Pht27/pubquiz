import type { Call } from '../../lib/hub'
import type { ReceivedView } from '../../lib/useQuiz'

export function Jump({ view, call }: { view: ReceivedView; call: Call }) {
  return (
    <section className="border-rail space-y-2 rounded-xl border-2 p-4">
      <h2 className="text-xl font-bold">Zu Kategorie springen</h2>
      {view.categories.slice(0, view.plannedCount).map((c, i) => (
        <button
          key={c.id}
          className={`btn w-full text-left ${i === view.categoryIndex ? 'border-brass' : ''}`}
          onClick={() => confirm(`Zu „${c.title}“ springen?`) && call('JumpToCategory', i)}
        >
          {i + 1}. {c.title}
        </button>
      ))}
    </section>
  )
}
