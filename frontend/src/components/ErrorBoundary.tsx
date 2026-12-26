import { Component, type ReactNode } from 'react'

/**
 * Keeps an error while rendering from blanking the whole page.
 * With `key={view.step}` it tries again as soon as the quiz moves on.
 */
export class ErrorBoundary extends Component<{ children: ReactNode }, { failed: boolean }> {
  state = { failed: false }

  static getDerivedStateFromError() {
    return { failed: true }
  }

  render() {
    if (!this.state.failed) return this.props.children
    return (
      <section role="alert" className="grid flex-1 place-content-center gap-4 p-6 text-center text-xl">
        <p>Hier ist etwas schiefgegangen.</p>
        <button className="btn-primary" onClick={() => location.reload()}>
          Neu laden
        </button>
      </section>
    )
  }
}
