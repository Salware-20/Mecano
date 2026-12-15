// Catálogo y generador SVG paramétrico de 5 vistas para 9 modelos de carrocería (viewBox 880x860).

export const CATEGORIAS_AVERIA = [
  {
    id: 'golpe',
    etiqueta: 'Golpe',
    codigo: 'G',
    color: '#b45309',
    fondo: 'rgba(217, 119, 6, 0.24)',
    borde: '#b45309',
    descripcion: 'Abolladura o hundimiento en lámina o defensa',
  },
  {
    id: 'rayon',
    etiqueta: 'Rayón',
    codigo: 'R',
    color: '#1d4ed8',
    fondo: 'rgba(37, 99, 235, 0.22)',
    borde: '#1d4ed8',
    descripcion: 'Desgaste superficial, tallón o corte en pintura',
  },
  {
    id: 'faltante',
    etiqueta: 'Faltante',
    codigo: 'FA',
    color: '#334155',
    fondo: 'rgba(71, 85, 105, 0.24)',
    borde: '#334155',
    descripcion: 'Pieza ausente, moldura, tapón o accesorio',
  },
  {
    id: 'fuga',
    etiqueta: 'Fuga',
    codigo: 'FU',
    color: '#0f766e',
    fondo: 'rgba(13, 148, 136, 0.24)',
    borde: '#0f766e',
    descripcion: 'Escurrimiento de aceite, refrigerante o fluido',
  },
  {
    id: 'fractura',
    etiqueta: 'Fractura',
    codigo: 'FR',
    color: '#b91c1c',
    fondo: 'rgba(220, 38, 38, 0.24)',
    borde: '#b91c1c',
    descripcion: 'Grieta o rotura en cristal, mica o plástico',
  },
];

export const MODELOS_VEHICULO = [
  { id: 'sedan', etiqueta: 'Sedán' },
  { id: 'hatchback', etiqueta: 'Hatchback' },
  { id: 'cupe', etiqueta: 'Cupé' },
  { id: 'descapotable', etiqueta: 'Descapotable' },
  { id: 'crossover', etiqueta: 'Crossover' },
  { id: 'suv', etiqueta: 'SUV' },
  { id: 'pickup', etiqueta: 'Pick-up' },
  { id: 'minivan', etiqueta: 'Minivan' },
  { id: 'furgoneta', etiqueta: 'Furgoneta' },
];

export const MAPA_CATEGORIAS = Object.fromEntries(
  CATEGORIAS_AVERIA.map((cat) => [cat.id, cat])
);

export const MAPA_MODELOS = Object.fromEntries(
  MODELOS_VEHICULO.map((mod) => [mod.id, mod])
);

export function detectarVistaPorCoordenadas(xPct, yPct) {
  if (yPct < 26) {
    return xPct < 50 ? 'Frontal' : 'Trasera';
  }
  if (yPct < 53) {
    return 'Superior';
  }
  if (yPct < 76.5) {
    return 'Lateral Izquierda';
  }
  return 'Lateral Derecha';
}

