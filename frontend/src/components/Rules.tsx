export function Rules({ rules, className }: { rules: string[]; className: string }) {
  return (
    <ul className={`list-disc ${className}`}>
      {rules.map((rule) => (
        <li key={rule}>{rule}</li>
      ))}
    </ul>
  )
}
