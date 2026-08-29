import type { SettlementDto } from '../api/types';
import type { MemberIndex } from '../lib/memberStyle';
import { formatMoney } from '../lib/money';
import { EmptyState } from './EmptyState';
import { ErrorState } from './ErrorState';
import { LoadingState } from './LoadingState';
import { MemberAvatar } from './MemberAvatar';

interface SettlementsPanelProps {
  settlements: SettlementDto[] | null;
  loading: boolean;
  error: string | null;
  index: MemberIndex;
  onRetry: () => void;
}

export function SettlementsPanel({
  settlements,
  loading,
  error,
  index,
  onRetry,
}: SettlementsPanelProps) {
  const rows = settlements ?? [];

  return (
    <section className="card p-5 sm:p-6">
      <div className="flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1">
        <h2 className="card-heading">Règlements</h2>
        {!loading && !error && rows.length > 0 && (
          <p className="text-sm text-ink-muted">
            {rows.length} {rows.length > 1 ? 'virements suffisent' : 'virement suffit'} à tout
            équilibrer
          </p>
        )}
      </div>

      <div className="mt-4">
        {loading && <LoadingState label="Calcul des règlements…" />}

        {!loading && error && <ErrorState message={error} onRetry={onRetry} />}

        {!loading && !error && rows.length === 0 && (
          <EmptyState
            title="Tout est équilibré"
            description="Personne ne doit rien à personne pour l'instant."
            icon={
              <svg viewBox="0 0 20 20" className="h-7 w-7 fill-credit">
                <path d="M10 1.5a8.5 8.5 0 1 0 0 17 8.5 8.5 0 0 0 0-17Zm4.2 6.2-5 5.5a1 1 0 0 1-1.45.05L5.4 11a1 1 0 1 1 1.4-1.42l1.6 1.6 4.32-4.75a1 1 0 1 1 1.48 1.34Z" />
              </svg>
            }
          />
        )}

        {!loading && !error && rows.length > 0 && (
          <ul className="flex flex-col gap-2">
            {rows.map((settlement) => (
              <SettlementRow
                key={`${settlement.fromMemberId}-${settlement.toMemberId}`}
                settlement={settlement}
                index={index}
              />
            ))}
          </ul>
        )}
      </div>
    </section>
  );
}

/**
 * « X doit payer Y à Z », monté en pièces visuelles pour être parcouru d'un
 * regard : avatars colorés, flèche de sens, montant aligné à droite.
 *
 * La phrase complète est doublée en sr-only et la composition visuelle est
 * masquée aux lecteurs d'écran : lue pièce par pièce, elle donnerait
 * « Koffi flèche Amélie Tremblay 224,39 $ », où le sens du paiement se
 * devine mais ne se lit pas.
 */
function SettlementRow({
  settlement,
  index,
}: {
  settlement: SettlementDto;
  index: MemberIndex;
}) {
  return (
    <li className="rounded-lg border border-border bg-surface-muted px-3 py-2.5">
      <span className="sr-only">
        {settlement.fromMemberName} doit payer {formatMoney(settlement.amount)} à{' '}
        {settlement.toMemberName}.
      </span>

      <div aria-hidden="true" className="flex flex-wrap items-center gap-x-3 gap-y-2">
        {/* La flèche est solidaire du payeur : isolée, elle se retrouvait
            seule sur sa ligne dès que les noms passaient à la ligne. */}
        <span className="flex min-w-0 items-center gap-2">
          <MemberAvatar
            name={settlement.fromMemberName}
            style={index.style(settlement.fromMemberId)}
            size="sm"
          />
          <span className="truncate text-sm font-medium text-ink">{settlement.fromMemberName}</span>
          <svg viewBox="0 0 24 20" className="h-4 w-5 shrink-0 fill-ink-subtle">
            <path d="M14.3 3.3a1 1 0 0 1 1.4 0l5 5a1 1 0 0 1 0 1.4l-5 5a1 1 0 0 1-1.4-1.4L17.6 11H4a1 1 0 1 1 0-2h13.6l-3.3-3.3a1 1 0 0 1 0-1.4Z" />
          </svg>
        </span>

        <span className="flex min-w-0 items-center gap-2">
          <MemberAvatar
            name={settlement.toMemberName}
            style={index.style(settlement.toMemberId)}
            size="sm"
          />
          <span className="truncate text-sm font-medium text-ink">{settlement.toMemberName}</span>
        </span>

        <span className="ml-auto shrink-0 font-semibold tabular-nums text-ink">
          {formatMoney(settlement.amount)}
        </span>
      </div>
    </li>
  );
}
