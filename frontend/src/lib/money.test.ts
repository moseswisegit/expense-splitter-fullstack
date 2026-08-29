import { describe, expect, it } from 'vitest';
import { formatMoney, parseMoney, splitEvenly, sumCents, toMoneyString } from './money';

describe('parseMoney', () => {
  it('lit une chaîne décimale du contrat', () => {
    expect(parseMoney('33.34')).toBe(3334);
    expect(parseMoney('0.05')).toBe(5);
    expect(parseMoney('120')).toBe(12000);
  });

  it('lit les montants négatifs des soldes', () => {
    expect(parseMoney('-12.50')).toBe(-1250);
  });

  it('accepte la virgule décimale saisie au clavier francophone', () => {
    expect(parseMoney('33,34')).toBe(3334);
  });

  it('arrondit au centime le plus proche plutôt que de tronquer', () => {
    expect(parseMoney('33.335')).toBe(3334);
    expect(parseMoney('33.334')).toBe(3333);
  });

  it('rejette ce qui n’est pas un décimal', () => {
    expect(parseMoney('')).toBeNull();
    expect(parseMoney('abc')).toBeNull();
    expect(parseMoney('12.34.56')).toBeNull();
    expect(parseMoney('12 $')).toBeNull();
  });

  it('ne perd pas de précision là où un flottant dériverait', () => {
    // 0.1 + 0.2 !== 0.3 en flottant ; en centimes l'égalité est exacte.
    expect(sumCents([parseMoney('0.10')!, parseMoney('0.20')!])).toBe(parseMoney('0.30'));
  });
});

describe('toMoneyString', () => {
  it('refait la chaîne attendue par l’API', () => {
    expect(toMoneyString(3334)).toBe('33.34');
    expect(toMoneyString(5)).toBe('0.05');
    expect(toMoneyString(12000)).toBe('120.00');
    expect(toMoneyString(-1250)).toBe('-12.50');
  });

  it('fait l’aller-retour sans dérive', () => {
    for (const value of ['0.01', '33.34', '999.99', '-7.05']) {
      expect(toMoneyString(parseMoney(value)!)).toBe(value);
    }
  });
});

describe('formatMoney', () => {
  it('rend le montant tel quel si le backend sort du contrat', () => {
    // Mieux vaut un affichage visiblement anormal qu'un « 0,00 $ » qui
    // ferait passer une erreur d'intégration pour un solde nul.
    expect(formatMoney('pas un montant')).toBe('pas un montant');
  });
});

describe('splitEvenly', () => {
  it('partage un montant qui tombe juste', () => {
    expect(splitEvenly(3000, 3)).toEqual([1000, 1000, 1000]);
  });

  it('distribue les centimes restants un par un', () => {
    expect(splitEvenly(10000, 3)).toEqual([3334, 3333, 3333]);
    expect(sumCents(splitEvenly(10000, 3))).toBe(10000);
  });

  it('conserve le total quel que soit le reste', () => {
    for (let count = 1; count <= 12; count += 1) {
      for (const total of [1, 5, 99, 100, 10000, 12345]) {
        expect(sumCents(splitEvenly(total, count))).toBe(total);
      }
    }
  });

  it('gère un total négatif sans casser la somme', () => {
    expect(sumCents(splitEvenly(-10000, 3))).toBe(-10000);
  });

  it('rend une liste vide plutôt que de diviser par zéro', () => {
    expect(splitEvenly(1000, 0)).toEqual([]);
  });
});