const GEOMETRIA_MODELOS = {
  sedan: {
    frontal: { techoY: 54, techoInset: 36, parabrisasBottomY: 106, cuerpoBottomY: 180, parrillaH: 24, sinTecho: false, rieles: false },
    trasera: { techoY: 54, techoInset: 36, cristalBottomY: 106, cuerpoBottomY: 180, tipo: 'sedan' },
    superior: { frenteX: 130, atrasX: 750, mediaAncho: 76, cofreFinX: 294, parabrisasFinX: 372, techoFinX: 556, medallonFinX: 634, tipo: 'sedan' },
    lateral: {
      tipo: 'sedan',
      wheel1X: 226,
      wheel2X: 652,
      wheelY: 138,
      wheelR: 35,
      bodyBottomY: 134,
      cuerpoPath: 'M 118 134 C 110 124 112 100 124 88 L 266 74 L 356 34 L 546 34 L 664 74 L 748 80 C 760 86 764 108 760 134 L 695 134 A 43 43 0 0 0 609 134 L 269 134 A 43 43 0 0 0 183 134 Z',
      ventanas: [
        'M 366 42 L 456 42 L 456 78 L 306 78 Z',
        'M 466 42 L 540 42 L 622 78 L 466 78 Z',
      ],
      cortesPuerta: [
        'M 304 78 L 296 132',
        'M 461 40 L 461 132',
        'M 594 78 L 602 126',
      ],
      manijas: [
        { x: 424, y: 90 },
        { x: 556, y: 90 },
      ],
      espejo: { x: 330, y: 68 },
      faro: 'M 119 92 L 154 88 L 148 104 L 116 106 Z',
      calavera: 'M 756 84 L 728 88 L 734 106 L 761 104 Z',
      rielesTecho: false,
      cladding: false,
    },
  },
  hatchback: {
    frontal: { techoY: 52, techoInset: 34, parabrisasBottomY: 106, cuerpoBottomY: 180, parrillaH: 24, sinTecho: false, rieles: false },
    trasera: { techoY: 52, techoInset: 32, cristalBottomY: 112, cuerpoBottomY: 180, tipo: 'hatchback' },
    superior: { frenteX: 146, atrasX: 730, mediaAncho: 76, cofreFinX: 288, parabrisasFinX: 368, techoFinX: 606, medallonFinX: 690, tipo: 'hatchback' },
    lateral: {
      tipo: 'hatchback',
      wheel1X: 238,
      wheel2X: 626,
      wheelY: 138,
      wheelR: 34,
      bodyBottomY: 134,
      cuerpoPath: 'M 136 134 C 128 124 130 100 144 88 L 270 76 L 358 34 L 592 34 L 712 82 C 724 90 728 112 722 134 L 668 134 A 42 42 0 0 0 584 134 L 280 134 A 42 42 0 0 0 196 134 Z',
      ventanas: [
        'M 368 42 L 460 42 L 460 78 L 308 78 Z',
        'M 470 42 L 580 42 L 664 78 L 470 78 Z',
      ],
      cortesPuerta: [
        'M 306 78 L 298 132',
        'M 465 40 L 465 132',
        'M 596 78 L 604 126',
      ],
      manijas: [
        { x: 428, y: 90 },
        { x: 556, y: 90 },
      ],
      espejo: { x: 332, y: 68 },
      faro: 'M 138 92 L 172 88 L 166 104 L 135 106 Z',
      calavera: 'M 718 86 L 690 88 L 696 108 L 724 106 Z',
      rielesTecho: false,
      cladding: false,
    },
  },
  cupe: {
    frontal: { techoY: 64, techoInset: 42, parabrisasBottomY: 112, cuerpoBottomY: 182, parrillaH: 22, sinTecho: false, rieles: false },
    trasera: { techoY: 64, techoInset: 42, cristalBottomY: 110, cuerpoBottomY: 182, tipo: 'cupe' },
    superior: { frenteX: 126, atrasX: 754, mediaAncho: 74, cofreFinX: 318, parabrisasFinX: 396, techoFinX: 540, medallonFinX: 644, tipo: 'cupe' },
    lateral: {
      tipo: 'cupe',
      wheel1X: 226,
      wheel2X: 652,
      wheelY: 138,
      wheelR: 35,
      bodyBottomY: 135,
      cuerpoPath: 'M 116 135 C 108 126 112 104 126 92 L 296 78 L 392 42 L 542 42 L 682 76 L 752 84 C 764 90 766 112 760 135 L 695 135 A 43 43 0 0 0 609 135 L 269 135 A 43 43 0 0 0 183 135 Z',
      ventanas: [
        'M 400 50 L 526 50 L 526 82 L 332 82 Z',
        'M 534 50 L 638 78 L 534 82 Z',
      ],
      cortesPuerta: [
        'M 326 82 L 316 132',
        'M 526 82 L 536 132',
      ],
      manijas: [
        { x: 486, y: 94 },
      ],
      espejo: { x: 358, y: 74 },
      faro: 'M 119 96 L 160 90 L 154 106 L 116 108 Z',
      calavera: 'M 758 88 L 724 90 L 730 106 L 762 104 Z',
      rielesTecho: false,
      cladding: false,
    },
  },
  descapotable: {
    frontal: { techoY: 64, techoInset: 40, parabrisasBottomY: 110, cuerpoBottomY: 182, parrillaH: 22, sinTecho: true, rieles: false },
    trasera: { techoY: 66, techoInset: 40, cristalBottomY: 108, cuerpoBottomY: 182, tipo: 'descapotable' },
    superior: { frenteX: 132, atrasX: 748, mediaAncho: 74, cofreFinX: 304, parabrisasFinX: 344, techoFinX: 580, medallonFinX: 598, tipo: 'descapotable' },
    lateral: {
      tipo: 'descapotable',
      wheel1X: 226,
      wheel2X: 652,
      wheelY: 138,
      wheelR: 35,
      bodyBottomY: 135,
      cuerpoPath: 'M 116 135 C 108 126 112 104 126 92 L 304 82 L 364 46 L 374 46 L 324 84 L 584 82 L 752 84 C 764 90 766 112 760 135 L 695 135 A 43 43 0 0 0 609 135 L 269 135 A 43 43 0 0 0 183 135 Z',
      ventanas: [],
      asientosAbiertos: true,
      cortesPuerta: [
        'M 326 84 L 316 132',
        'M 526 84 L 536 132',
      ],
      manijas: [
        { x: 486, y: 94 },
      ],
      espejo: { x: 346, y: 74 },
      faro: 'M 119 96 L 160 90 L 154 106 L 116 108 Z',
      calavera: 'M 758 88 L 724 90 L 730 106 L 762 104 Z',
      rielesTecho: false,
      cladding: false,
    },
  },
  crossover: {
    frontal: { techoY: 46, techoInset: 34, parabrisasBottomY: 102, cuerpoBottomY: 178, parrillaH: 26, sinTecho: false, rieles: true },
    trasera: { techoY: 46, techoInset: 32, cristalBottomY: 106, cuerpoBottomY: 178, tipo: 'crossover' },
    superior: { frenteX: 132, atrasX: 748, mediaAncho: 78, cofreFinX: 286, parabrisasFinX: 364, techoFinX: 590, medallonFinX: 676, tipo: 'crossover' },
    lateral: {
      tipo: 'crossover',
      wheel1X: 226,
      wheel2X: 652,
      wheelY: 136,
      wheelR: 37,
      bodyBottomY: 128,
      cuerpoPath: 'M 118 128 C 110 118 112 94 126 82 L 264 68 L 352 24 L 578 24 L 698 72 L 748 78 C 760 86 764 108 758 128 L 696 128 A 44 44 0 0 0 608 128 L 270 128 A 44 44 0 0 0 182 128 Z',
      ventanas: [
        'M 362 32 L 456 32 L 456 72 L 302 72 Z',
        'M 466 32 L 568 32 L 664 72 L 466 72 Z',
      ],
      cortesPuerta: [
        'M 300 72 L 292 126',
        'M 461 30 L 461 126',
        'M 596 72 L 604 120',
      ],
      manijas: [
        { x: 424, y: 84 },
        { x: 556, y: 84 },
      ],
      espejo: { x: 328, y: 62 },
      faro: 'M 121 86 L 158 82 L 152 98 L 118 100 Z',
      calavera: 'M 754 82 L 722 86 L 728 104 L 759 102 Z',
      rielesTecho: true,
      cladding: true,
    },
  },
  suv: {
    frontal: { techoY: 36, techoInset: 26, parabrisasBottomY: 96, cuerpoBottomY: 174, parrillaH: 30, sinTecho: false, rieles: true },
    trasera: { techoY: 36, techoInset: 24, cristalBottomY: 102, cuerpoBottomY: 174, tipo: 'suv' },
    superior: { frenteX: 124, atrasX: 756, mediaAncho: 82, cofreFinX: 282, parabrisasFinX: 356, techoFinX: 656, medallonFinX: 716, tipo: 'suv' },
    lateral: {
      tipo: 'suv',
      wheel1X: 222,
      wheel2X: 656,
      wheelY: 136,
      wheelR: 39,
      bodyBottomY: 122,
      cuerpoPath: 'M 116 122 C 110 112 112 84 124 72 L 268 64 L 344 16 L 652 16 L 742 68 C 756 76 760 100 756 122 L 702 122 A 46 46 0 0 0 610 122 L 268 122 A 46 46 0 0 0 176 122 Z',
      ventanas: [
        'M 352 24 L 456 24 L 456 66 L 298 66 Z',
        'M 466 24 L 584 24 L 584 66 L 466 66 Z',
        'M 594 24 L 646 24 L 714 66 L 594 66 Z',
      ],
      cortesPuerta: [
        'M 296 66 L 288 120',
        'M 461 22 L 461 120',
        'M 590 66 L 598 116',
      ],
      manijas: [
        { x: 422, y: 78 },
        { x: 552, y: 78 },
      ],
      espejo: { x: 322, y: 56 },
      faro: 'M 120 76 L 160 74 L 154 92 L 118 92 Z',
      calavera: 'M 752 74 L 722 76 L 726 98 L 757 96 Z',
      rielesTecho: true,
      cladding: true,
    },
  },
  pickup: {
    frontal: { techoY: 36, techoInset: 26, parabrisasBottomY: 96, cuerpoBottomY: 172, parrillaH: 32, sinTecho: false, rieles: false },
    trasera: { techoY: 36, techoInset: 28, cristalBottomY: 94, cuerpoBottomY: 172, tipo: 'pickup' },
    superior: { frenteX: 118, atrasX: 762, mediaAncho: 82, cofreFinX: 268, parabrisasFinX: 332, techoFinX: 468, medallonFinX: 492, tipo: 'pickup' },
    lateral: {
      tipo: 'pickup',
      wheel1X: 214,
      wheel2X: 656,
      wheelY: 136,
      wheelR: 40,
      bodyBottomY: 120,
      cuerpoPath: 'M 110 120 C 106 108 108 80 120 68 L 254 62 L 322 16 L 484 16 L 492 64 L 758 66 C 766 74 768 100 764 120 L 704 120 A 47 47 0 0 0 608 120 L 262 120 A 47 47 0 0 0 166 120 Z',
      ventanas: [
        'M 330 24 L 404 24 L 404 62 L 284 62 Z',
        'M 414 24 L 476 24 L 480 62 L 414 62 Z',
      ],
      cortesPuerta: [
        'M 282 62 L 274 118',
        'M 409 22 L 409 118',
        'M 492 64 L 492 118',
      ],
      manijas: [
        { x: 374, y: 74 },
        { x: 454, y: 74 },
      ],
      espejo: { x: 304, y: 52 },
      faro: 'M 114 72 L 154 70 L 148 88 L 112 88 Z',
      calavera: 'M 760 72 L 732 72 L 734 94 L 764 94 Z',
      rielesTecho: false,
      cladding: true,
    },
  },
  minivan: {
    frontal: { techoY: 36, techoInset: 24, parabrisasBottomY: 98, cuerpoBottomY: 178, parrillaH: 26, sinTecho: false, rieles: true },
    trasera: { techoY: 36, techoInset: 24, cristalBottomY: 106, cuerpoBottomY: 178, tipo: 'minivan' },
    superior: { frenteX: 124, atrasX: 756, mediaAncho: 82, cofreFinX: 246, parabrisasFinX: 338, techoFinX: 668, medallonFinX: 724, tipo: 'minivan' },
    lateral: {
      tipo: 'minivan',
      wheel1X: 222,
      wheel2X: 652,
      wheelY: 138,
      wheelR: 34,
      bodyBottomY: 132,
      cuerpoPath: 'M 118 132 C 110 120 112 96 126 84 L 234 64 L 322 18 L 672 18 L 748 72 C 758 84 762 110 756 132 L 694 132 A 42 42 0 0 0 610 132 L 264 132 A 42 42 0 0 0 180 132 Z',
      ventanas: [
        'M 328 26 L 414 26 L 414 68 L 270 68 Z',
        'M 424 26 L 576 26 L 576 68 L 424 68 Z',
        'M 586 26 L 664 26 L 722 68 L 586 68 Z',
      ],
      cortesPuerta: [
        'M 268 68 L 260 130',
        'M 419 24 L 419 130',
        'M 581 24 L 581 124',
        'M 586 84 L 728 84',
      ],
      manijas: [
        { x: 386, y: 80 },
        { x: 444, y: 80 },
      ],
      espejo: { x: 294, y: 58 },
      faro: 'M 122 88 L 158 82 L 152 98 L 118 100 Z',
      calavera: 'M 754 78 L 724 80 L 728 102 L 758 100 Z',
      rielesTecho: true,
      cladding: false,
    },
  },
  furgoneta: {
    frontal: { techoY: 28, techoInset: 20, parabrisasBottomY: 94, cuerpoBottomY: 178, parrillaH: 26, sinTecho: false, rieles: false },
    trasera: { techoY: 28, techoInset: 20, cristalBottomY: 96, cuerpoBottomY: 178, tipo: 'furgoneta' },
    superior: { frenteX: 118, atrasX: 762, mediaAncho: 84, cofreFinX: 214, parabrisasFinX: 292, techoFinX: 734, medallonFinX: 742, tipo: 'furgoneta' },
    lateral: {
      tipo: 'furgoneta',
      wheel1X: 216,
      wheel2X: 652,
      wheelY: 138,
      wheelR: 36,
      bodyBottomY: 128,
      cuerpoPath: 'M 116 128 C 110 116 112 88 124 76 L 204 60 L 288 12 L 732 12 C 748 14 756 32 758 64 L 760 128 L 696 128 A 44 44 0 0 0 608 128 L 260 128 A 44 44 0 0 0 172 128 Z',
      ventanas: [
        'M 294 22 L 368 22 L 368 64 L 240 64 Z',
      ],
      cortesPuerta: [
        'M 238 64 L 232 126',
        'M 374 18 L 374 126',
        'M 588 18 L 588 126',
        'M 380 82 L 746 82',
      ],
      manijas: [
        { x: 342, y: 76 },
        { x: 404, y: 76 },
      ],
      espejo: { x: 266, y: 54 },
      faro: 'M 120 82 L 154 78 L 148 96 L 116 96 Z',
      calavera: 'M 758 78 L 734 78 L 736 106 L 760 106 Z',
      rielesTecho: false,
      cladding: true,
    },
  },
};

