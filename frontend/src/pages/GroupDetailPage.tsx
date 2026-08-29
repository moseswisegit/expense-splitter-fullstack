import { useParams } from 'react-router-dom';

export function GroupDetailPage() {
  const { id } = useParams<{ id: string }>();

  return (
    <div>
      <h1 className="text-2xl font-bold tracking-tight text-ink">Groupe</h1>
      <p className="mt-1 text-sm text-ink-muted">Identifiant : {id}</p>
    </div>
  );
}
