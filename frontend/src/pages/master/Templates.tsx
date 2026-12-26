import { useEffect, useState, type FormEvent } from 'react'
import { listTemplates } from '../../lib/api'
import type { Call } from '../../lib/hub'

/** Loads and saves prepared setups: categories, their order, the number of rounds and the selected questions. */
export function Templates({ canSave, call }: { canSave: boolean; call: Call }) {
  const [names, setNames] = useState<string[]>([])
  const [name, setName] = useState('')
  const [status, setStatus] = useState<string | null>(null)

  useEffect(() => {
    listTemplates().then(setNames, () => setStatus('Die Vorlagen konnten nicht geladen werden.'))
  }, [])

  /** Failed calls show their own message, so only success needs a status. */
  const run = async (method: 'LoadTemplate' | 'SaveTemplate' | 'DeleteTemplate', template: string, success: string) => {
    setStatus(null)
    const updated = await call(method, template)
    if (!updated) return false
    setNames(updated)
    setStatus(success)
    return true
  }

  const load = async (template: string) => {
    if (canSave && !confirm(`Vorlage „${template}“ laden? Sie ersetzt die jetzige Auswahl.`)) return
    if (await run('LoadTemplate', template, `„${template}“ ist geladen.`)) setName(template)
  }

  const save = (event: FormEvent) => {
    event.preventDefault()
    const trimmed = name.trim()
    const existing = names.find((n) => n.toLowerCase() === trimmed.toLowerCase())
    if (existing && !confirm(`Vorlage „${existing}“ überschreiben?`)) return
    void run('SaveTemplate', trimmed, `„${trimmed}“ ist gespeichert.`)
  }

  const remove = (template: string) => {
    if (confirm(`Vorlage „${template}“ löschen?`)) void run('DeleteTemplate', template, `„${template}“ ist gelöscht.`)
  }

  return (
    <section className="border-rail space-y-3 rounded-xl border-2 p-4">
      <h2 className="text-xl font-bold">Vorlagen</h2>
      {names.length === 0 ? (
        <p className="text-muted">Stell unten Kategorien und Fragen zusammen und speichere sie hier für spätere Quizze.</p>
      ) : (
        <ul className="flex flex-wrap gap-2">
          {names.map((n) => (
            <li key={n} className="flex">
              <button className="btn rounded-r-none border-r-0" onClick={() => load(n)}>
                {n} laden
              </button>
              <button className="btn rounded-l-none px-3" aria-label={`Vorlage ${n} löschen`} onClick={() => remove(n)}>
                ✕
              </button>
            </li>
          ))}
        </ul>
      )}
      <form className="flex flex-wrap gap-2" onSubmit={save}>
        <input
          className="field min-w-48 flex-1 py-2"
          aria-label="Name der Vorlage"
          placeholder="Name der Vorlage"
          maxLength={40}
          value={name}
          onChange={(e) => setName(e.target.value)}
        />
        <button className="btn" disabled={!canSave || !name.trim()}>
          Auswahl speichern
        </button>
      </form>
      {status && (
        <p role="status" className="text-muted">
          {status}
        </p>
      )}
    </section>
  )
}