function renderPerfilLateralMarkup(cfg, mostrarTapaCombustible) {
  const trazoPrincipal = 'var(--inspeccion-svg-stroke, #334155)';
  const trazoSecundario = 'var(--inspeccion-svg-stroke-muted, #64748b)';
  const rellenoCarroceria = 'var(--inspeccion-svg-body, #ffffff)';
  const rellenoCristal = 'var(--inspeccion-svg-glass, #e2e8f0)';
  const rellenoLlanta = 'var(--inspeccion-svg-tire, #1e293b)';
  const rellenoRin = 'var(--inspeccion-svg-rim, #cbd5e1)';
  const rellenoCalavera = 'var(--inspeccion-svg-taillight, #fee2e2)';
  const rellenoAsiento = 'var(--inspeccion-svg-seat, #cbd5e1)';
  const suelo = 'var(--inspeccion-svg-grid, #cbd5e1)';

  const rielesMarkup = cfg.rielesTecho
    ? `<line x1="${cfg.tipo === 'suv' ? 356 : cfg.tipo === 'minivan' ? 336 : 366}" y1="${cfg.tipo === 'crossover' ? 21 : 13}" x2="${cfg.tipo === 'suv' ? 644 : cfg.tipo === 'minivan' ? 660 : 570}" y2="${cfg.tipo === 'crossover' ? 21 : 13}" stroke="${trazoSecundario}" stroke-width="2" stroke-linecap="round" />`
    : '';

  const asientosMarkup = cfg.asientosAbiertos
    ? `<g>
        <rect x="424" y="54" width="16" height="28" rx="4" fill="${rellenoAsiento}" stroke="${trazoPrincipal}" stroke-width="1.4" />
        <rect x="520" y="56" width="15" height="26" rx="4" fill="${rellenoAsiento}" stroke="${trazoPrincipal}" stroke-width="1.4" />
        <path d="M 556 82 L 560 56 A 8 8 0 0 1 576 56 L 578 82" fill="none" stroke="${trazoPrincipal}" stroke-width="2.2" />
      </g>`
    : '';

  const claddingMarkup = cfg.cladding
    ? `<line x1="${cfg.wheel1X + cfg.wheelR + 12}" y1="${cfg.bodyBottomY - 4}" x2="${cfg.wheel2X - cfg.wheelR - 12}" y2="${cfg.bodyBottomY - 4}" stroke="${trazoSecundario}" stroke-width="2.4" stroke-linecap="round" />`
    : '';

  const ventanasMarkup = cfg.ventanas
    .map((d) => `<path d="${d}" fill="${rellenoCristal}" stroke="${trazoPrincipal}" stroke-width="1.6" stroke-linejoin="round" />`)
    .join('');

  const cortesMarkup = cfg.cortesPuerta
    .map((d) => `<path d="${d}" fill="none" stroke="${trazoSecundario}" stroke-width="1.35" />`)
    .join('');

  const manijasMarkup = cfg.manijas
    .map((m) => `<rect x="${m.x}" y="${m.y}" width="22" height="6" rx="3" fill="${trazoSecundario}" />`)
    .join('');

  const tapaMarkup = mostrarTapaCombustible && cfg.tipo !== 'furgoneta'
    ? `<rect x="${cfg.wheel2X - 58}" y="84" width="16" height="13" rx="3" fill="none" stroke="${trazoSecundario}" stroke-width="1.3" />`
    : '';

  return `
    <g>
      <line x1="90" y1="176" x2="790" y2="176" stroke="${suelo}" stroke-width="1.2" />
      ${rielesMarkup}
      ${asientosMarkup}
      <path d="${cfg.cuerpoPath}" fill="${rellenoCarroceria}" stroke="${trazoPrincipal}" stroke-width="2.3" stroke-linejoin="round" />
      ${claddingMarkup}
      ${ventanasMarkup}
      ${cortesMarkup}
      ${manijasMarkup}
      ${tapaMarkup}
      <rect x="${cfg.espejo.x}" y="${cfg.espejo.y}" width="24" height="13" rx="4" fill="${rellenoCarroceria}" stroke="${trazoPrincipal}" stroke-width="1.8" />
      <path d="${cfg.faro}" fill="${rellenoCristal}" stroke="${trazoPrincipal}" stroke-width="1.4" />
      <path d="${cfg.calavera}" fill="${rellenoCalavera}" stroke="${trazoPrincipal}" stroke-width="1.4" />
      <circle cx="${cfg.wheel1X}" cy="${cfg.wheelY}" r="${cfg.wheelR}" fill="${rellenoLlanta}" />
      <circle cx="${cfg.wheel1X}" cy="${cfg.wheelY}" r="${Math.round(cfg.wheelR * 0.6)}" fill="${rellenoRin}" stroke="${trazoPrincipal}" stroke-width="1.5" />
      <circle cx="${cfg.wheel1X}" cy="${cfg.wheelY}" r="7" fill="${trazoPrincipal}" />
      <circle cx="${cfg.wheel2X}" cy="${cfg.wheelY}" r="${cfg.wheelR}" fill="${rellenoLlanta}" />
      <circle cx="${cfg.wheel2X}" cy="${cfg.wheelY}" r="${Math.round(cfg.wheelR * 0.6)}" fill="${rellenoRin}" stroke="${trazoPrincipal}" stroke-width="1.5" />
      <circle cx="${cfg.wheel2X}" cy="${cfg.wheelY}" r="7" fill="${trazoPrincipal}" />
    </g>
  `;
}

