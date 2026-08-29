const DATE_FORMAT = new Intl.DateTimeFormat('fr-CA', {
  day: 'numeric',
  month: 'short',
  year: 'numeric',
});

/**
 * Met en forme un horodatage ISO du backend. Une date illisible est rendue
 * telle quelle plutôt qu'en « Invalid Date ».
 */
export function formatDate(iso: string): string {
  const date = new Date(iso);
  return Number.isNaN(date.getTime()) ? iso : DATE_FORMAT.format(date);
}
