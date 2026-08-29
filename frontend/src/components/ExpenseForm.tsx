import { useState, type FormEvent } from 'react';
import { ApiError, createExpense } from '../api/expenseApi';
import type { ExpenseDto, MemberDto } from '../api/types';
import { formatCents, parseMoney, splitEvenly, toMoneyString } from '../lib/money';
import { MoneyInput } from './MoneyInput';
import { Spinner } from './Spinner';

interface ExpenseFormProps {
  groupId: string;
  members: MemberDto[];
  onCreated: (expense: ExpenseDto) => void;
}

export function ExpenseForm({ groupId, members, onCreated }: ExpenseFormProps) {
  const [description, setDescription] = useState('');
  const [amount, setAmount] = useState('');
  const [paidBy, setPaidBy] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);

  const trimmedDescription = description.trim();
  const amountCents = parseMoney(amount);
  // Un montant en cours de frappe (« 12, ») ne doit pas être signalé comme
  // faux : l'erreur ne s'affiche qu'une fois le champ non vide et illisible.
  const amountInvalid = amount.trim() !== '' && (amountCents === null || amountCents <= 0);
  const canSubmit =
    trimmedDescription !== '' && amountCents !== null && amountCents > 0 && paidBy !== '';

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    if (!canSubmit || submitting) return;

    setSubmitting(true);
    setError(null);

    try {
      const expense = await createExpense(groupId, {
        description: trimmedDescription,
        // Renormalisé : l'utilisateur a pu saisir « 12,5 », le contrat
        // attend « 12.50 ».
        amount: toMoneyString(amountCents),
        paidByMemberId: paidBy,
        splitType: 'equal',
      });

      onCreated(expense);
      setDescription('');
      setAmount('');
    } catch (cause) {
      setError(
        cause instanceof ApiError
          ? cause
          : new ApiError('Impossible d’ajouter la dépense. Réessayez.', 0),
      );
    } finally {
      setSubmitting(false);
    }
  }

  if (members.length === 0) {
    return (
      <section className="card p-5 sm:p-6">
        <h2 className="card-heading">Nouvelle dépense</h2>
        <p className="mt-3 text-sm text-ink-muted">
          Ajoutez au moins un membre au groupe avant d&apos;enregistrer une dépense.
        </p>
      </section>
    );
  }

  const descriptionError = error?.fieldError('description');
  const amountError = error?.fieldError('amount');
  const payerError = error?.fieldError('paidByMemberId');
  const generalError =
    error && !descriptionError && !amountError && !payerError ? error.message : null;

  return (
    <form onSubmit={handleSubmit} className="card p-5 sm:p-6" noValidate>
      <h2 className="card-heading">Nouvelle dépense</h2>

      <div className="mt-4 flex flex-col gap-4">
        <div>
          <label htmlFor="expense-description" className="field-label">
            Description
          </label>
          <input
            id="expense-description"
            type="text"
            value={description}
            disabled={submitting}
            onChange={(event) => setDescription(event.target.value)}
            placeholder="Épicerie du weekend"
            aria-invalid={descriptionError ? true : undefined}
            className="field-input"
          />
          {descriptionError && <p className="field-error">{descriptionError}</p>}
        </div>

        <div className="grid gap-4 sm:grid-cols-2">
          <div>
            <label htmlFor="expense-amount" className="field-label">
              Montant
            </label>
            <MoneyInput
              id="expense-amount"
              value={amount}
              disabled={submitting}
              invalid={amountInvalid || Boolean(amountError)}
              describedBy="expense-amount-help"
              onChange={setAmount}
            />
            <p
              id="expense-amount-help"
              className={amountInvalid || amountError ? 'field-error' : 'mt-1.5 text-xs text-ink-muted'}
            >
              {amountError ??
                (amountInvalid
                  ? 'Entrez un montant supérieur à zéro, par exemple 24,50.'
                  : perPersonHint(amountCents, members.length))}
            </p>
          </div>

          <div>
            <label htmlFor="expense-payer" className="field-label">
              Payé par
            </label>
            <select
              id="expense-payer"
              value={paidBy}
              disabled={submitting}
              onChange={(event) => setPaidBy(event.target.value)}
              aria-invalid={payerError ? true : undefined}
              className="field-input"
            >
              <option value="">Choisir un membre…</option>
              {members.map((member) => (
                <option key={member.id} value={member.id}>
                  {member.name}
                </option>
              ))}
            </select>
            {payerError && <p className="field-error">{payerError}</p>}
          </div>
        </div>
      </div>

      {generalError && (
        <p role="alert" className="field-error mt-4">
          {generalError}
        </p>
      )}

      <div className="mt-5 flex justify-end">
        <button type="submit" disabled={!canSubmit || submitting} className="btn-primary">
          {submitting && <Spinner className="h-4 w-4 text-current" />}
          {submitting ? 'Ajout…' : 'Ajouter la dépense'}
        </button>
      </div>
    </form>
  );
}

/**
 * Aperçu de ce que chacun devra. Le montant qui ne tombe pas juste donne une
 * fourchette d'un centime plutôt qu'une moyenne fausse.
 */
function perPersonHint(amountCents: number | null, memberCount: number): string {
  if (amountCents === null || amountCents <= 0) {
    return `Réparti à parts égales entre les ${memberCount} membres.`;
  }

  const shares = splitEvenly(amountCents, memberCount);
  const low = Math.min(...shares);
  const high = Math.max(...shares);

  return low === high
    ? `${formatCents(low)} par personne, sur ${memberCount} membres.`
    : `Entre ${formatCents(low)} et ${formatCents(high)} par personne, sur ${memberCount} membres.`;
}
