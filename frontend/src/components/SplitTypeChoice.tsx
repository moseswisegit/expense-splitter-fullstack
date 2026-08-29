import type { SplitType } from '../api/types';

interface SplitTypeChoiceProps {
  value: SplitType;
  disabled: boolean;
  onChange: (value: SplitType) => void;
}

const OPTIONS: { value: SplitType; label: string; hint: string }[] = [
  { value: 'equal', label: 'Parts égales', hint: 'Le montant est divisé entre tous les membres.' },
  { value: 'custom', label: 'Parts personnalisées', hint: 'Vous fixez la part de chacun.' },
];

/**
 * Bascule entre les deux modes de répartition.
 *
 * Construite sur de vrais input[type=radio] dans un fieldset plutôt que sur
 * des boutons : le groupe est alors annoncé comme un choix unique, et les
 * flèches du clavier y naviguent sans code. Les radios sont masquées
 * visuellement — `sr-only` et non `hidden`, qui les retirerait aussi du
 * parcours de tabulation — et le style est porté par le label.
 */
export function SplitTypeChoice({ value, disabled, onChange }: SplitTypeChoiceProps) {
  return (
    <fieldset disabled={disabled}>
      <legend className="field-label">Répartition</legend>

      <div className="grid gap-2 sm:grid-cols-2">
        {OPTIONS.map((option) => {
          const selected = option.value === value;
          return (
            <label
              key={option.value}
              className={`flex cursor-pointer flex-col rounded-lg border p-3 transition-colors ${
                selected
                  ? 'border-brand bg-brand-soft'
                  : 'border-border-strong bg-surface hover:bg-surface-muted'
              } has-[:focus-visible]:ring-2 has-[:focus-visible]:ring-brand/40`}
            >
              <span className="flex items-center gap-2">
                <input
                  type="radio"
                  name="split-type"
                  value={option.value}
                  checked={selected}
                  onChange={() => onChange(option.value)}
                  className="sr-only"
                />
                <span
                  aria-hidden="true"
                  className={`flex h-4 w-4 shrink-0 items-center justify-center rounded-full border-2 ${
                    selected ? 'border-brand' : 'border-border-strong'
                  }`}
                >
                  {selected && <span className="h-2 w-2 rounded-full bg-brand" />}
                </span>
                <span className="text-sm font-medium text-ink">{option.label}</span>
              </span>
              <span className="mt-1 pl-6 text-xs text-ink-muted">{option.hint}</span>
            </label>
          );
        })}
      </div>
    </fieldset>
  );
}
