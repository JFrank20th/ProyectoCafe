export type CostosSection = 'resumen' | 'lotes' | 'configuracion';
export type CostosConfigSubsection = 'comisiones';

export type CostosPermissions = {
  canViewRentabilidad: boolean;
  canViewVendedores: boolean;
  canViewComisiones: boolean;
};

export function getAvailableCostosSections(
  permissions: CostosPermissions,
): CostosSection[] {
  const sections: CostosSection[] = [];

  if (permissions.canViewRentabilidad) {
    sections.push('resumen', 'lotes');
  }
  if (permissions.canViewVendedores || permissions.canViewComisiones) {
    sections.push('configuracion');
  }

  return sections;
}

export function getAvailableConfigSubsections(
  permissions: CostosPermissions,
): CostosConfigSubsection[] {
  const subsections: CostosConfigSubsection[] = [];

  if (permissions.canViewVendedores || permissions.canViewComisiones) {
    subsections.push('comisiones');
  }

  return subsections;
}

export function parseCostosSection(
  value: string | null | undefined,
): CostosSection | null {
  if (value === 'resumen' || value === 'lotes' || value === 'configuracion') {
    return value;
  }
  return null;
}

export function parseConfigSubsection(
  value: string | null | undefined,
): CostosConfigSubsection | null {
  if (value === 'comisiones') return value;
  return null;
}

export function resolveCostosSection(
  requested: CostosSection | null | undefined,
  available: readonly CostosSection[],
): CostosSection | null {
  if (requested && available.includes(requested)) return requested;
  return available[0] ?? null;
}

export function resolveConfigSubsection(
  requested: CostosConfigSubsection | null | undefined,
  available: readonly CostosConfigSubsection[],
): CostosConfigSubsection | null {
  if (requested && available.includes(requested)) return requested;
  return available[0] ?? null;
}

/**
 * Actualiza los query params de navegación de costos conservando los demás.
 * `config` solo se mantiene cuando la sección activa es configuración.
 */
export function buildCostosUrl(
  pathname: string,
  currentSearch: string,
  section: CostosSection,
  config?: CostosConfigSubsection | null,
): string {
  const params = new URLSearchParams(currentSearch);
  params.set('seccion', section);

  if (section === 'configuracion' && config) {
    params.set('config', config);
  } else {
    params.delete('config');
  }

  const query = params.toString();
  return query ? `${pathname}?${query}` : pathname;
}
