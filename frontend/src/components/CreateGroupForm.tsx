import { useState, type FormEvent } from 'react';
import { ApiError, createGroup } from '../api/expenseApi';
import type { GroupDto } from '../api/types';
import { MemberNamesField } from './MemberNamesField';
import { Spinner } from './Spinner';

interface CreateGroupFormProps {
  onCreated: (group: GroupDto) => void;
}

export function CreateGroupForm({ onCreated }: CreateGroupFormProps) {
  const [name, setName] = useState('');
  const [memberNames, setMemberNames] = useState<string[]>([]);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);

  const trimmedName = name.trim();

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    if (!trimmedName || submitting) return;

    setSubmitting(true);
    setError(null);

    try {
      const group = await createGroup({ name: trimmedName, memberNames });
      onCreated(group);
    } catch (cause) {
      setError(
        cause instanceof ApiError
          ? cause
          : new ApiError('Impossible de créer le groupe. Réessayez.', 0),
      );
    } finally {
      // Le formulaire n'est pas réinitialisé ici : en cas d'échec la saisie
      // doit survivre, et en cas de succès l'appelant quitte l'écran.
      setSubmitting(false);
    }
  }

  const nameError = error?.fieldError('name');

  return (
    <form onSubmit={handleSubmit} className="card p-5 sm:p-6" noValidate>
      <h2 className="card-heading">Nouveau groupe</h2>

      <div className="mt-4 flex flex-col gap-4">
        <div>
          <label htmlFor="group-name" className="field-label">
            Nom du groupe
          </label>
          <input
            id="group-name"
            type="text"
            value={name}
            disabled={submitting}
            onChange={(event) => setName(event.target.value)}
            placeholder="Chalet du Mont-Tremblant"
            aria-invalid={nameError ? true : undefined}
            aria-describedby={nameError ? 'group-name-error' : undefined}
            className="field-input"
          />
          {nameError && (
            <p id="group-name-error" className="field-error">
              {nameError}
            </p>
          )}
        </div>

        <MemberNamesField names={memberNames} disabled={submitting} onChange={setMemberNames} />
      </div>

      {/* Erreur non rattachée à un champ : réseau, 500, ou champ inconnu. */}
      {error && !nameError && (
        <p role="alert" className="field-error mt-4">
          {error.message}
        </p>
      )}

      <div className="mt-5 flex justify-end">
        <button type="submit" disabled={submitting || !trimmedName} className="btn-primary">
          {submitting && <Spinner className="h-4 w-4 text-current" />}
          {submitting ? 'Création…' : 'Créer le groupe'}
        </button>
      </div>
    </form>
  );
}
