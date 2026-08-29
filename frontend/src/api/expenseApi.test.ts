import { afterEach, describe, expect, it, vi } from 'vitest';
import { ApiError, createExpense, fetchGroups } from './expenseApi';

function stubFetch(response: Partial<Response> & { json?: () => Promise<unknown> }) {
  const fetchMock = vi.fn().mockResolvedValue(response as Response);
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

afterEach(() => {
  vi.unstubAllGlobals();
});

describe('request', () => {
  it('appelle le chemin préfixé par /api et rend le corps décodé', async () => {
    const fetchMock = stubFetch({ ok: true, json: async () => [{ id: 'g1' }] });

    await expect(fetchGroups()).resolves.toEqual([{ id: 'g1' }]);
    expect(fetchMock).toHaveBeenCalledWith('/api/groups', expect.anything());
  });

  it('pose le Content-Type uniquement quand il y a un corps', async () => {
    const fetchMock = stubFetch({ ok: true, json: async () => ({}) });

    await fetchGroups();
    expect(fetchMock.mock.calls[0][1].headers).toBeUndefined();

    await createExpense('g1', {
      description: 'Taxi',
      amount: '20.00',
      paidByMemberId: 'm1',
      splitType: 'equal',
    });
    expect(fetchMock.mock.calls[1][1].headers).toEqual({ 'Content-Type': 'application/json' });
  });

  it('traduit un échec réseau en erreur lisible plutôt qu’en TypeError', async () => {
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('Failed to fetch')));

    await expect(fetchGroups()).rejects.toMatchObject({
      status: 0,
      message: expect.stringContaining('injoignable'),
    });
  });
});

describe('erreurs de validation ASP.NET Core', () => {
  it('remonte le message du champ plutôt que le titre générique', async () => {
    stubFetch({
      ok: false,
      status: 400,
      json: async () => ({
        title: 'One or more validation errors occurred.',
        status: 400,
        errors: { Amount: ['Le montant doit être positif.'] },
      }),
    });

    const error = await createExpense('g1', {
      description: '',
      amount: '-1',
      paidByMemberId: 'm1',
      splitType: 'equal',
    }).catch((e: unknown) => e);

    expect(error).toBeInstanceOf(ApiError);
    expect((error as ApiError).message).toBe('Le montant doit être positif.');
  });

  it('retrouve un champ malgré la casse différente du backend', async () => {
    // Le corps envoyé porte « amount », ASP.NET Core répond « Amount ».
    const error = new ApiError('…', 400, { Amount: ['Trop petit.'] });

    expect(error.fieldError('amount')).toBe('Trop petit.');
    expect(error.fieldError('description')).toBeUndefined();
  });

  it('rattache une clé indexée de collection à son champ', async () => {
    // Formes réellement renvoyées par l'API sur une répartition personnalisée.
    const indexed = new ApiError('…', 400, {
      'customSplits[1].memberId': ['A member identifier must be a GUID.'],
    });
    expect(indexed.fieldError('customSplits')).toBe('A member identifier must be a GUID.');

    const share = new ApiError('…', 400, {
      'customSplits[0].share': ['A share must be a plain decimal number.'],
    });
    expect(share.fieldError('customSplits')).toBe('A share must be a plain decimal number.');

    const flat = new ApiError('…', 400, {
      customSplits: ['A custom split needs at least one share.'],
    });
    expect(flat.fieldError('customSplits')).toBe('A custom split needs at least one share.');
  });

  it('ne confond pas deux champs dont l’un préfixe l’autre', async () => {
    const error = new ApiError('…', 400, { amountPaid: ['Non.'] });
    expect(error.fieldError('amount')).toBeUndefined();
  });

  it('se rabat sur le statut quand le corps d’erreur est vide ou illisible', async () => {
    stubFetch({
      ok: false,
      status: 404,
      json: async () => {
        throw new Error('not json');
      },
    });

    await expect(fetchGroups()).rejects.toMatchObject({ status: 404, message: 'Erreur 404' });
  });
});
