// Chosen options and items travel as "2,5"; see backend/Pubquiz.Api/Scoring.cs
export const parseIndexes = (value: string) => (value ? value.split(',').map(Number) : [])
export const joinIndexes = (indexes: number[]) => [...indexes].sort((a, b) => a - b).join(',')
