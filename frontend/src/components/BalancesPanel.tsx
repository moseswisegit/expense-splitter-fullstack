import { useMemo } from 'react';
import type { BalanceDto } from '../api/types';
import type { MemberIndex } from '../lib/memberStyle';
import { formatCents, parseMoney } from '../lib/money';
import { EmptyState } from './EmptyState';
import { ErrorState } from './ErrorState';
import { LoadingState } from './LoadingState';
import { MemberAvatar } from './MemberAvatar';

interface BalancesPanelProps {
  balances: BalanceDto[] | null;
  loading: boolean;
  error: string | null;
  index: MemberIndex;
  onRetry: () => void;
}

export function BalancesPanel({ balances, loading, error, index, onRetry }: BalancesPanelProps) {
  // Du plus gros créancier au plus gros débiteur : la lecture donne d'emblée
  // qui a avancé de l'argent et qui en doit.
  const sorted = useMemo(
    () =>
      [...(balances ?? [])]
        .map((balance) => ({ balance, cents: parseMoney(balance.netBalance) ?? 0 }))
        .sort((a, b) => b.cents - a.cents),
    [balances],
  );

  return (
    <section className="card p-5 sm:p-6">
      <h2 className="card-heading">Soldes</h2>

      <div className="mt-4">
        {loading && <LoadingState label="Calcul des soldes…" />}

        {!loading && error && <ErrorState message={error} onRetry={onRetry} />}

        {!loading && !error && sorted.length === 0 && (
          <EmptyState
            title="Aucun solde"
            description="Les soldes apparaîtront dès qu'une dépense sera enregistrée."
          />
        )}

        {!loading && !error && sorted.length > 0 && (
          <ul className="flex flex-col gap-1">
            {sorted.map(({ balance, cents }) => (
              <BalanceRow key={balance.memberId} balance={balance} cents={cents} index={index} />
            ))}
          </ul>
        )}
      </div>
    </section>
  );
}

/**
 * Le signe du solde est porté par quatre signaux redondants : la phrase
 * (« Le groupe lui doit »), le signe + ou −, la flèche, et la couleur. La
 * couleur seule exclurait les daltoniens, et c'est l'information centrale de
 * l'écran.
 */
function BalanceRow({
  balance,
  cents,
  index,
}: {
  balance: BalanceDto;
  cents: number;
  index: MemberIndex;
}) {
  const settled = cents === 0;
  const creditor = cents > 0;

  const tone = settled ? 'text-ink-muted' : creditor ? 'text-credit' : 'text-debit';
  const caption = settled
    ? 'Est à jour'
    : creditor
      ? 'Le groupe lui doit'
      : 'Doit au groupe';

  // En petite largeur, le montant signé passe sous le nom plutôt que de le
  // comprimer : le laisser sur la même ligne réduisait la colonne du nom à une
  // soixantaine de pixels, où « Marie-Ève Beaulieu-Deschamps » se coupait au
  // milieu des mots.
  return (
    <li className="flex flex-wrap items-center gap-x-3 gap-y-1 rounded-lg py-2">
      <MemberAvatar name={balance.memberName} style={index.style(balance.memberId)} />

      <div className="min-w-0 flex-1 basis-40">
        <p className="break-words font-medium text-ink">{balance.memberName}</p>
        <p className={`text-xs ${tone}`}>{caption}</p>
      </div>

      <p
        className={`ml-auto flex shrink-0 items-center gap-1.5 font-semibold tabular-nums ${tone}`}
      >
        {!settled && (
          <svg
            aria-hidden="true"
            viewBox="0 0 20 20"
            className={`h-4 w-4 fill-current ${creditor ? '' : 'rotate-180'}`}
          >
            <path d="M10 3.6a1 1 0 0 1 .7.3l5 5a1 1 0 0 1-1.4 1.4L11 7v9.4a1 1 0 1 1-2 0V7l-3.3 3.3a1 1 0 0 1-1.4-1.4l5-5a1 1 0 0 1 .7-.3Z" />
          </svg>
        )}
        {/* Le signe est écrit explicitement : « +686,28 $ » et « −686,28 $ »
            se distinguent sans avoir à percevoir la couleur ni la flèche. */}
        {settled ? formatCents(0) : `${creditor ? '+' : '−'}${formatCents(Math.abs(cents))}`}
      </p>
    </li>
  );
}
