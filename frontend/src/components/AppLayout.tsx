import { Link, Outlet } from 'react-router-dom';

/**
 * Coquille commune à toutes les pages.
 *
 * L'en-tête est le point de rupture classique en petite largeur : la marque
 * peut y pousser le reste hors de l'écran. Elle est donc dans un conteneur
 * `min-w-0` avec un titre tronquable, ce qui la fait rétrécir au lieu de
 * déborder, et le lien d'action garde sa largeur via `shrink-0`.
 */
export function AppLayout() {
  return (
    <div className="flex min-h-screen flex-col">
      <header className="border-b border-border bg-surface">
        <div className="mx-auto flex w-full max-w-5xl items-center gap-3 px-4 py-3 sm:px-6">
          <Link
            to="/"
            className="flex min-w-0 items-center gap-2.5 rounded-lg focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand/40 focus-visible:ring-offset-2 focus-visible:ring-offset-surface"
          >
            <span
              aria-hidden="true"
              className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-brand text-sm font-bold text-white"
            >
              ÷
            </span>
            <span className="truncate text-base font-semibold tracking-tight text-ink">
              Répartiteur de dépenses
            </span>
          </Link>

          <Link
            to="/"
            className="btn-secondary ml-auto shrink-0 px-3 py-1.5 text-xs sm:text-sm"
          >
            Mes groupes
          </Link>
        </div>
      </header>

      <main className="mx-auto w-full max-w-5xl flex-1 px-4 py-8 sm:px-6 sm:py-10">
        <Outlet />
      </main>
    </div>
  );
}
