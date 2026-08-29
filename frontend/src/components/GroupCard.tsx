import { Link } from 'react-router-dom';
import type { GroupSummaryDto } from '../api/types';
import { formatDate } from '../lib/date';

export function GroupCard({ group }: { group: GroupSummaryDto }) {
  return (
    <Link
      to={`/groups/${group.id}`}
      className="card group flex items-center gap-4 px-4 py-4 transition-shadow hover:shadow-raised focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand/40"
    >
      <div className="min-w-0 flex-1">
        <p className="truncate font-semibold text-ink">{group.name}</p>
        <p className="mt-0.5 text-sm text-ink-muted">
          {group.memberCount} {group.memberCount > 1 ? 'membres' : 'membre'}
          <span aria-hidden="true" className="px-1.5 text-ink-subtle">
            ·
          </span>
          créé le {formatDate(group.createdAt)}
        </p>
      </div>

      <svg
        aria-hidden="true"
        viewBox="0 0 20 20"
        className="h-5 w-5 shrink-0 fill-ink-subtle transition-colors group-hover:fill-brand"
      >
        <path d="M7.3 4.3a1 1 0 0 1 1.4 0l5 5a1 1 0 0 1 0 1.4l-5 5a1 1 0 1 1-1.4-1.4L11.6 10 7.3 5.7a1 1 0 0 1 0-1.4Z" />
      </svg>
    </Link>
  );
}
