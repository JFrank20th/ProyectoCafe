import { normalizeRoleName } from '@/lib/auth/roles';
import { formatInstant } from '@/lib/fechas';

export type UsuarioEstado = 0 | 1 | 2 | 3 | 4;

export type UsuarioListItem = {
  usuarioId: number;
  email: string;
  name: string;
  estado: UsuarioEstado;
  creadoEn: string;
  ultimoLoginEn?: string | null;
  roles: string[];
  ajustesCount?: number;
};

export type UserInvitation = {
  invitacionId: number;
  email: string;
  name: string;
  roles: string[];
  estado: string;
  creadoEn: string;
  expiraEn: string;
  usadoEn?: string | null;
};

export type InvitationEstadoKind = 'pending' | 'expired' | 'accepted' | 'cancelled' | 'unknown';

export type RolEstado = 0 | 1 | 2;

export type RolListItem = {
  rolId: number;
  nombre: string;
  estado: RolEstado;
  descripcion?: string | null;
  permisosCount?: number;
};

export function isUserPendingActivation(estado: UsuarioEstado): boolean {
  return estado === 0 || estado === 1;
}

export function invitationEstadoKind(estado: string | null | undefined): InvitationEstadoKind {
  switch ((estado ?? '').trim().toLowerCase()) {
    case 'pendiente':
      return 'pending';
    case 'expirada':
      return 'expired';
    case 'aceptada':
      return 'accepted';
    case 'cancelada':
      return 'cancelled';
    default:
      return 'unknown';
  }
}

export function invitationEstadoColor(kind: InvitationEstadoKind): ChipColor {
  switch (kind) {
    case 'pending':
      return 'info';
    case 'expired':
      return 'warning';
    case 'accepted':
      return 'success';
    case 'cancelled':
      return 'error';
    default:
      return 'default';
  }
}

export function invitationEstadoLabelKey(kind: InvitationEstadoKind): string | undefined {
  switch (kind) {
    case 'pending':
      return 'invitationStatusPending';
    case 'expired':
      return 'invitationStatusExpired';
    case 'accepted':
      return 'invitationStatusAccepted';
    case 'cancelled':
      return 'invitationStatusCancelled';
    default:
      return undefined;
  }
}

export type ChipColor = 'default' | 'info' | 'success' | 'warning' | 'error';

export function estadoColor(estado: UsuarioEstado): ChipColor {
  switch (estado) {
    case 0:
    case 1:
      return 'info';
    case 2:
      return 'success';
    case 3:
      return 'error';
    default:
      return 'default';
  }
}

export function formatDateTime(locale: string, value?: string | null): string {
  if (!value) return '—';
  const formatted = formatInstant(locale, value, {
    dateStyle: 'short',
    timeStyle: 'short',
    hourCycle: 'h23',
  });
  return formatted || value;
}

/**
 * Returns the names of the roles that can currently be assigned. The backend
 * supports arbitrary role names, so this list is always built from its response
 * instead of a hardcoded catalog.
 */
export function activeRoleNames(roles: readonly RolListItem[]): string[] {
  const seen = new Set<string>();
  const names: string[] = [];

  for (const role of roles) {
    if (role.estado !== 0) continue;

    const name = (role.nombre ?? '').trim();
    if (!name) continue;

    const key = normalizeRoleName(name);
    if (seen.has(key)) continue;

    seen.add(key);
    names.push(name);
  }

  return names.sort((a, b) => a.localeCompare(b));
}
