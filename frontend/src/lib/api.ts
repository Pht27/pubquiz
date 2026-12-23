import type { QuizSummary } from './types'

async function request<T>(method: 'GET' | 'POST'): Promise<T> {
  const response = await fetch('/api/quizzes', { method })
  if (!response.ok) throw new Error(`HTTP ${response.status}`)
  return response.json()
}

export const listQuizzes = () => request<QuizSummary[]>('GET')
export const createQuiz = () => request<{ code: string }>('POST')
