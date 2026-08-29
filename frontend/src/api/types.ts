/**
 * Contrat HTTP du backend, recopié tel quel. Les champs monétaires sont des
 * chaînes (« 33.34 ») et non des nombres : un décimal exact ne survit pas à
 * un double JavaScript, et l'arrondi se ferait au mauvais endroit. Ils se
 * manipulent via src/lib/money.ts, jamais avec parseFloat.
 */

export interface GroupSummaryDto {
  id: string;
  name: string;
  memberCount: number;
  createdAt: string;
}

export interface GroupDto {
  id: string;
  name: string;
  members: MemberDto[];
  createdAt: string;
}

export interface MemberDto {
  id: string;
  name: string;
}

export interface SplitDto {
  memberId: string;
  /** Part de la dépense portée par ce membre, en unités monétaires. */
  share: string;
}

export interface ExpenseDto {
  id: string;
  description: string;
  /** Montant total de la dépense. */
  amount: string;
  paidByMemberId: string;
  splits: SplitDto[];
  createdAt: string;
}

export interface BalanceDto {
  memberId: string;
  memberName: string;
  /** Positif : le groupe lui doit. Négatif : il doit au groupe. */
  netBalance: string;
}

export interface SettlementDto {
  fromMemberId: string;
  fromMemberName: string;
  toMemberId: string;
  toMemberName: string;
  /** Toujours strictement positif. */
  amount: string;
}

export type SplitType = 'equal' | 'custom';

export interface CreateGroupRequest {
  name: string;
  memberNames: string[];
}

export interface AddMemberRequest {
  name: string;
}

export interface CreateExpenseRequest {
  description: string;
  amount: string;
  paidByMemberId: string;
  splitType: SplitType;
  /** Requis quand splitType vaut « custom », ignoré sinon. */
  customSplits?: { memberId: string; share: string }[];
}

/**
 * Corps d'erreur 400 d'ASP.NET Core. Les messages sont indexés par nom de
 * champ, ce qui permet de les afficher sous le bon input.
 */
export interface ValidationProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  errors?: Record<string, string[]>;
}
