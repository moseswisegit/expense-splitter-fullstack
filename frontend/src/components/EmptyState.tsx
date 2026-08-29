import type { ReactNode } from 'react';

interface EmptyStateProps {
  title: string;
  description: string;
  /** Icône décorative, si l'écran en a une qui parle mieux que du texte. */
  icon?: ReactNode;
}

export function EmptyState({ title, description, icon }: EmptyStateProps) {
  return (
    <div className="flex flex-col items-center gap-1 rounded-xl border border-dashed border-border px-6 py-12 text-center">
      {icon && <div className="mb-2 text-ink-subtle">{icon}</div>}
      <p className="text-base font-semibold text-ink">{title}</p>
      <p className="max-w-sm text-sm text-ink-muted">{description}</p>
    </div>
  );
}
