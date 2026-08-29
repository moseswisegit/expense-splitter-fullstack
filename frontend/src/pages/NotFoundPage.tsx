import { Link } from 'react-router-dom';

export function NotFoundPage() {
  return (
    <div className="card px-6 py-14 text-center">
      <p className="text-sm font-semibold uppercase tracking-wide text-ink-subtle">Erreur 404</p>
      <h1 className="mt-2 text-xl font-semibold text-ink">Cette page n&apos;existe pas</h1>
      <p className="mx-auto mt-1 max-w-sm text-sm text-ink-muted">
        Le lien est peut-être périmé, ou le groupe a été supprimé.
      </p>
      <Link to="/" className="btn-primary mt-6">
        Retour à mes groupes
      </Link>
    </div>
  );
}
