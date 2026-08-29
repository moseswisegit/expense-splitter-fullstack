import { useMemo } from 'react';
import type { ExpenseDto } from '../api/types';
import type { MemberIndex } from '../lib/memberStyle';
import { formatCents, parseMoney, sumCents } from '../lib/money';
import { EmptyState } from './EmptyState';
import { ErrorState } from './ErrorState';
import { ExpenseRow } from './ExpenseRow';
import { LoadingState } from './LoadingState';

interface ExpensesPanelProps {
  expenses: ExpenseDto[] | null;
  loading: boolean;
  error: string | null;
  index: MemberIndex;
  onRetry: () => void;
}

export function ExpensesPanel({ expenses, loading, error, index, onRetry }: ExpensesPanelProps) {
  // La plus récente en premier : c'est celle qu'on vient d'ajouter, donc celle
  // qu'on veut relire. Le contrat ne garantit aucun ordre.
  const sorted = useMemo(
    () => [...(expenses ?? [])].sort((a, b) => b.createdAt.localeCompare(a.createdAt)),
    [expenses],
  );

  const total = useMemo(
    () => sumCents(sorted.map((expense) => parseMoney(expense.amount) ?? 0)),
    [sorted],
  );

  return (
    <section className="card overflow-hidden">
      <div className="flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1 px-5 pb-4 pt-5 sm:px-6">
        <h2 className="card-heading">
          Dépenses <span className="font-normal text-ink-subtle">({sorted.length})</span>
        </h2>
        {sorted.length > 0 && (
          <p className="text-sm text-ink-muted">
            Total <span className="font-semibold tabular-nums text-ink">{formatCents(total)}</span>
          </p>
        )}
      </div>

      {loading && (
        <div className="px-5 pb-5 sm:px-6">
          <LoadingState label="Chargement des dépenses…" />
        </div>
      )}

      {!loading && error && (
        <div className="px-5 pb-5 sm:px-6">
          <ErrorState message={error} onRetry={onRetry} />
        </div>
      )}

      {!loading && !error && sorted.length === 0 && (
        <div className="px-5 pb-5 sm:px-6">
          <EmptyState
            title="Aucune dépense"
            description="Ajoutez une première dépense pour voir apparaître les soldes du groupe."
          />
        </div>
      )}

      {!loading && !error && sorted.length > 0 && (
        <ul className="divide-y divide-border border-t border-border">
          {sorted.map((expense) => (
            <ExpenseRow key={expense.id} expense={expense} index={index} />
          ))}
        </ul>
      )}
    </section>
  );
}
