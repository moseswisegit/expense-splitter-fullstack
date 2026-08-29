import type { MemberDto } from '../api/types';

/**
 * Identité visuelle d'un membre : une couleur et des initiales, réutilisées à
 * l'identique dans les dépenses, les soldes et les règlements. C'est ce qui
 * permet de suivre une personne d'une section à l'autre sans relire son nom.
 */
export interface MemberStyle {
  /** Pastille pleine : avatar, puce. */
  readonly chip: string;
  /** Point de couleur, pour marquer une ligne sans la remplir. */
  readonly dot: string;
}

/**
 * Paires fond/texte à plus de 7:1 de contraste, choisies pour rester
 * distinctes entre elles y compris en vision des couleurs déficiente. Les
 * classes sont écrites en toutes lettres : Tailwind analyse le source, une
 * classe assemblée à l'exécution serait purgée du CSS produit.
 */
const PALETTE: MemberStyle[] = [
  { chip: 'bg-sky-100 text-sky-800', dot: 'bg-sky-500' },
  { chip: 'bg-violet-100 text-violet-800', dot: 'bg-violet-500' },
  { chip: 'bg-amber-100 text-amber-800', dot: 'bg-amber-500' },
  { chip: 'bg-rose-100 text-rose-800', dot: 'bg-rose-500' },
  { chip: 'bg-emerald-100 text-emerald-800', dot: 'bg-emerald-500' },
  { chip: 'bg-fuchsia-100 text-fuchsia-800', dot: 'bg-fuchsia-500' },
  { chip: 'bg-cyan-100 text-cyan-800', dot: 'bg-cyan-500' },
  { chip: 'bg-orange-100 text-orange-800', dot: 'bg-orange-500' },
];

const FALLBACK: MemberStyle = { chip: 'bg-surface-muted text-ink-muted', dot: 'bg-ink-subtle' };

/**
 * Initiales affichées dans l'avatar. Le trait d'union est un séparateur de
 * mots au même titre que l'espace : « Jean-Baptiste » donne « JB ».
 */
export function initialsOf(name: string): string {
  const words = name.split(/[\s-]+/).filter(Boolean);
  if (words.length === 0) return '?';
  if (words.length === 1) return words[0].slice(0, 2).toUpperCase();
  return (words[0][0] + words[words.length - 1][0]).toUpperCase();
}

/** Consultation d'un membre par identifiant, quel que soit le DTO d'origine. */
export interface MemberIndex {
  style: (memberId: string) => MemberStyle;
  name: (memberId: string) => string;
}

/**
 * Indexe les membres d'un groupe.
 *
 * La couleur vient du rang du membre dans le groupe et non d'un hachage de
 * son identifiant : le hachage ferait collisionner deux membres d'un même
 * petit groupe sur la même couleur, ce qui est précisément le cas où la
 * distinction compte. Au-delà de huit membres les couleurs se répètent, mais
 * l'avatar porte aussi les initiales.
 */
export function indexMembers(members: MemberDto[]): MemberIndex {
  const byId = new Map(members.map((member, rank) => [member.id, { member, rank }]));

  return {
    style: (memberId) => {
      const entry = byId.get(memberId);
      return entry ? PALETTE[entry.rank % PALETTE.length] : FALLBACK;
    },
    // Un identifiant inconnu vient d'une dépense qui cite quelqu'un qui n'est
    // plus au groupe : mieux vaut le signaler que d'afficher une case vide.
    name: (memberId) => byId.get(memberId)?.member.name ?? 'Membre inconnu',
  };
}
