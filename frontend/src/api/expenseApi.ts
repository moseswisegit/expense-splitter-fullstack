import type {
  AddMemberRequest,
  BalanceDto,
  CreateExpenseRequest,
  CreateGroupRequest,
  ExpenseDto,
  GroupDto,
  GroupSummaryDto,
  MemberDto,
  SettlementDto,
  ValidationProblemDetails,
} from './types';

const API_BASE = '/api';

/**
 * Échec d'un appel à l'API. Conserve le statut et, sur un 400, les messages
 * indexés par champ que renvoie ASP.NET Core : les formulaires peuvent ainsi
 * afficher l'erreur sous l'input fautif au lieu d'un bandeau générique.
 */
export class ApiError extends Error {
  readonly status: number;
  readonly fieldErrors: Record<string, string[]>;

  constructor(message: string, status: number, fieldErrors: Record<string, string[]> = {}) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.fieldErrors = fieldErrors;
  }

  /**
   * Premier message concernant un champ.
   *
   * La comparaison ignore la casse — ASP.NET Core peut renvoyer « Amount »
   * là où le corps portait « amount » — et accepte les clés indexées que
   * produit la validation d'une collection : une erreur signalée sous
   * « customSplits[1].memberId » concerne bien le champ « customSplits », et
   * la chercher à l'identique ne la trouverait jamais. Elle s'afficherait
   * alors dans le bandeau général, loin de l'éditeur de parts qui est le seul
   * endroit où l'on peut la corriger.
   */
  fieldError(field: string): string | undefined {
    const wanted = field.toLowerCase();
    const key = Object.keys(this.fieldErrors).find((candidate) => {
      const lowered = candidate.toLowerCase();
      return (
        lowered === wanted || lowered.startsWith(`${wanted}[`) || lowered.startsWith(`${wanted}.`)
      );
    });
    return key ? this.fieldErrors[key][0] : undefined;
  }
}

/** Message affichable pour une erreur quelconque remontée d'un appel réseau. */
export function errorMessage(error: unknown, fallback: string): string {
  return error instanceof ApiError ? error.message : fallback;
}

async function toApiError(response: Response): Promise<ApiError> {
  const body: unknown = await response.json().catch(() => null);
  const problem = (body ?? {}) as ValidationProblemDetails;
  const fieldErrors = problem.errors ?? {};

  // Un ValidationProblemDetails a un titre générique (« One or more
  // validation errors occurred. ») ; le détail par champ est plus utile.
  const firstFieldError = Object.values(fieldErrors)[0]?.[0];
  const message =
    firstFieldError ?? problem.detail ?? problem.title ?? `Erreur ${response.status}`;

  return new ApiError(message, response.status, fieldErrors);
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  let response: Response;
  try {
    response = await fetch(`${API_BASE}${path}`, {
      ...init,
      headers: init?.body ? { 'Content-Type': 'application/json', ...init.headers } : init?.headers,
    });
  } catch {
    // fetch ne rejette que sur un échec réseau : backend éteint, DNS, CORS.
    throw new ApiError('Serveur injoignable. Vérifiez que le backend est démarré.', 0);
  }

  if (!response.ok) {
    throw await toApiError(response);
  }

  return response.json() as Promise<T>;
}

function jsonBody(payload: unknown): RequestInit {
  return { method: 'POST', body: JSON.stringify(payload) };
}

export function fetchGroups(): Promise<GroupSummaryDto[]> {
  return request<GroupSummaryDto[]>('/groups');
}

export function fetchGroup(groupId: string): Promise<GroupDto> {
  return request<GroupDto>(`/groups/${encodeURIComponent(groupId)}`);
}

export function createGroup(payload: CreateGroupRequest): Promise<GroupDto> {
  return request<GroupDto>('/groups', jsonBody(payload));
}

export function addMember(groupId: string, payload: AddMemberRequest): Promise<MemberDto> {
  return request<MemberDto>(`/groups/${encodeURIComponent(groupId)}/members`, jsonBody(payload));
}

export function fetchExpenses(groupId: string): Promise<ExpenseDto[]> {
  return request<ExpenseDto[]>(`/groups/${encodeURIComponent(groupId)}/expenses`);
}

export function createExpense(
  groupId: string,
  payload: CreateExpenseRequest,
): Promise<ExpenseDto> {
  return request<ExpenseDto>(`/groups/${encodeURIComponent(groupId)}/expenses`, jsonBody(payload));
}

export function fetchBalances(groupId: string): Promise<BalanceDto[]> {
  return request<BalanceDto[]>(`/groups/${encodeURIComponent(groupId)}/balances`);
}

export function fetchSettlements(groupId: string): Promise<SettlementDto[]> {
  return request<SettlementDto[]>(`/groups/${encodeURIComponent(groupId)}/settlements`);
}
