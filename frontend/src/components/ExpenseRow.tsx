import type { ExpenseDto } from '../api/types';
import { formatDate } from '../lib/date';
import type { MemberIndex } from '../lib/memberStyle';
import { formatMoney } from '../lib/money';
import { MemberAvatar } from './MemberAvatar';

interface ExpenseRowProps {
  expense: ExpenseDto;
  index: MemberIndex;
}

export function ExpenseRow({ expense, index }: ExpenseRowProps) {
  const payerName = index.name(expense.paidByMemberId);

  return (
    <li className="px-5 py-4 sm:px-6">
      {/* En petite largeur, le montant passe sous la description plutôt que de
          la comprimer : à 320 px, lui laisser sa place coupait « Remplacement »
          en plein milieu du mot. */}
      <div className="flex flex-wrap items-start gap-x-3 gap-y-1">
        <MemberAvatar name={payerName} style={index.style(expense.paidByMemberId)} />

        <div className="min-w-0 flex-1 basis-40">
          <p className="break-words font-medium text-ink">{expense.description}</p>
          <p className="mt-0.5 text-sm text-ink-muted">
            Payé par {payerName}
            <span aria-hidden="true" className="px-1.5 text-ink-subtle">
              ·
            </span>
            {formatDate(expense.createdAt)}
          </p>
        </div>

        <p className="ml-auto shrink-0 pt-0.5 font-semibold tabular-nums text-ink">
          {formatMoney(expense.amount)}
        </p>
      </div>

      {/* La répartition est repliée : elle n'intéresse qu'en cas de doute sur
          une dépense précise, et dépliée par défaut elle noierait la liste. */}
      {expense.splits.length > 0 && (
        <details className="group mt-2 pl-12">
          {/* -my-1.5 py-1.5 : la zone cliquable atteint 32 px de haut sans
              décaler la mise en page. Le texte seul n'en faisait que 20, sous
              le minimum de 24 px recommandé pour une cible tactile. */}
          <summary className="-my-1.5 inline-flex cursor-pointer list-none items-center gap-1 rounded py-1.5 text-sm text-ink-muted transition-colors hover:text-brand focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand/40">
            <svg
              aria-hidden="true"
              viewBox="0 0 20 20"
              className="h-4 w-4 fill-current transition-transform group-open:rotate-90"
            >
              <path d="M7.3 4.3a1 1 0 0 1 1.4 0l5 5a1 1 0 0 1 0 1.4l-5 5a1 1 0 1 1-1.4-1.4L11.6 10 7.3 5.7a1 1 0 0 1 0-1.4Z" />
            </svg>
            Répartition entre {expense.splits.length}{' '}
            {expense.splits.length > 1 ? 'membres' : 'membre'}
          </summary>

          <ul className="mt-2 flex flex-col gap-1.5">
            {expense.splits.map((split) => (
              <li key={split.memberId} className="flex items-center gap-2 text-sm">
                <span
                  aria-hidden="true"
                  className={`h-2 w-2 shrink-0 rounded-full ${index.style(split.memberId).dot}`}
                />
                <span className="min-w-0 flex-1 truncate text-ink-muted">
                  {index.name(split.memberId)}
                </span>
                <span className="shrink-0 tabular-nums text-ink">{formatMoney(split.share)}</span>
              </li>
            ))}
          </ul>
        </details>
      )}
    </li>
  );
}
