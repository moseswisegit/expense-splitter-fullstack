import { initialsOf, type MemberStyle } from '../lib/memberStyle';

interface MemberAvatarProps {
  name: string;
  style: MemberStyle;
  size?: 'sm' | 'md';
}

const SIZES = {
  sm: 'h-7 w-7 text-[11px]',
  md: 'h-9 w-9 text-xs',
} as const;

/**
 * `aria-hidden` : les initiales ne sont qu'un raccourci visuel, le nom complet
 * est toujours écrit à côté. Les faire lire donnerait « A T Amélie Tremblay ».
 */
export function MemberAvatar({ name, style, size = 'md' }: MemberAvatarProps) {
  return (
    <span
      aria-hidden="true"
      title={name}
      className={`inline-flex shrink-0 items-center justify-center rounded-full font-bold ${SIZES[size]} ${style.chip}`}
    >
      {initialsOf(name)}
    </span>
  );
}
