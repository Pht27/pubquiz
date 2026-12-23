import { useParams } from 'react-router-dom'

/** The quiz code from the address, tolerating lower case. */
export const useQuizCode = () => useParams<{ code: string }>().code!.toUpperCase()
