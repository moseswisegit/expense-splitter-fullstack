import type { MemberDto } from '../api/types';
import type { MemberIndex } from '../lib/memberStyle';
import { MemberAvatar } from './MemberAvatar';

interface MembersPanelProps {
  members: MemberDto[];
  index: MemberIndex;
}

export function MembersPanel({ members, index }: MembersPanelProps) {
  return (
    <section className="card p-5 sm:p-6">
      <h2 className="card-heading">
        Membres <span className="font-normal text-ink-subtle">({members.length})</span>
      </h2>

      {members.length === 0 ? (
        <p className="mt-3 text-sm text-ink-muted">
          Ce groupe n&apos;a encore aucun membre. Ajoutez-en un pour pouvoir répartir une dépense.
        </p>
      ) : (
        <ul className="mt-4 flex flex-wrap gap-x-5 gap-y-3">
          {members.map((member) => (
            <li key={member.id} className="flex min-w-0 items-center gap-2.5">
              <MemberAvatar name={member.name} style={index.style(member.id)} />
              <span className="truncate text-sm font-medium text-ink">{member.name}</span>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
