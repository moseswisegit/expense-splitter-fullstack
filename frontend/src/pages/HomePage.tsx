import { useCallback } from 'react';
import { useNavigate } from 'react-router-dom';
import { fetchGroups } from '../api/expenseApi';
import { CreateGroupForm } from '../components/CreateGroupForm';
import { EmptyState } from '../components/EmptyState';
import { ErrorState } from '../components/ErrorState';
import { GroupCard } from '../components/GroupCard';
import { LoadingState } from '../components/LoadingState';
import { useAsyncData } from '../hooks/useAsyncData';

export function HomePage() {
  const navigate = useNavigate();
  const load = useCallback(() => fetchGroups(), []);
  const { data: groups, loading, error, refetch } = useAsyncData(
    load,
    'Impossible de charger vos groupes.',
  );

  return (
    <div>
      <header>
        <h1 className="text-2xl font-bold tracking-tight text-ink">Mes groupes</h1>
        <p className="mt-1 text-sm text-ink-muted">
          Créez un groupe, ajoutez-y des dépenses, et voyez qui doit quoi à qui.
        </p>
      </header>

      <section className="mt-6">
        {/* Créer un groupe mène toujours à y ajouter une dépense : on ouvre
            directement le groupe plutôt que de revenir à la liste. */}
        <CreateGroupForm onCreated={(group) => navigate(`/groups/${group.id}`)} />
      </section>

      <section className="mt-8">
        <h2 className="card-heading mb-3">Groupes existants</h2>

        {loading && <LoadingState label="Chargement de vos groupes…" />}

        {!loading && error && <ErrorState message={error} onRetry={refetch} />}

        {!loading && !error && groups?.length === 0 && (
          <EmptyState
            title="Aucun groupe pour l'instant"
            description="Créez un premier groupe pour commencer à y répartir des dépenses."
          />
        )}

        {!loading && !error && groups && groups.length > 0 && (
          <ul className="flex flex-col gap-3">
            {groups.map((group) => (
              <li key={group.id}>
                <GroupCard group={group} />
              </li>
            ))}
          </ul>
        )}
      </section>
    </div>
  );
}
