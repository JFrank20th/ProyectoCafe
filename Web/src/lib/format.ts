export function formatCop(value: number | null | undefined): string {
  if (value === null || value === undefined || Number.isNaN(value)) {
    return 'Precio por confirmar';
  }

  return new Intl.NumberFormat('es-CO', {
    style: 'currency',
    currency: 'COP',
    maximumFractionDigits: 0,
  }).format(value);
}

export function formatDate(value: string | null | undefined): string | null {
  if (!value) {
    return null;
  }

  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return null;
  }

  return new Intl.DateTimeFormat('es-CO', {
    day: 'numeric',
    month: 'long',
    year: 'numeric',
    timeZone: 'America/Bogota',
  }).format(date);
}

export const PROCESS_DETAILS: Record<
  string,
  { label: string; description: string; detail: string; pattern: string }
> = {
  Lavado: {
    label: 'Lavado',
    description: 'Claridad, acidez limpia y notas florales o cítricas.',
    detail:
      'El fruto se despulpa y el mucílago se fermenta en agua antes de lavarlo. El resultado es un café transparente, de taza limpia y acidez brillante.',
    pattern: '/brand/patterns/ramas-linea.svg',
  },
  Honey: {
    label: 'Honey',
    description: 'Dulzor envolvente, cuerpo sedoso y fruta madura.',
    detail:
      'Se despulpa el fruto y se seca con parte del mucílago adherido al grano. La fermentación azucarada aporta dulzor y una textura más untuosa.',
    pattern: '/brand/patterns/espirales.svg',
  },
  Natural: {
    label: 'Natural',
    description: 'Fruta intensa, fermentos y cuerpo exuberante.',
    detail:
      'El fruto entero se seca al sol. La pulpa y el mucílago permanecen durante todo el proceso, intensificando aromas frutales y fermentados.',
    pattern: '/brand/patterns/arcos.svg',
  },
};

export function getProcessDetails(proceso: string | null | undefined) {
  if (proceso && PROCESS_DETAILS[proceso]) {
    return PROCESS_DETAILS[proceso];
  }

  return {
    label: proceso?.trim() || 'Origen',
    description: 'Un microlote seleccionado por su taza y su historia.',
    detail:
      'Cada lote se elige por su perfil de taza, su trazabilidad y el trabajo de quienes lo cultivan.',
    pattern: '/brand/patterns/grieta.svg',
  };
}
