/**
 * Devuelve únicamente el primer nombre del usuario para mostrarlo en el header.
 * Si el nombre almacenado es un correo (o está vacío), se deriva del correo
 * para no exponer la dirección completa.
 */
export function getUserFirstName(name: string | null | undefined, email?: string | null): string {
  const rawName = (name ?? '').trim();
  const rawEmail = (email ?? '').trim();

  if (rawName && !rawName.includes('@')) {
    return rawName.split(/\s+/)[0] ?? '';
  }

  const source = rawName.includes('@') ? rawName : rawEmail;
  const localPart = source.split('@')[0]?.trim() ?? '';
  if (!localPart) return '';

  const segment = localPart.split(/[._-]/)[0] ?? localPart;
  const withoutTrailingDigits = segment.replace(/\d+$/, '');
  const candidate = withoutTrailingDigits || segment || localPart;
  return candidate.charAt(0).toUpperCase() + candidate.slice(1);
}
