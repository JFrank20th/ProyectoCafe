import type { PublicSite } from '@/lib/api/types';

export type LegalSection = {
  heading: string;
  paragraphs: string[];
};

export type LegalDocument = {
  slug: string;
  overline: string;
  title: string;
  description: string;
  updatedLabel: string;
  intro: string;
  sections: LegalSection[];
};

export const LEGAL_SLUGS = ['privacidad', 'terminos', 'envios'] as const;
export type LegalSlug = (typeof LEGAL_SLUGS)[number];

export function isLegalSlug(value: string): value is LegalSlug {
  return (LEGAL_SLUGS as readonly string[]).includes(value);
}

const LEGAL_DOCUMENTS: Record<LegalSlug, LegalDocument> = {
  privacidad: {
    slug: 'privacidad',
    overline: 'Legal · Habeas Data',
    title: 'Habeas Data y privacidad',
    description:
      'Política de tratamiento de datos personales de Grieta Café conforme a la Ley 1581 de 2012 de Colombia.',
    updatedLabel: 'Última actualización: 2026',
    intro:
      'En Grieta Café tratamos tus datos personales con finalidad limitada: gestionar pedidos, responder consultas y cumplir obligaciones legales. Esta política explica qué datos recogemos, para qué los usamos y cómo puedes ejercer tus derechos como titular.',
    sections: [
      {
        heading: '1. Responsable del tratamiento',
        paragraphs: [
          'Grieta Café, como responsable del tratamiento, administra los datos personales que suministras a través de este sitio web en sus canales de contacto y compra.',
          'Para consultas sobre privacidad puedes escribir al correo de contacto publicado en el pie de página de este sitio.',
        ],
      },
      {
        heading: '2. Datos que recopilamos',
        paragraphs: [
          'Al realizar un pedido solicitamos datos de contacto y entrega como nombre, teléfono, correo electrónico, dirección y ciudad. También podemos registrar el detalle de los productos pedidos y notas relacionadas con la entrega.',
          'No almacenamos datos financieros ni de tarjetas: en la etapa actual los pedidos se pagan por contraentrega, transferencia o coordinación por WhatsApp.',
          'De forma técnica, el servidor puede registrar información mínima de seguridad sin asociarla a perfiles publicitarios.',
        ],
      },
      {
        heading: '3. Finalidades del tratamiento',
        paragraphs: [
          'Usamos tus datos para procesar y despachar pedidos, coordinar entregas o recogidas, atender devoluciones y responderte por los canales que indiques.',
          'No vendemos, alquilamos ni cedemos tus datos personales a terceros con fines comerciales ajenos a Grieta Café.',
        ],
      },
      {
        heading: '4. Derechos del titular',
        paragraphs: [
          'Conforme a la Ley 1581 de 2012, puedes conocer, actualizar, rectificar y suprimir tus datos, solicitar prueba de la autorización otorgada, revocar la autorización y presentar quejas ante la Superintendencia de Industria y Comercio.',
          'Para ejercer tus derechos puedes escribir al canal de contacto indicado en el sitio. Responderemos las solicitudes dentro de los términos legales aplicables.',
        ],
      },
      {
        heading: '5. Conservación y seguridad',
        paragraphs: [
          'Conservamos los datos de pedidos durante el tiempo necesario para cumplir la finalidad comercial y las obligaciones legales o contables aplicables. Después se eliminan o anonimizan.',
          'Aplicamos medidas técnicas y administrativas razonables para proteger la información contra acceso no autorizado, pérdida o alteración.',
        ],
      },
      {
        heading: '6. Autorización y cambios',
        paragraphs: [
          'Al enviar un pedido o una solicitud a través del sitio autorizas el tratamiento de tus datos para las finalidades descritas. El formulario de checkout incluye la aceptación expresa de esta política.',
          'Podemos actualizar esta política para reflejar cambios legales u operativos. La versión vigente estará siempre publicada en esta página.',
        ],
      },
    ],
  },
  terminos: {
    slug: 'terminos',
    overline: 'Legal · Condiciones',
    title: 'Términos y condiciones',
    description:
      'Condiciones de uso del sitio web y de compra de café de Grieta Café en Colombia.',
    updatedLabel: 'Última actualización: 2026',
    intro:
      'Estos términos regulan el uso de este sitio y la compra de café de microlote ofrecido por Grieta Café. Al navegar o realizar un pedido aceptas las condiciones descritas a continuación.',
    sections: [
      {
        heading: '1. Identidad y objeto',
        paragraphs: [
          'Grieta Café es una micro-tostaduría de autor dedicada a la selección, tueste y comercialización de café de origen colombiano.',
          'El sitio presenta contenido editorial sobre origen, procesos y microlotes, y permite realizar pedidos como invitado sin registro previo.',
        ],
      },
      {
        heading: '2. Productos, precios y disponibilidad',
        paragraphs: [
          'Los precios se expresan en pesos colombianos (COP) e incluyen los impuestos aplicables cuando corresponda. El valor del envío y el umbral de envío gratuito se informan antes de confirmar el pedido.',
          'La disponibilidad del catálogo público puede variar. Los pedidos están sujetos a confirmación de stock; si un producto no está disponible te lo comunicaremos para ajustar o cancelar el pedido.',
        ],
      },
      {
        heading: '3. Pedidos y pagos',
        paragraphs: [
          'Un pedido se considera radicado cuando recibes el código público de confirmación. El pago puede realizarse por contraentrega, transferencia o coordinación por WhatsApp según las opciones habilitadas.',
          'El pedido se prepara una vez confirmado el pago o la modalidad acordada. Los tiempos de entrega son estimados y dependen de la transportadora y del destino.',
        ],
      },
      {
        heading: '4. Envíos, recogida y devoluciones',
        paragraphs: [
          'Realizamos envíos nacionales en Colombia y, cuando está habilitado, recogida en la tostaduría. La política de envíos detalla tarifas y plazos.',
          'Si recibes un producto con empaque averiado o una referencia distinta a la pedida, escríbenos dentro de los tres días siguientes a la entrega con evidencia fotográfica para gestionar el reemplazo o la solución correspondiente.',
        ],
      },
      {
        heading: '5. Propiedad intelectual',
        paragraphs: [
          'Los textos, fotografías, ilustraciones, marcas, logotipos y demás contenidos de este sitio pertenecen a Grieta Café o se usan con autorización. No está permitida su reproducción sin consentimiento previo.',
        ],
      },
      {
        heading: '6. Modificaciones y ley aplicable',
        paragraphs: [
          'Podemos actualizar estos términos cuando cambien las condiciones del servicio. La versión publicada en esta página rige las compras realizadas a partir de su publicación.',
          'Estos términos se rigen por las leyes de la República de Colombia. Cualquier controversia se someterá a las autoridades competentes del domicilio de Grieta Café.',
        ],
      },
    ],
  },
  envios: {
    slug: 'envios',
    overline: 'Legal · Logística',
    title: 'Política de envíos',
    description:
      'Tarifas, tiempos y cobertura de envíos de café de Grieta Café en Colombia.',
    updatedLabel: 'Última actualización: 2026',
    intro:
      'Preparamos cada pedido con el café recién tostado y lo empacamos para proteger el grano durante el transporte. Aquí encontrarás las condiciones generales de envío y recogida.',
    sections: [
      {
        heading: '1. Cobertura',
        paragraphs: [
          'Hacemos envíos a municipios y ciudades de Colombia a través de transportadoras nacionales. Si tu dirección está en una zona de difícil acceso, te contactaremos para coordinar la entrega.',
        ],
      },
      {
        heading: '2. Tarifas y envío gratuito',
        paragraphs: [
          'Aplicamos una tarifa plana de envío que se calcula en el resumen del pedido. Si el subtotal alcanza el umbral de envío gratuito vigente, el envío no tiene costo.',
          'La tarifa y el umbral vigentes se muestran siempre antes de confirmar la compra.',
        ],
      },
      {
        heading: '3. Preparación y tiempos de entrega',
        paragraphs: [
          'Los pedidos se tuestan o empacan según el calendario de tueste de la semana. Por lo general despachamos entre uno y tres días hábiles después de confirmar el pedido.',
          'Los tiempos de tránsito dependen del destino y de la transportadora. Recibirás el código de tu pedido para consultar su estado.',
        ],
      },
      {
        heading: '4. Recogida en tostaduría',
        paragraphs: [
          'Cuando la recogida está habilitada, puedes elegir esta opción al finalizar la compra y coordinar día y hora por los canales de contacto antes de acercarte.',
        ],
      },
      {
        heading: '5. Recepción del pedido',
        paragraphs: [
          'Verifica el empaque al recibir. Si detectas daños, conserva la caja y el contenido, toma fotografías y contáctanos dentro de los tres días siguientes a la entrega.',
          'El café es un producto alimenticio: por razones de higiene no aceptamos devoluciones de productos abiertos o consumidos, salvo defecto de calidad comprobado.',
        ],
      },
    ],
  },
};

export function getLegalDocument(slug: LegalSlug, site?: PublicSite): LegalDocument {
  const base = LEGAL_DOCUMENTS[slug];
  const apiText =
    slug === 'privacidad'
      ? site?.textoLegalPrivacidad
      : slug === 'terminos'
        ? site?.textoLegalTerminos
        : site?.textoLegalEnvios;

  const cleaned = apiText?.trim();
  // El seed de demostración trae textos de una línea; se usa el contenido
  // editorial completo salvo que el Portal publique un documento real.
  if (!cleaned || cleaned.length < 180) {
    return base;
  }

  const paragraphs = cleaned
    .split(/\n\s*\n|\r\n\s*\r\n/)
    .map((paragraph) => paragraph.trim())
    .filter(Boolean);

  if (paragraphs.length === 0) {
    return base;
  }

  return {
    ...base,
    intro: paragraphs[0],
    sections: paragraphs.slice(1).map((paragraph, index) => ({
      heading: `${index + 1}. Condiciones publicadas`,
      paragraphs: [paragraph],
    })),
  };
}
