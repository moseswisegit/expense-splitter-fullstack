import type { MemberDto } from '../api/types';
import type { MemberIndex } from '../lib/memberStyle';
import { formatCents } from '../lib/money';
import { MemberAvatar } from './MemberAvatar';
import { MoneyInput } from './MoneyInput';

export interface SplitBalance {
  /** Total déjà attribué, en centimes. */
  allocated: number;
  /** Ce qu'il reste à attribuer. Négatif si l'on a réparti trop. */
  remainder: number;
  /** Au moins une part est illisible. */
  hasInvalidShare: boolean;
}

interface CustomSplitEditorProps {
  members: MemberDto[];
  index: MemberIndex;
  shares: Record<string, string>;
  balance: SplitBalance;
  /** null tant que le montant total n'est pas un nombre exploitable. */
  amountCents: number | null;
  disabled: boolean;
  onChange: (memberId: string, value: string) => void;
  onDistributeEvenly: () => void;
}

export function CustomSplitEditor({
  members,
  index,
  shares,
  balance,
  amountCents,
  disabled,
  onChange,
  onDistributeEvenly,
}: CustomSplitEditorProps) {
  return (
    <div className="rounded-lg border border-border bg-surface-muted p-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <p className="text-sm font-medium text-ink">Part de chacun</p>
        <button
          type="button"
          onClick={onDistributeEvenly}
          disabled={disabled || amountCents === null || amountCents <= 0}
          className="btn-secondary px-2.5 py-1 text-xs"
        >
          Répartir également
        </button>
      </div>

      <ul className="mt-3 flex flex-col gap-2">
        {members.map((member) => (
          <li key={member.id} className="flex items-center gap-3">
            <MemberAvatar name={member.name} style={index.style(member.id)} size="sm" />
            <label htmlFor={`share-${member.id}`} className="min-w-0 flex-1 truncate text-sm text-ink">
              {member.name}
            </label>
            <div className="w-32 shrink-0">
              <MoneyInput
                id={`share-${member.id}`}
                value={shares[member.id] ?? ''}
                disabled={disabled}
                onChange={(value) => onChange(member.id, value)}
              />
            </div>
          </li>
        ))}
      </ul>

      <SplitSummary balance={balance} amountCents={amountCents} />
    </div>
  );
}

/**
 * Écart entre les parts et le montant. C'est la seule chose qui empêche
 * l'envoi, donc elle est affichée en permanence plutôt qu'au moment de
 * l'échec : corriger un écart de quelques centimes après un refus du serveur
 * demanderait de relire toutes les lignes.
 */
function SplitSummary({
  balance,
  amountCents,
}: {
  balance: SplitBalance;
  amountCents: number | null;
}) {
  if (balance.hasInvalidShare) {
    return (
      <p className="mt-3 border-t border-border pt-3 text-sm font-medium text-danger">
        Une des parts n&apos;est pas un montant valide.
      </p>
    );
  }

  if (amountCents === null || amountCents <= 0) {
    return (
      <p className="mt-3 border-t border-border pt-3 text-sm text-ink-muted">
        Entrez d&apos;abord le montant total de la dépense.
      </p>
    );
  }

  const { allocated, remainder } = balance;
  const settled = remainder === 0;

  return (
    <div className="mt-3 flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1 border-t border-border pt-3 text-sm">
      <span className="text-ink-muted">
        Réparti <span className="font-semibold tabular-nums text-ink">{formatCents(allocated)}</span>{' '}
        sur <span className="font-semibold tabular-nums text-ink">{formatCents(amountCents)}</span>
      </span>

      <span
        className={`inline-flex items-center gap-1.5 font-semibold tabular-nums ${
          settled ? 'text-credit' : 'text-debit'
        }`}
      >
        {/* Icône et libellé portent l'information autant que la couleur. */}
        {settled ? (
          <>
            <svg aria-hidden="true" viewBox="0 0 20 20" className="h-4 w-4 fill-current">
              <path d="M16.7 5.3a1 1 0 0 1 0 1.4l-7.5 7.5a1 1 0 0 1-1.4 0l-4-4a1 1 0 1 1 1.4-1.4l3.3 3.29 6.8-6.79a1 1 0 0 1 1.4 0Z" />
            </svg>
            Le compte est bon
          </>
        ) : remainder > 0 ? (
          `Il reste ${formatCents(remainder)} à répartir`
        ) : (
          `${formatCents(-remainder)} de trop`
        )}
      </span>
    </div>
  );
}
