import { useRef, useState, type KeyboardEvent } from 'react';

interface MemberNamesFieldProps {
  names: string[];
  disabled: boolean;
  onChange: (names: string[]) => void;
}

/**
 * Saisie d'une liste de prénoms.
 *
 * Chaque nom validé devient une puce retirable, plutôt qu'une pile de champs
 * texte vides : on ajoute des membres jusqu'à ce que le groupe soit complet,
 * sans savoir d'avance combien il y en aura, et la liste déjà saisie reste
 * lisible d'un coup d'œil.
 */
export function MemberNamesField({ names, disabled, onChange }: MemberNamesFieldProps) {
  const [draft, setDraft] = useState('');
  const inputRef = useRef<HTMLInputElement>(null);

  const trimmed = draft.trim();
  // Comparaison insensible à la casse : « Marie » et « marie » désignent la
  // même personne, et deux puces identiques rendraient les soldes illisibles.
  const isDuplicate = names.some((name) => name.toLowerCase() === trimmed.toLowerCase());

  function commit() {
    if (!trimmed || isDuplicate) return;
    onChange([...names, trimmed]);
    setDraft('');
    inputRef.current?.focus();
  }

  function handleKeyDown(event: KeyboardEvent<HTMLInputElement>) {
    // Entrée ajoute un membre au lieu de soumettre le formulaire : c'est le
    // geste attendu quand on enchaîne plusieurs noms.
    if (event.key === 'Enter') {
      event.preventDefault();
      commit();
      return;
    }

    // Retour arrière sur un champ vide retire la dernière puce.
    if (event.key === 'Backspace' && draft === '' && names.length > 0) {
      onChange(names.slice(0, -1));
    }
  }

  return (
    <div>
      <label htmlFor="member-name" className="field-label">
        Membres
      </label>

      <div className="flex gap-2">
        <input
          id="member-name"
          ref={inputRef}
          type="text"
          value={draft}
          disabled={disabled}
          onChange={(event) => setDraft(event.target.value)}
          onKeyDown={handleKeyDown}
          placeholder="Prénom, puis Entrée"
          aria-describedby="member-name-help"
          className="field-input"
        />
        <button
          type="button"
          onClick={commit}
          disabled={disabled || !trimmed || isDuplicate}
          className="btn-secondary shrink-0"
        >
          Ajouter
        </button>
      </div>

      <p id="member-name-help" className="mt-1.5 text-xs text-ink-muted">
        {isDuplicate ? `« ${trimmed} » est déjà dans la liste.` : 'Vous pourrez en ajouter plus tard.'}
      </p>

      {names.length > 0 && (
        <ul className="mt-3 flex flex-wrap gap-2">
          {names.map((name) => (
            <li key={name}>
              <span className="inline-flex max-w-full items-center gap-1.5 rounded-full border border-border bg-surface-muted py-1 pl-3 pr-1.5 text-sm text-ink">
                <span className="truncate">{name}</span>
                <button
                  type="button"
                  onClick={() => onChange(names.filter((candidate) => candidate !== name))}
                  disabled={disabled}
                  aria-label={`Retirer ${name}`}
                  className="flex h-5 w-5 shrink-0 items-center justify-center rounded-full text-ink-subtle transition-colors hover:bg-border hover:text-ink disabled:cursor-not-allowed"
                >
                  <svg aria-hidden="true" viewBox="0 0 20 20" className="h-3.5 w-3.5 fill-current">
                    <path d="M5.3 5.3a1 1 0 0 1 1.4 0L10 8.6l3.3-3.3a1 1 0 1 1 1.4 1.4L11.4 10l3.3 3.3a1 1 0 0 1-1.4 1.4L10 11.4l-3.3 3.3a1 1 0 0 1-1.4-1.4L8.6 10 5.3 6.7a1 1 0 0 1 0-1.4Z" />
                  </svg>
                </button>
              </span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
