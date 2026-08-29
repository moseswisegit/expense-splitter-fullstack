/**
 * Les valeurs vivent dans src/index.css sous forme de variables CSS ; ce
 * fichier ne fait que leur donner un nom utilisable en classe Tailwind.
 * Ajouter une couleur se fait donc à un seul endroit.
 *
 * @type {import('tailwindcss').Config}
 */

/** Adosse un utilitaire Tailwind à un jeton, en gardant la syntaxe d'opacité (bg-brand/10). */
const token = (name) => `rgb(var(--color-${name}) / <alpha-value>)`;

export default {
  content: ['./index.html', './src/**/*.{js,ts,jsx,tsx}'],
  theme: {
    extend: {
      colors: {
        canvas: token('canvas'),
        surface: {
          DEFAULT: token('surface'),
          muted: token('surface-muted'),
        },
        border: {
          DEFAULT: token('border'),
          strong: token('border-strong'),
        },
        ink: {
          DEFAULT: token('ink'),
          muted: token('ink-muted'),
          subtle: token('ink-subtle'),
        },
        brand: {
          DEFAULT: token('brand'),
          strong: token('brand-strong'),
          soft: token('brand-soft'),
        },
        credit: {
          DEFAULT: token('credit'),
          soft: token('credit-soft'),
        },
        debit: {
          DEFAULT: token('debit'),
          soft: token('debit-soft'),
        },
        danger: {
          DEFAULT: token('danger'),
          soft: token('danger-soft'),
        },
      },
      fontFamily: {
        sans: [
          'ui-sans-serif',
          'system-ui',
          '-apple-system',
          'Segoe UI',
          'Roboto',
          'Helvetica Neue',
          'Arial',
          'sans-serif',
        ],
      },
      boxShadow: {
        card: '0 1px 2px rgb(16 24 40 / 0.04), 0 1px 3px rgb(16 24 40 / 0.06)',
        raised: '0 4px 12px rgb(16 24 40 / 0.08)',
      },
    },
  },
  plugins: [],
};
