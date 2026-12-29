import type { Call } from '../../lib/hub'
import type { ReceivedView } from '../../lib/useQuiz'

/** If teams pick, what to start with, as there is no last team yet. */
export function FirstCategory({ view, call }: { view: ReceivedView; call: Call }) {
  if (!view.teamsPick || view.categories.length === 0) return null
  return (
    <label className="border-rail flex flex-wrap items-center gap-3 rounded-xl border-2 p-4 text-lg font-semibold">
      Erste Kategorie
      <select
        className="border-rail bg-bar min-w-0 rounded-lg border-2 px-3 py-2"
        value={view.firstCategoryId ?? ''}
        onChange={(e) => call('SetFirstCategory', e.target.value || null)}
      >
        <option value="">wird ausgelost</option>
        {view.categories.map(({ id, title }) => (
          <option key={id} value={id}>
            {title}
          </option>
        ))}
      </select>
    </label>
  )
}
