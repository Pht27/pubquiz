import type { QuizSummary } from './types'

async function request<T>(method: 'GET' | 'POST', path: string): Promise<T> {
  const response = await fetch(`/api/${path}`, { method })
  if (!response.ok) throw new Error(`HTTP ${response.status}`)
  return response.json()
}

export const listQuizzes = () => request<QuizSummary[]>('GET', 'quizzes')
export const createQuiz = () => request<{ code: string }>('POST', 'quizzes')
/** Names of the saved templates. */
export const listTemplates = () => request<string[]>('GET', 'templates')
