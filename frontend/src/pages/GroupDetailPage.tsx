import { useCallback, useMemo } from 'react';
import { Link, useParams } from 'react-router-dom';
import { fetchBalances, fetchExpenses, fetchGroup, fetchSettlements } from '../api/expenseApi';
import { BalancesPanel } from '../components/BalancesPanel';
import { ErrorState } from '../components/ErrorState';
import { ExpenseForm } from '../components/ExpenseForm';
import { ExpensesPanel } from '../components/ExpensesPanel';
import { LoadingState } from '../components/LoadingState';
import { MembersPanel } from '../components/MembersPanel';
import { SettlementsPanel } from '../components/SettlementsPanel';
import { useAsyncData } from '../hooks/useAsyncData';
import { formatDate } from '../lib/date';
import { indexMembers } from '../lib/memberStyle';
import { NotFoundPage } from './NotFoundPage';

export function GroupDetailPage() {
  const { id = '' } = useParams<{ id: string }>();

  const loadGroup = useCallback(() => fetchGroup(id), [id]);
  const { data: group, loading, error, errorStatus, refetch, setData } = useAsyncData(
    loadGroup,
    'Impossible de charger ce groupe.',
  );

  const loadExpenses = useCallback(() => fetchExpenses(id), [id]);
  const expenses = useAsyncData(loadExpenses, 'Impossible de charger les dépenses.');

  const loadBalances = useCallback(() => fetchBalances(id), [id]);
  const balances = useAsyncData(loadBalances, 'Impossible de calculer les soldes.');

  const loadSettlements = useCallback(() => fetchSettlements(id), [id]);
  const settlements = useAsyncData(loadSettlements, 'Impossible de calculer les règlements.');

  const members = group?.members ?? [];
  const index = useMemo(() => indexMembers(members), [members]);

  if (loading) {
    return <LoadingState label="Chargement du groupe…" />;
  }

  // Réessayer ne fera pas apparaître un groupe qui n'existe pas : on renvoie
  // vers l'accueil plutôt que de proposer une action sans effet.
  //
  // Les sous-ressources répondent 404 — et non 200 avec une liste vide —
  // quand le groupe n'existe pas. Un 404 sur l'une d'elles signifie donc la
  // même chose que sur le groupe lui-même, y compris si le groupe disparaît
  // entre les quatre requêtes, qui partent en parallèle. Les traiter comme
  // des pannes de section afficherait trois bandeaux d'erreur sur la page
  // d'un groupe qui n'existe plus.
  const groupIsGone = [errorStatus, expenses.errorStatus, balances.errorStatus, settlements.errorStatus].includes(404);

  if (groupIsGone) {
    return <NotFoundPage />;
  }

  if (error || !group) {
    return <ErrorState message={error ?? 'Groupe introuvable.'} onRetry={refetch} />;
  }

  return (
    <div>
      <header>
        {/* Marges négatives compensant le rembourrage : la cible tactile fait
            32 px de haut alors que le lien reste visuellement aligné. */}
        <Link
          to="/"
          className="-mx-1.5 -my-1.5 inline-flex items-center gap-1 rounded px-1.5 py-1.5 text-sm font-medium text-ink-muted transition-colors hover:text-brand focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand/40"
        >
          <svg aria-hidden="true" viewBox="0 0 20 20" className="h-4 w-4 fill-current">
            <path d="M12.7 4.3a1 1 0 0 1 0 1.4L8.4 10l4.3 4.3a1 1 0 0 1-1.4 1.4l-5-5a1 1 0 0 1 0-1.4l5-5a1 1 0 0 1 1.4 0Z" />
          </svg>
          Mes groupes
        </Link>

        <h1 className="mt-2 break-words text-2xl font-bold tracking-tight text-ink">{group.name}</h1>
        <p className="mt-1 text-sm text-ink-muted">Créé le {formatDate(group.createdAt)}</p>
      </header>

      <div className="mt-6 flex flex-col gap-6">
        <MembersPanel
          groupId={group.id}
          members={group.members}
          index={index}
          // Le membre créé est ajouté localement plutôt que par un rechargement
          // du groupe : la réponse 201 contient déjà tout ce qui manque.
          onMemberAdded={(member) => setData({ ...group, members: [...group.members, member] })}
        />

        <ExpenseForm
          groupId={group.id}
          members={group.members}
          index={index}
          onCreated={(expense) => {
            // La dépense créée est insérée localement à partir du 201, qui
            // contient déjà ses parts calculées par le backend.
            expenses.setData([...(expenses.data ?? []), expense]);
            // Soldes et règlements, eux, sont recalculés par le serveur : les
            // recalculer ici ferait diverger l'affichage de la source de
            // vérité, et diverger silencieusement.
            balances.refetch();
            settlements.refetch();
          }}
        />

        <ExpensesPanel
          expenses={expenses.data}
          loading={expenses.loading}
          error={expenses.error}
          index={index}
          onRetry={expenses.refetch}
        />

        <BalancesPanel
          balances={balances.data}
          loading={balances.loading}
          error={balances.error}
          index={index}
          onRetry={balances.refetch}
        />

        <SettlementsPanel
          settlements={settlements.data}
          loading={settlements.loading}
          error={settlements.error}
          index={index}
          onRetry={settlements.refetch}
        />
      </div>
    </div>
  );
}