export function renderPlanoVehiculoSvgMarkup(modeloId) {
  const cfg = GEOMETRIA_MODELOS[modeloId] || GEOMETRIA_MODELOS.sedan;
  const f = cfg.frontal;
  const t = cfg.trasera;
  const s = cfg.superior;
  const etiqueta = MAPA_MODELOS[modeloId]?.etiqueta || 'Vehículo';

  const trazoPrincipal = 'var(--inspeccion-svg-stroke, #334155)';
  const trazoSecundario = 'var(--inspeccion-svg-stroke-muted, #64748b)';
  const rellenoCarroceria = 'var(--inspeccion-svg-body, #ffffff)';
  const rellenoCristal = 'var(--inspeccion-svg-glass, #e2e8f0)';
  const rellenoLlanta = 'var(--inspeccion-svg-tire, #1e293b)';
  const rellenoParrilla = 'var(--inspeccion-svg-grille, #f1f5f9)';
  const rellenoPlaca = 'var(--inspeccion-svg-plate, #f8fafc)';
  const rellenoCalavera = 'var(--inspeccion-svg-taillight, #fee2e2)';
  const rellenoReflector = 'var(--inspeccion-svg-reflector, #fecaca)';
  const rellenoAsiento = 'var(--inspeccion-svg-seat, #cbd5e1)';
  const lineaDivisoria = 'var(--inspeccion-svg-grid, #cbd5e1)';
  const textoTitulo = 'var(--inspeccion-svg-title, #475569)';

  const fTechoL = 104 + f.techoInset;
  const fTechoR = 336 - f.techoInset;
  const tTechoL = 544 + t.techoInset;
  const tTechoR = 776 - t.techoInset;

  const supCentroY = 342;
  const supTop = supCentroY - s.mediaAncho;
  const supBot = supCentroY + s.mediaAncho;

  const cabinaFrontal = f.sinTecho
    ? `<g>
        <rect x="150" y="70" width="20" height="22" rx="4" fill="${rellenoAsiento}" stroke="${trazoSecundario}" stroke-width="1.2" />
        <rect x="270" y="70" width="20" height="22" rx="4" fill="${rellenoAsiento}" stroke="${trazoSecundario}" stroke-width="1.2" />
        <path d="M ${fTechoL} ${f.techoY} L ${fTechoR} ${f.techoY} L 332 ${f.parabrisasBottomY} L 108 ${f.parabrisasBottomY} Z" fill="${rellenoCristal}" stroke="${trazoPrincipal}" stroke-width="2.4" stroke-linejoin="round" />
      </g>`
    : `<g>
        ${f.rieles ? `
          <line x1="${fTechoL + 8}" y1="${f.techoY - 5}" x2="${fTechoL + 8}" y2="${f.techoY}" stroke="${trazoPrincipal}" stroke-width="3" />
          <line x1="${fTechoR - 8}" y1="${f.techoY - 5}" x2="${fTechoR - 8}" y2="${f.techoY}" stroke="${trazoPrincipal}" stroke-width="3" />
        ` : ''}
        <path d="M ${fTechoL} ${f.techoY} L ${fTechoR} ${f.techoY} C ${fTechoR + 12} ${f.techoY} 324 ${f.techoY + 14} 334 ${f.parabrisasBottomY} L 106 ${f.parabrisasBottomY} C 116 ${f.techoY + 14} ${fTechoL - 12} ${f.techoY} ${fTechoL} ${f.techoY} Z" fill="${rellenoCarroceria}" stroke="${trazoPrincipal}" stroke-width="2.2" stroke-linejoin="round" />
        <path d="M ${fTechoL + 6} ${f.techoY + 7} L ${fTechoR - 6} ${f.techoY + 7} L 320 ${f.parabrisasBottomY - 4} L 120 ${f.parabrisasBottomY - 4} Z" fill="${rellenoCristal}" stroke="${trazoSecundario}" stroke-width="1.5" stroke-linejoin="round" />
      </g>`;

  const cabinaTrasera = t.tipo === 'descapotable'
    ? `<g>
        <rect x="590" y="70" width="20" height="22" rx="4" fill="${rellenoAsiento}" stroke="${trazoSecundario}" stroke-width="1.2" />
        <rect x="710" y="70" width="20" height="22" rx="4" fill="${rellenoAsiento}" stroke="${trazoSecundario}" stroke-width="1.2" />
        <path d="M 588 64 L 732 64 L 764 106 L 556 106 Z" fill="${rellenoCristal}" stroke="${trazoPrincipal}" stroke-width="2" />
      </g>`
    : `<g>
        <path d="M ${tTechoL} ${t.techoY} L ${tTechoR} ${t.techoY} C ${tTechoR + 12} ${t.techoY} 764 ${t.techoY + 14} 774 ${t.cristalBottomY} L 546 ${t.cristalBottomY} C 556 ${t.techoY + 14} ${tTechoL - 12} ${t.techoY} ${tTechoL} ${t.techoY} Z" fill="${rellenoCarroceria}" stroke="${trazoPrincipal}" stroke-width="2.2" stroke-linejoin="round" />
        ${t.tipo === 'furgoneta'
          ? `<rect x="572" y="${t.techoY + 14}" width="78" height="44" rx="3" fill="${rellenoCristal}" stroke="${trazoPrincipal}" stroke-width="1.4" />
             <rect x="670" y="${t.techoY + 14}" width="78" height="44" rx="3" fill="${rellenoCristal}" stroke="${trazoPrincipal}" stroke-width="1.4" />`
          : `<path d="M ${tTechoL + 6} ${t.techoY + 7} L ${tTechoR - 6} ${t.techoY + 7} L 760 ${t.cristalBottomY - 4} L 560 ${t.cristalBottomY - 4} Z" fill="${rellenoCristal}" stroke="${trazoSecundario}" stroke-width="1.5" stroke-linejoin="round" />`}
      </g>`;

  let techoSuperiorMarkup = '';
  if (s.tipo === 'descapotable') {
    techoSuperiorMarkup = `
      <g>
        <rect x="${s.parabrisasFinX}" y="${supTop + 24}" width="${s.techoFinX - s.parabrisasFinX}" height="${supBot - supTop - 48}" rx="8" fill="${rellenoParrilla}" stroke="${trazoPrincipal}" stroke-width="1.7" />
        <rect x="${s.parabrisasFinX + 44}" y="${supTop + 34}" width="44" height="36" rx="6" fill="${rellenoAsiento}" stroke="${trazoSecundario}" stroke-width="1.2" />
        <rect x="${s.parabrisasFinX + 44}" y="${supBot - 70}" width="44" height="36" rx="6" fill="${rellenoAsiento}" stroke="${trazoSecundario}" stroke-width="1.2" />
        <rect x="${s.parabrisasFinX + 132}" y="${supTop + 36}" width="38" height="34" rx="5" fill="${rellenoAsiento}" stroke="${trazoSecundario}" stroke-width="1.2" />
        <rect x="${s.parabrisasFinX + 132}" y="${supBot - 70}" width="38" height="34" rx="5" fill="${rellenoAsiento}" stroke="${trazoSecundario}" stroke-width="1.2" />
        <path d="M ${s.techoFinX} ${supTop + 20} L ${s.atrasX - 26} ${supTop + 24} L ${s.atrasX - 26} ${supBot - 24} L ${s.techoFinX} ${supBot - 20}" fill="none" stroke="${trazoSecundario}" stroke-width="1.3" />
      </g>`;
  } else if (s.tipo === 'pickup') {
    const nervaduras = [0.25, 0.5, 0.75]
      .map((ratio) => {
        const yLinea = supTop + 14 + (supBot - supTop - 28) * ratio;
        return `<line x1="${s.medallonFinX + 18}" y1="${yLinea}" x2="${s.atrasX - 24}" y2="${yLinea}" stroke="${trazoSecundario}" stroke-width="1.2" />`;
      })
      .join('');
    techoSuperiorMarkup = `
      <g>
        <rect x="${s.parabrisasFinX}" y="${supTop + 22}" width="${s.techoFinX - s.parabrisasFinX}" height="${supBot - supTop - 44}" rx="5" fill="${rellenoPlaca}" stroke="${trazoPrincipal}" stroke-width="1.7" />
        <rect x="${s.techoFinX}" y="${supTop + 26}" width="${s.medallonFinX - s.techoFinX}" height="${supBot - supTop - 52}" fill="${rellenoCristal}" stroke="${trazoPrincipal}" stroke-width="1.5" />
        <rect x="${s.medallonFinX + 8}" y="${supTop + 14}" width="${s.atrasX - s.medallonFinX - 24}" height="${supBot - supTop - 28}" rx="4" fill="${rellenoCristal}" stroke="${trazoPrincipal}" stroke-width="1.7" />
        ${nervaduras}
      </g>`;
  } else {
    const detalleTecho = s.tipo === 'furgoneta'
      ? `<line x1="${s.parabrisasFinX + 60}" y1="${supTop + 34}" x2="${s.techoFinX - 30}" y2="${supTop + 34}" stroke="${lineaDivisoria}" stroke-width="2" />
         <line x1="${s.parabrisasFinX + 60}" y1="${supBot - 34}" x2="${s.techoFinX - 30}" y2="${supBot - 34}" stroke="${lineaDivisoria}" stroke-width="2" />`
      : `<rect x="${s.parabrisasFinX + 34}" y="${supTop + 38}" width="64" height="${supBot - supTop - 76}" rx="4" fill="none" stroke="${trazoSecundario}" stroke-width="1.2" stroke-dasharray="4 3" />
         <path d="M ${s.techoFinX} ${supTop + 24} L ${s.medallonFinX} ${supTop + 18} C ${s.medallonFinX + 8} ${supTop + 48} ${s.medallonFinX + 8} ${supBot - 48} ${s.medallonFinX} ${supBot - 18} L ${s.techoFinX} ${supBot - 24} Z" fill="${rellenoCristal}" stroke="${trazoPrincipal}" stroke-width="1.7" stroke-linejoin="round" />`;
    techoSuperiorMarkup = `
      <g>
        <rect x="${s.parabrisasFinX}" y="${supTop + 24}" width="${s.techoFinX - s.parabrisasFinX}" height="${supBot - supTop - 48}" rx="6" fill="${rellenoPlaca}" stroke="${trazoPrincipal}" stroke-width="1.7" />
        ${detalleTecho}
      </g>`;
  }

  return `
    <svg class="mecano-svg" viewBox="0 0 880 860" xmlns="http://www.w3.org/2000/svg" role="img" aria-label="Diagrama técnico de ${etiqueta} con vistas frontal, trasera, superior y laterales">
      <line x1="440" y1="8" x2="440" y2="218" stroke="${lineaDivisoria}" stroke-width="1" stroke-dasharray="5 5" />
      <line x1="16" y1="224" x2="864" y2="224" stroke="${lineaDivisoria}" stroke-width="1" stroke-dasharray="5 5" />
      <line x1="16" y1="456" x2="864" y2="456" stroke="${lineaDivisoria}" stroke-width="1" stroke-dasharray="5 5" />
      <line x1="16" y1="658" x2="864" y2="658" stroke="${lineaDivisoria}" stroke-width="1" stroke-dasharray="5 5" />

      <g>
        <text x="220" y="22" text-anchor="middle" fill="${textoTitulo}" font-size="12" font-weight="700" letter-spacing="1.2">FRONTAL</text>
        <rect x="96" y="${f.cuerpoBottomY - 4}" width="34" height="24" rx="5" fill="${rellenoLlanta}" />
        <rect x="310" y="${f.cuerpoBottomY - 4}" width="34" height="24" rx="5" fill="${rellenoLlanta}" />
        <rect x="76" y="${f.parabrisasBottomY - 8}" width="24" height="14" rx="4" fill="${rellenoCarroceria}" stroke="${trazoPrincipal}" stroke-width="2" />
        <rect x="340" y="${f.parabrisasBottomY - 8}" width="24" height="14" rx="4" fill="${rellenoCarroceria}" stroke="${trazoPrincipal}" stroke-width="2" />
        ${cabinaFrontal}
        <path d="M 102 ${f.parabrisasBottomY} L 338 ${f.parabrisasBottomY} C 349 ${f.parabrisasBottomY + 12} 352 ${f.cuerpoBottomY - 42} 350 ${f.cuerpoBottomY - 16} L 344 ${f.cuerpoBottomY} L 96 ${f.cuerpoBottomY} L 90 ${f.cuerpoBottomY - 16} C 88 ${f.cuerpoBottomY - 42} 91 ${f.parabrisasBottomY + 12} 102 ${f.parabrisasBottomY} Z" fill="${rellenoCarroceria}" stroke="${trazoPrincipal}" stroke-width="2.2" stroke-linejoin="round" />
        <path d="M 100 ${f.parabrisasBottomY + 14} L 148 ${f.parabrisasBottomY + 18} L 142 ${f.parabrisasBottomY + 34} L 97 ${f.parabrisasBottomY + 32} Z" fill="${rellenoCristal}" stroke="${trazoPrincipal}" stroke-width="1.6" />
        <path d="M 340 ${f.parabrisasBottomY + 14} L 292 ${f.parabrisasBottomY + 18} L 298 ${f.parabrisasBottomY + 34} L 343 ${f.parabrisasBottomY + 32} Z" fill="${rellenoCristal}" stroke="${trazoPrincipal}" stroke-width="1.6" />
        <rect x="170" y="${f.parabrisasBottomY + 16}" width="100" height="${f.parrillaH}" rx="5" fill="${rellenoParrilla}" stroke="${trazoPrincipal}" stroke-width="1.6" />
        <line x1="175" y1="${f.parabrisasBottomY + 24}" x2="265" y2="${f.parabrisasBottomY + 24}" stroke="${trazoSecundario}" stroke-width="1.2" />
        <line x1="175" y1="${f.parabrisasBottomY + 32}" x2="265" y2="${f.parabrisasBottomY + 32}" stroke="${trazoSecundario}" stroke-width="1.2" />
        <line x1="94" y1="${f.cuerpoBottomY - 26}" x2="346" y2="${f.cuerpoBottomY - 26}" stroke="${trazoSecundario}" stroke-width="1.2" />
        <rect x="188" y="${f.cuerpoBottomY - 21}" width="64" height="14" rx="2" fill="${rellenoPlaca}" stroke="${trazoSecundario}" stroke-width="1.2" />
        <rect x="104" y="${f.cuerpoBottomY - 22}" width="28" height="11" rx="3" fill="${rellenoCristal}" stroke="${trazoSecundario}" stroke-width="1.2" />
        <rect x="308" y="${f.cuerpoBottomY - 22}" width="28" height="11" rx="3" fill="${rellenoCristal}" stroke="${trazoSecundario}" stroke-width="1.2" />
      </g>

      <g>
        <text x="660" y="22" text-anchor="middle" fill="${textoTitulo}" font-size="12" font-weight="700" letter-spacing="1.2">TRASERA</text>
        <rect x="536" y="${t.cuerpoBottomY - 4}" width="34" height="24" rx="5" fill="${rellenoLlanta}" />
        <rect x="750" y="${t.cuerpoBottomY - 4}" width="34" height="24" rx="5" fill="${rellenoLlanta}" />
        <rect x="516" y="${t.cristalBottomY - 8}" width="24" height="14" rx="4" fill="${rellenoCarroceria}" stroke="${trazoPrincipal}" stroke-width="2" />
        <rect x="780" y="${t.cristalBottomY - 8}" width="24" height="14" rx="4" fill="${rellenoCarroceria}" stroke="${trazoPrincipal}" stroke-width="2" />
        ${cabinaTrasera}
        <path d="M 544 ${t.cristalBottomY} L 776 ${t.cristalBottomY} C 787 ${t.cristalBottomY + 10} 792 ${t.cuerpoBottomY - 42} 790 ${t.cuerpoBottomY - 16} L 784 ${t.cuerpoBottomY} L 536 ${t.cuerpoBottomY} L 530 ${t.cuerpoBottomY - 16} C 528 ${t.cuerpoBottomY - 42} 533 ${t.cristalBottomY + 10} 544 ${t.cristalBottomY} Z" fill="${rellenoCarroceria}" stroke="${trazoPrincipal}" stroke-width="2.2" stroke-linejoin="round" />
        ${t.tipo === 'furgoneta' ? `<line x1="660" y1="30" x2="660" y2="${t.cuerpoBottomY - 22}" stroke="${trazoPrincipal}" stroke-width="1.8" />` : ''}
        <path d="M 538 ${t.cristalBottomY + 10} L 584 ${t.cristalBottomY + 14} L 580 ${t.cristalBottomY + 34} L 536 ${t.cristalBottomY + 32} Z" fill="${rellenoCalavera}" stroke="${trazoPrincipal}" stroke-width="1.6" />
        <path d="M 782 ${t.cristalBottomY + 10} L 736 ${t.cristalBottomY + 14} L 740 ${t.cristalBottomY + 34} L 784 ${t.cristalBottomY + 32} Z" fill="${rellenoCalavera}" stroke="${trazoPrincipal}" stroke-width="1.6" />
        <rect x="628" y="${t.cristalBottomY + 16}" width="64" height="19" rx="3" fill="${rellenoPlaca}" stroke="${trazoSecundario}" stroke-width="1.3" />
        <line x1="534" y1="${t.cuerpoBottomY - 26}" x2="786" y2="${t.cuerpoBottomY - 26}" stroke="${trazoSecundario}" stroke-width="1.2" />
        <rect x="550" y="${t.cuerpoBottomY - 18}" width="26" height="7" rx="2" fill="${rellenoReflector}" stroke="${trazoSecundario}" stroke-width="1" />
        <rect x="744" y="${t.cuerpoBottomY - 18}" width="26" height="7" rx="2" fill="${rellenoReflector}" stroke="${trazoSecundario}" stroke-width="1" />
      </g>

      <g>
        <text x="440" y="244" text-anchor="middle" fill="${textoTitulo}" font-size="12" font-weight="700" letter-spacing="1.2">SUPERIOR</text>
        <text x="86" y="346" text-anchor="middle" fill="${trazoSecundario}" font-size="10" font-weight="600">FRENTE</text>
        <text x="794" y="346" text-anchor="middle" fill="${trazoSecundario}" font-size="10" font-weight="600">ATRÁS</text>
        <path d="M ${s.cofreFinX + 14} ${supTop + 2} L ${s.cofreFinX + 20} ${supTop - 16} L ${s.cofreFinX + 38} ${supTop - 14} L ${s.cofreFinX + 34} ${supTop + 2} Z" fill="${rellenoCarroceria}" stroke="${trazoPrincipal}" stroke-width="1.8" />
        <path d="M ${s.cofreFinX + 14} ${supBot - 2} L ${s.cofreFinX + 20} ${supBot + 16} L ${s.cofreFinX + 38} ${supBot + 14} L ${s.cofreFinX + 34} ${supBot - 2} Z" fill="${rellenoCarroceria}" stroke="${trazoPrincipal}" stroke-width="1.8" />
        <path d="M ${s.frenteX + 22} ${supTop + 4} C ${s.frenteX + 64} ${supTop - 2} ${s.atrasX - 64} ${supTop - 2} ${s.atrasX - 20} ${supTop + 6} C ${s.atrasX - 4} ${supTop + 10} ${s.atrasX} ${supTop + 32} ${s.atrasX} ${supCentroY} C ${s.atrasX} ${supBot - 32} ${s.atrasX - 4} ${supBot - 10} ${s.atrasX - 20} ${supBot - 6} C ${s.atrasX - 64} ${supBot + 2} ${s.frenteX + 64} ${supBot + 2} ${s.frenteX + 22} ${supBot - 4} C ${s.frenteX + 6} ${supBot - 8} ${s.frenteX} ${supBot - 32} ${s.frenteX} ${supCentroY} C ${s.frenteX} ${supTop + 32} ${s.frenteX + 6} ${supTop + 8} ${s.frenteX + 22} ${supTop + 4} Z" fill="${rellenoCarroceria}" stroke="${trazoPrincipal}" stroke-width="2.3" />
        <path d="M ${s.frenteX + 34} ${supTop + 18} L ${s.cofreFinX} ${supTop + 14} L ${s.cofreFinX} ${supBot - 14} L ${s.frenteX + 34} ${supBot - 18}" fill="none" stroke="${trazoSecundario}" stroke-width="1.3" />
        <path d="M ${s.cofreFinX} ${supTop + 14} L ${s.parabrisasFinX} ${supTop + 24} L ${s.parabrisasFinX} ${supBot - 24} L ${s.cofreFinX} ${supBot - 14} C ${s.cofreFinX - 10} ${supCentroY + 30} ${s.cofreFinX - 10} ${supCentroY - 30} ${s.cofreFinX} ${supTop + 14} Z" fill="${rellenoCristal}" stroke="${trazoPrincipal}" stroke-width="1.7" stroke-linejoin="round" />
        ${techoSuperiorMarkup}
      </g>

      <g>
        <text x="440" y="472" text-anchor="middle" fill="${textoTitulo}" font-size="12" font-weight="700" letter-spacing="1.2">LATERAL IZQUIERDA (PILOTO)</text>
        <text x="84" y="576" text-anchor="middle" fill="${trazoSecundario}" font-size="10" font-weight="600">FRENTE</text>
        <g transform="translate(0, 460)">
          ${renderPerfilLateralMarkup(cfg.lateral, false)}
        </g>
      </g>

      <g>
        <text x="440" y="674" text-anchor="middle" fill="${textoTitulo}" font-size="12" font-weight="700" letter-spacing="1.2">LATERAL DERECHA (COPILOTO)</text>
        <text x="796" y="778" text-anchor="middle" fill="${trazoSecundario}" font-size="10" font-weight="600">FRENTE</text>
        <g transform="translate(880, 662) scale(-1, 1)">
          ${renderPerfilLateralMarkup(cfg.lateral, true)}
        </g>
      </g>
    </svg>
  `;
}
