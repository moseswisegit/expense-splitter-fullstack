/**
 * Manipulation des montants.
 *
 * Le contrat transporte l'argent en chaînes décimales (« 33.34 »). Tout passe
 * ici par des centimes entiers : additionner des parts en flottant fait
 * dériver le total (0.1 + 0.2 !== 0.3) et c'est exactement le calcul que fait
 * l'écran de répartition personnalisée pour dire si les parts tombent juste.
 *
 * Aucun appel à parseFloat ailleurs dans l'application.
 */

/** Un montant en centimes. Toujours entier, éventuellement négatif. */
export type Cents = number;

const DECIMAL_PATTERN = /^[+-]?\d+(\.\d+)?$/;

const CURRENCY_FORMAT = new Intl.NumberFormat('fr-CA', {
  style: 'currency',
  currency: 'CAD',
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
});

/**
 * Convertit une chaîne décimale en centimes, sans passer par un flottant.
 * Rend `null` si la chaîne n'est pas un décimal — un montant illisible est
 * une erreur à afficher, pas un NaN à propager.
 *
 * Accepte la virgule décimale, que les claviers francophones produisent.
 */
export function parseMoney(value: string): Cents | null {
  const normalized = value.trim().replace(',', '.');
  if (normalized === '' || !DECIMAL_PATTERN.test(normalized)) {
    return null;
  }

  const negative = normalized.startsWith('-');
  const unsigned = normalized.replace(/^[+-]/, '');
  const [whole, fraction = ''] = unsigned.split('.');

  // Deux décimales significatives, la troisième servant à arrondir au plus
  // près : un backend qui renverrait « 33.335 » ne doit pas être tronqué.
  const padded = fraction.padEnd(3, '0');
  const magnitude = Number(whole) * 100 + Number(padded.slice(0, 2));
  const rounded = Number(padded[2]) >= 5 ? magnitude + 1 : magnitude;

  if (!Number.isSafeInteger(rounded)) {
    return null;
  }

  return negative ? -rounded : rounded;
}

/** Sérialise des centimes vers la chaîne décimale attendue par l'API. */
export function toMoneyString(cents: Cents): string {
  const sign = cents < 0 ? '-' : '';
  const absolute = Math.abs(cents);
  return `${sign}${Math.floor(absolute / 100)}.${String(absolute % 100).padStart(2, '0')}`;
}

/** Met en forme des centimes pour l'affichage : « 33,34 $ ». */
export function formatCents(cents: Cents): string {
  return CURRENCY_FORMAT.format(cents / 100);
}

/**
 * Met en forme un montant venu de l'API. Une chaîne que le backend enverrait
 * hors contrat est rendue telle quelle plutôt que masquée par un « 0,00 $ »
 * qui ferait passer une erreur d'intégration pour un solde nul.
 */
export function formatMoney(value: string): string {
  const cents = parseMoney(value);
  return cents === null ? value : formatCents(cents);
}

/** Somme exacte d'une liste de montants en centimes. */
export function sumCents(values: Cents[]): Cents {
  return values.reduce((total, value) => total + value, 0);
}

/**
 * Répartit un montant à parts égales entre `count` personnes. Les centimes
 * qui ne tombent pas juste sont distribués un par un aux premiers de la
 * liste : la somme des parts vaut toujours exactement le total, là où un
 * simple arrondi de total/count perdrait ou inventerait quelques centimes.
 */
export function splitEvenly(total: Cents, count: number): Cents[] {
  if (count <= 0) {
    return [];
  }

  const base = Math.trunc(total / count);
  const remainder = total - base * count;
  const step = remainder >= 0 ? 1 : -1;

  return Array.from({ length: count }, (_, index) =>
    index < Math.abs(remainder) ? base + step : base,
  );
}
