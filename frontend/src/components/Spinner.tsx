interface SpinnerProps {
  className?: string;
}

/**
 * Purement décoratif : le texte d'attente est porté par le composant appelant,
 * qui sait ce qui est en train de charger.
 */
export function Spinner({ className = 'h-5 w-5' }: SpinnerProps) {
  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 24 24"
      fill="none"
      className={`animate-spin text-brand ${className}`}
    >
      <circle cx="12" cy="12" r="10" stroke="currentColor" strokeOpacity="0.2" strokeWidth="3" />
      <path
        d="M22 12a10 10 0 0 0-10-10"
        stroke="currentColor"
        strokeWidth="3"
        strokeLinecap="round"
      />
    </svg>
  );
}
