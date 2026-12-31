import '@fontsource/alfa-slab-one/400.css'
import '@fontsource/barlow/400.css'
import '@fontsource/barlow/600.css'
import '@fontsource/barlow/700.css'
import '@fontsource/source-serif-4/400.css'
import '@fontsource/source-serif-4/700.css'
import './index.css'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { ErrorBoundary } from './components/ErrorBoundary'
import { HomePage } from './pages/HomePage'
import { MasterPage } from './pages/MasterPage'
import { QuizPage } from './pages/QuizPage'
import { ResultsPage } from './pages/ResultsPage'
import { ScreenPage } from './pages/ScreenPage'
import { TeamPage } from './pages/TeamPage'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <ErrorBoundary>
      <BrowserRouter>
        <Routes>
          <Route path="/" element={<HomePage />} />
          <Route path="/:code" element={<QuizPage />} />
          <Route path="/:code/quizmaster" element={<MasterPage />} />
          <Route path="/:code/team" element={<TeamPage />} />
          <Route path="/:code/leinwand" element={<ScreenPage />} />
          <Route path="/:code/ergebnis" element={<ResultsPage />} />
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </BrowserRouter>
    </ErrorBoundary>
  </StrictMode>,
)
