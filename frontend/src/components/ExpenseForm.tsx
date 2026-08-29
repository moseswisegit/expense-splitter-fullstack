import { useMemo, useState, type FormEvent } from 'react';
import { ApiError, createExpense } from '../api/expenseApi';
import type { ExpenseDto, MemberDto, SplitType } from '../api/types';
import type { MemberIndex } from '../lib/memberStyle';
import { formatCents, parseMoney, splitEvenly, sumCents, toMoneyString } from '../lib/money';
import { CustomSplitEditor, type SplitBalance } from './CustomSplitEditor';
import { MoneyInput } from './MoneyInput';
import { SplitTypeChoice } from './SplitTypeChoice';
import { Spinner } from './Spinner';

interface ExpenseFormProps {
  groupId: string;
  members: MemberDto[];
  index: MemberIndex;
  onCreated: (expense: ExpenseDto) => void;
}

/**
 * Lit une part saisie. Un champ vide vaut zéro — laisser une ligne vide est
 * la façon naturelle de dire « cette personne ne participe pas » — tandis
 * qu'une saisie illisible rend null et bloque l'envoi.
 */
function parseShare(raw: string | undefined): number | null {
  const text = (raw ?? '').trim();
  return text === '' ? 0 : parseMoney(text);
}

export function ExpenseForm({ groupId, members, index, onCreated }: ExpenseFormProps) {
  const [description, setDescription] = useState('');
  const [amount, setAmount] = useState('');
  const [paidBy, setPaidBy] = useState('');
  const [splitType, setSplitType] = useState<SplitType>('equal');
  const [shares, setShares] = useState<Record<string, string>>({});
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);

  const trimmedDescription = description.trim();
  const amountCents = parseMoney(amount);
  // Un montant en cours de frappe (« 12, ») ne doit pas être signalé comme
  // faux : l'erreur ne s'affiche qu'une fois le champ non vide et illisible.
  const amountInvalid = amount.trim() !== '' && (amountCents === null || amountCents <= 0);

  const balance = useMemo<SplitBalance>(() => {
    const parsed = members.map((member) => parseShare(shares[member.id]));
    const hasInvalidShare = parsed.some((share) => share === null || share < 0);
    const allocated = sumCents(parsed.map((share) => share ?? 0));

    return {
      allocated,
      remainder: (amountCents ?? 0) - allocated,
      hasInvalidShare,
    };
  }, [members, shares, amountCents]);

  const amountReady = amountCents !== null && amountCents > 0;
  // En parts personnalisées, l'écart doit être exactement nul : le backend
  // refuserait la dépense, et un écart d'un centime resterait invisible si
  // l'on ne comparait pas en centimes entiers.
  const splitsReady =
    splitType === 'equal' || (!balance.hasInvalidShare && amountReady && balance.remainder === 0);
  const canSubmit = trimmedDescription !== '' && amountReady && paidBy !== '' && splitsReady;

  function distributeEvenly() {
    if (amountCents === null || amountCents <= 0) return;
    const even = splitEvenly(amountCents, members.length);
    setShares(
      Object.fromEntries(members.map((member, rank) => [member.id, toMoneyString(even[rank])])),
    );
  }

  function chooseSplitType(next: SplitType) {
    setSplitType(next);
    // Passer en personnalisé sur des champs vides obligerait à tout saisir
    // pour un ajustement d'une seule part : on préremplit avec le partage
    // égal, qui est le point de départ de tout ajustement.
    if (next === 'custom' && amountCents !== null && amountCents > 0) {
      distributeEvenly();
    }
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    if (!canSubmit || submitting || amountCents === null) return;

    setSubmitting(true);
    setError(null);

    try {
      const expense = await createExpense(groupId, {
        description: trimmedDescription,
        // Renormalisé : l'utilisateur a pu saisir « 12,5 », le contrat
        // attend « 12.50 ».
        amount: toMoneyString(amountCents),
        paidByMemberId: paidBy,
        splitType,
        ...(splitType === 'custom'
          ? {
              // Les parts nulles sont omises : elles désignent quelqu'un qui
              // ne participe pas à cette dépense, pas une part de zéro.
              customSplits: members
                .map((member) => ({ memberId: member.id, cents: parseShare(shares[member.id]) ?? 0 }))
                .filter((split) => split.cents !== 0)
                .map((split) => ({ memberId: split.memberId, share: toMoneyString(split.cents) })),
            }
          : {}),
      });

      onCreated(expense);
      setDescription('');
      setAmount('');
      setShares({});
      setSplitType('equal');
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
  const splitsError = error?.fieldError('customSplits');
  const generalError =
    error && !descriptionError && !amountError && !payerError && !splitsError
      ? error.message
      : null;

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

        <SplitTypeChoice value={splitType} disabled={submitting} onChange={chooseSplitType} />

        {splitType === 'custom' && (
          <CustomSplitEditor
            members={members}
            index={index}
            shares={shares}
            balance={balance}
            amountCents={amountCents}
            disabled={submitting}
            onChange={(memberId, value) =>
              setShares((previous) => ({ ...previous, [memberId]: value }))
            }
            onDistributeEvenly={distributeEvenly}
          />
        )}

        {splitsError && <p className="field-error">{splitsError}</p>}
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
