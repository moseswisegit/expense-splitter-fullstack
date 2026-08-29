import { Spinner } from './Spinner';

interface LoadingStateProps {
  label: string;
}

/**
 * `role="status"` fait annoncer le libellé par les lecteurs d'écran quand il
 * apparaît : sans lui, l'attente n'existe que visuellement.
 */
export function LoadingState({ label }: LoadingStateProps) {
  return (
    <div
      role="status"
      className="flex items-center justify-center gap-3 rounded-xl border border-dashed border-border py-12 text-sm text-ink-muted"
    >
      <Spinner />
      {label}
    </div>
  );
}
