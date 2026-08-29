import { useState, type FormEvent } from 'react';
import { addMember, ApiError } from '../api/expenseApi';
import type { MemberDto } from '../api/types';
import { Spinner } from './Spinner';

interface AddMemberFormProps {
  groupId: string;
  existingNames: string[];
  onAdded: (member: MemberDto) => void;
}

export function AddMemberForm({ groupId, existingNames, onAdded }: AddMemberFormProps) {
  const [name, setName] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const trimmed = name.trim();
  const isDuplicate = existingNames.some(
    (existing) => existing.toLowerCase() === trimmed.toLowerCase(),
  );

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    if (!trimmed || isDuplicate || submitting) return;

    setSubmitting(true);
    setError(null);

    try {
      onAdded(await addMember(groupId, { name: trimmed }));
      setName('');
    } catch (cause) {
      setError(
        cause instanceof ApiError
          ? (cause.fieldError('name') ?? cause.message)
          : 'Impossible d’ajouter ce membre. Réessayez.',
      );
    } finally {
      setSubmitting(false);
    }
  }

  const message = isDuplicate ? `« ${trimmed} » est déjà membre du groupe.` : error;

  return (
    <form onSubmit={handleSubmit} className="mt-5 border-t border-border pt-4" noValidate>
      <label htmlFor="new-member" className="field-label">
        Ajouter un membre
      </label>

      <div className="flex gap-2">
        <input
          id="new-member"
          type="text"
          value={name}
          disabled={submitting}
          onChange={(event) => setName(event.target.value)}
          placeholder="Prénom"
          aria-invalid={message ? true : undefined}
          aria-describedby={message ? 'new-member-error' : undefined}
          className="field-input"
        />
        <button
          type="submit"
          disabled={submitting || !trimmed || isDuplicate}
          className="btn-primary shrink-0"
        >
          {submitting && <Spinner className="h-4 w-4 text-current" />}
          {submitting ? 'Ajout…' : 'Ajouter'}
        </button>
      </div>

      {message && (
        <p id="new-member-error" className="field-error" role="alert">
          {message}
        </p>
      )}
    </form>
  );
}
