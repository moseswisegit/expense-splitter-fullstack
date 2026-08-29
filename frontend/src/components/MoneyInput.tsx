interface MoneyInputProps {
  id: string;
  value: string;
  disabled?: boolean;
  invalid?: boolean;
  describedBy?: string;
  onChange: (value: string) => void;
}

/**
 * Champ de saisie d'un montant.
 *
 * `inputMode="decimal"` fait apparaître le pavé numérique sur mobile, mais le
 * champ reste de type texte : un input[type=number] ajoute des flèches
 * d'incrément qui n'ont pas de sens sur un prix, avale les décimales selon la
 * locale, et laisse saisir la notation exponentielle. Le format est validé
 * par parseMoney, qui accepte aussi la virgule.
 */
export function MoneyInput({
  id,
  value,
  disabled,
  invalid,
  describedBy,
  onChange,
}: MoneyInputProps) {
  return (
    <div className="relative">
      <input
        id={id}
        type="text"
        inputMode="decimal"
        autoComplete="off"
        value={value}
        disabled={disabled}
        onChange={(event) => onChange(event.target.value)}
        placeholder="0,00"
        aria-invalid={invalid || undefined}
        aria-describedby={describedBy}
        className="field-input pr-8 tabular-nums"
      />
      <span
        aria-hidden="true"
        className="pointer-events-none absolute inset-y-0 right-3 flex items-center text-sm text-ink-subtle"
      >
        $
      </span>
    </div>
  );
}
