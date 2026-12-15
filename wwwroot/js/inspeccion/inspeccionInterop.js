import {
  CATEGORIAS_AVERIA,
  MAPA_CATEGORIAS,
  detectarVistaPorCoordenadas,
  renderPlanoVehiculoSvgMarkup,
} from './vehiculosSvg.js';

const TAMANO_MINIMO = 2.6;
const TAMANO_MAXIMO = 18.0;
const VELOCIDAD_CRECIMIENTO_POR_SEGUNDO = 6.5;
const TIEMPO_PULSACION_LARGA_MS = 500;
const UMBRAL_DESPLAZAMIENTO_PX = 14;

function limitar(valor, min, max) {
  return Math.min(Math.max(valor, min), max);
}

function redondear(valor) {
  return Math.round(valor * 100) / 100;
}

function crearIdMarca() {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return `avg-${crypto.randomUUID().slice(0, 8)}`;
  }
  return `avg-${Date.now().toString(36)}-${Math.random().toString(36).slice(2, 6)}`;
}

/**
 * Inicializa el lienzo interactivo de inspección vehicular dentro de un contenedor
 * DOM y coordina eventos discretos con el componente Blazor mediante DotNetObjectReference.
 */
export function crearInspector(containerEl, dotNetRef, initialState = {}) {
  if (!containerEl) {
    throw new Error('No se encontró el contenedor del diagrama de inspección.');
  }

  let disposed = false;

  const state = {
    modeloId: initialState.modeloId || 'sedan',
    categoriaActiva: initialState.categoriaActiva || CATEGORIAS_AVERIA[0].id,
    soloLectura: Boolean(initialState.soloLectura),
    marcaSeleccionadaId: initialState.marcaSeleccionadaId || null,
    marcaParaEliminarId: null,
    marcaEnPulsacionId: null,
    marcas: Array.isArray(initialState.marcas) ? [...initialState.marcas] : [],
  };

  let borrador = null;
  let rafId = null;
  let ultimoTiempo = 0;
  let punteroActivoDiagrama = null;
  let timerPulsacionLarga = null;
  let origenPulsacionMarcador = null;

  // Estructura interna aislada del lienzo
  containerEl.innerHTML = '';
  const svgHost = document.createElement('div');
  svgHost.className = 'mecano-svg-host';

  const markersLayer = document.createElement('div');
  markersLayer.className = 'mecano-markers-layer';

  const hudEl = document.createElement('div');
  hudEl.className = 'mecano-hud-pill mecano-mono d-none';

  const readonlyHudEl = document.createElement('div');
  readonlyHudEl.className = 'mecano-hud-pill d-none';
  readonlyHudEl.textContent = 'Vista previa en solo lectura';

  const draftEl = document.createElement('div');
  draftEl.className = 'mecano-marker-draft d-none';
  const draftNumEl = document.createElement('span');
  draftNumEl.className = 'mecano-marker-num';
  draftEl.appendChild(draftNumEl);

  containerEl.append(svgHost, hudEl, readonlyHudEl, draftEl, markersLayer);

  async function safeInvoke(methodName, ...args) {
    if (disposed || !dotNetRef) return;
    try {
      await dotNetRef.invokeMethodAsync(methodName, ...args);
    } catch {
      // Circuito Blazor desconectado o componente eliminado; ignorar de forma segura.
    }
  }

  function renderSvg() {
    svgHost.innerHTML = renderPlanoVehiculoSvgMarkup(state.modeloId);
  }

  function syncReadonlyState() {
    containerEl.classList.toggle('is-readonly', state.soloLectura);
    readonlyHudEl.classList.toggle('d-none', !state.soloLectura || Boolean(borrador));
  }

  function updateDraftDom() {
    if (!borrador) {
      draftEl.classList.add('d-none');
      hudEl.classList.add('d-none');
      syncReadonlyState();
      return;
    }

    const cat = MAPA_CATEGORIAS[borrador.categoria] || CATEGORIAS_AVERIA[0];
    draftEl.classList.remove('d-none');
    draftEl.style.left = `${borrador.x}%`;
    draftEl.style.top = `${borrador.y}%`;
    draftEl.style.width = `${borrador.tamano}%`;
    draftEl.style.backgroundColor = cat.fondo;
    draftEl.style.borderColor = cat.borde;
    draftNumEl.textContent = String(state.marcas.length + 1);

    hudEl.classList.remove('d-none');
    hudEl.textContent = `${cat.etiqueta} | Extensión: ${borrador.tamano.toFixed(1)}%`;
    readonlyHudEl.classList.add('d-none');
  }

  function limpiarAnimacionCrecimiento() {
    if (rafId !== null) {
      cancelAnimationFrame(rafId);
      rafId = null;
    }
    punteroActivoDiagrama = null;
    borrador = null;
    updateDraftDom();
  }

  function limpiarTimerPulsacionLarga() {
    if (timerPulsacionLarga !== null) {
      clearTimeout(timerPulsacionLarga);
      timerPulsacionLarga = null;
    }
    origenPulsacionMarcador = null;
    if (state.marcaEnPulsacionId !== null) {
      state.marcaEnPulsacionId = null;
      syncHoldVisual();
    }
  }

  function syncHoldVisual() {
    const buttons = markersLayer.querySelectorAll('.mecano-marker');
    buttons.forEach((btn) => {
      const id = btn.dataset.marcaId;
      btn.classList.toggle('is-holding-delete', id === state.marcaEnPulsacionId);
      btn.classList.toggle('is-selected', id === state.marcaSeleccionadaId);
    });
  }

  function calcularCoordenadasPorcentaje(clientX, clientY) {
    const rect = containerEl.getBoundingClientRect();
    if (!rect.width || !rect.height) return null;
    const x = limitar(((clientX - rect.left) / rect.width) * 100, 0, 100);
    const y = limitar(((clientY - rect.top) / rect.height) * 100, 0, 100);
    return { x, y };
  }

  function renderMarkers() {
    markersLayer.innerHTML = '';

    state.marcas.forEach((marca, idx) => {
      const numero = marca.numero || idx + 1;
      const cat = MAPA_CATEGORIAS[marca.categoria] || CATEGORIAS_AVERIA[0];
      const esSeleccionada = state.marcaSeleccionadaId === marca.id;
      const estaEnPulsacion = state.marcaEnPulsacionId === marca.id;
      const mostrarEliminar = !state.soloLectura && state.marcaParaEliminarId === marca.id;
      const vista = marca.vista || detectarVistaPorCoordenadas(marca.x, marca.y);

      const wrapper = document.createElement('div');

      const btn = document.createElement('button');
      btn.type = 'button';
      btn.dataset.marcaId = marca.id;
      btn.className = `mecano-marker${esSeleccionada ? ' is-selected' : ''}${estaEnPulsacion ? ' is-holding-delete' : ''}`;
      btn.style.left = `${marca.x}%`;
      btn.style.top = `${marca.y}%`;
      btn.style.width = `${marca.tamano}%`;
      btn.style.backgroundColor = cat.fondo;
      btn.style.borderColor = cat.borde;
      btn.setAttribute(
        'aria-label',
        `Avería ${numero}: ${cat.etiqueta} en vista ${vista}, tamaño ${marca.tamano}%`
      );

      const numSpan = document.createElement('span');
      numSpan.className = 'mecano-marker-num';
      numSpan.textContent = String(numero);
      btn.appendChild(numSpan);

      btn.addEventListener('pointerdown', (e) => {
        e.stopPropagation();
        if (e.pointerType === 'mouse' && e.button !== 0) return;

        state.marcaSeleccionadaId = marca.id;
        syncHoldVisual();

        if (state.soloLectura) return;

        e.preventDefault();
        limpiarTimerPulsacionLarga();

        if (state.marcaParaEliminarId && state.marcaParaEliminarId !== marca.id) {
          state.marcaParaEliminarId = null;
          renderMarkers();
        }

        origenPulsacionMarcador = { id: marca.id, x: e.clientX, y: e.clientY };
        state.marcaEnPulsacionId = marca.id;
        syncHoldVisual();

        timerPulsacionLarga = setTimeout(() => {
          timerPulsacionLarga = null;
          state.marcaEnPulsacionId = null;
          state.marcaParaEliminarId = marca.id;
          if (typeof navigator !== 'undefined' && typeof navigator.vibrate === 'function') {
            navigator.vibrate(25);
          }
          renderMarkers();
        }, TIEMPO_PULSACION_LARGA_MS);
      });

      btn.addEventListener('pointermove', (e) => {
        e.stopPropagation();
        if (!origenPulsacionMarcador || origenPulsacionMarcador.id !== marca.id) return;
        const dx = e.clientX - origenPulsacionMarcador.x;
        const dy = e.clientY - origenPulsacionMarcador.y;
        if (Math.hypot(dx, dy) > UMBRAL_DESPLAZAMIENTO_PX) {
          limpiarTimerPulsacionLarga();
        }
      });

      btn.addEventListener('pointerup', (e) => {
        e.stopPropagation();
        const seguiaEsperando = timerPulsacionLarga !== null;
        limpiarTimerPulsacionLarga();

        if ((state.soloLectura || seguiaEsperando) && state.marcaParaEliminarId !== marca.id) {
          state.marcaSeleccionadaId = marca.id;
          syncHoldVisual();
          safeInvoke('OnMarcaSeleccionada', marca.id, true);
        }
      });

      btn.addEventListener('pointercancel', (e) => {
        e.stopPropagation();
        limpiarTimerPulsacionLarga();
      });

      btn.addEventListener('contextmenu', (e) => e.preventDefault());

      btn.addEventListener('keydown', (e) => {
        if (!state.soloLectura && (e.key === 'Delete' || e.key === 'Backspace')) {
          e.preventDefault();
          state.marcaParaEliminarId = marca.id;
          renderMarkers();
        }
      });

      wrapper.appendChild(btn);

      if (mostrarEliminar) {
        const popover = document.createElement('div');
        popover.className = 'mecano-delete-popover';

        const popoverAbajo = marca.y < 18;
        if (popoverAbajo) {
          popover.style.top = `calc(${marca.y}% + 20px)`;
        } else {
          popover.style.bottom = `calc(${100 - marca.y}% + 20px)`;
        }

        if (marca.x < 22) {
          popover.style.left = `${Math.max(2, marca.x)}%`;
          popover.style.transform = 'translateX(0)';
        } else if (marca.x > 78) {
          popover.style.right = `${Math.max(2, 100 - marca.x)}%`;
          popover.style.transform = 'translateX(0)';
        } else {
          popover.style.left = `${marca.x}%`;
          popover.style.transform = 'translateX(-50%)';
        }

        popover.addEventListener('pointerdown', (e) => e.stopPropagation());
        popover.addEventListener('pointerup', (e) => e.stopPropagation());
        popover.addEventListener('contextmenu', (e) => e.preventDefault());

        const label = document.createElement('span');
        label.className = 'small fw-semibold px-1';
        label.textContent = `Marca #${numero}`;

        const btnEliminar = document.createElement('button');
        btnEliminar.type = 'button';
        btnEliminar.className = 'btn btn-danger btn-sm py-1 px-2';
        btnEliminar.textContent = 'Eliminar';
        btnEliminar.addEventListener('click', () => {
          state.marcas = state.marcas.filter((item) => item.id !== marca.id);
          if (state.marcaSeleccionadaId === marca.id) state.marcaSeleccionadaId = null;
          state.marcaParaEliminarId = null;
          renderMarkers();
          safeInvoke('OnMarcaEliminada', marca.id);
        });

        const btnCerrar = document.createElement('button');
        btnCerrar.type = 'button';
        btnCerrar.className = 'btn btn-outline-secondary btn-sm py-1 px-2';
        btnCerrar.textContent = 'Cerrar';
        btnCerrar.addEventListener('click', () => {
          state.marcaParaEliminarId = null;
          renderMarkers();
        });

        popover.append(label, btnEliminar, btnCerrar);
        wrapper.appendChild(popover);
      }

      markersLayer.appendChild(wrapper);
    });
  }

  function handleDiagramPointerDown(e) {
    if (state.soloLectura) return;
    if (e.pointerType === 'mouse' && e.button !== 0) return;

    if (state.marcaParaEliminarId !== null) {
      state.marcaParaEliminarId = null;
      renderMarkers();
      return;
    }

    if (punteroActivoDiagrama !== null) return;

    const coords = calcularCoordenadasPorcentaje(e.clientX, e.clientY);
    if (!coords) return;

    e.preventDefault();
    if (typeof containerEl.setPointerCapture === 'function') {
      try {
        containerEl.setPointerCapture(e.pointerId);
      } catch {
        // Ignorar si el navegador no soporta captura en este puntero.
      }
    }

    punteroActivoDiagrama = e.pointerId;
    borrador = {
      x: coords.x,
      y: coords.y,
      tamano: TAMANO_MINIMO,
      categoria: state.categoriaActiva,
    };
    ultimoTiempo = performance.now();
    updateDraftDom();

    const pasoAnimacion = (ahora) => {
      if (disposed || !borrador || punteroActivoDiagrama === null) return;
      const deltaSegundos = Math.max(0, (ahora - ultimoTiempo) / 1000);
      ultimoTiempo = ahora;

      const siguienteTamano = Math.min(
        TAMANO_MAXIMO,
        borrador.tamano + deltaSegundos * VELOCIDAD_CRECIMIENTO_POR_SEGUNDO
      );

      if (siguienteTamano !== borrador.tamano) {
        borrador.tamano = siguienteTamano;
        updateDraftDom();
      }

      if (siguienteTamano < TAMANO_MAXIMO) {
        rafId = requestAnimationFrame(pasoAnimacion);
      } else {
        rafId = null;
      }
    };

    rafId = requestAnimationFrame(pasoAnimacion);
  }

  function handleDiagramPointerUp(e) {
    if (punteroActivoDiagrama !== e.pointerId) return;

    const borradorFinal = borrador ? { ...borrador } : null;
    limpiarAnimacionCrecimiento();

    if (!borradorFinal || state.soloLectura) return;

    const cat = MAPA_CATEGORIAS[borradorFinal.categoria] || CATEGORIAS_AVERIA[0];
    const x = redondear(borradorFinal.x);
    const y = redondear(borradorFinal.y);
    const tamano = redondear(borradorFinal.tamano);

    const nuevaMarca = {
      id: crearIdMarca(),
      numero: state.marcas.length + 1,
      categoria: cat.id,
      categoriaEtiqueta: cat.etiqueta,
      vista: detectarVistaPorCoordenadas(x, y),
      x,
      y,
      tamano,
      observacion: '',
      creadoEn: new Date().toISOString(),
    };

    state.marcas = [...state.marcas, nuevaMarca];
    state.marcaSeleccionadaId = nuevaMarca.id;
    renderMarkers();
    safeInvoke('OnMarcaAgregada', nuevaMarca);
  }

  function handleDiagramCancel(e) {
    if (punteroActivoDiagrama !== e.pointerId) return;
    limpiarAnimacionCrecimiento();
  }

  function handleContextMenu(e) {
    e.preventDefault();
  }

  containerEl.addEventListener('pointerdown', handleDiagramPointerDown);
  containerEl.addEventListener('pointerup', handleDiagramPointerUp);
  containerEl.addEventListener('pointercancel', handleDiagramCancel);
  containerEl.addEventListener('lostpointercapture', handleDiagramCancel);
  containerEl.addEventListener('contextmenu', handleContextMenu);

  renderSvg();
  syncReadonlyState();
  renderMarkers();

  return {
    actualizarEstado(nextState = {}) {
      if (disposed) return;

      const modeloCambio = nextState.modeloId && nextState.modeloId !== state.modeloId;
      if (nextState.modeloId) {
        state.modeloId = nextState.modeloId;
      }
      if (nextState.categoriaActiva) {
        state.categoriaActiva = nextState.categoriaActiva;
      }
      if (typeof nextState.soloLectura === 'boolean') {
        if (nextState.soloLectura !== state.soloLectura) {
          limpiarAnimacionCrecimiento();
          limpiarTimerPulsacionLarga();
          state.marcaParaEliminarId = null;
        }
        state.soloLectura = nextState.soloLectura;
      }
      if ('marcaSeleccionadaId' in nextState) {
        state.marcaSeleccionadaId = nextState.marcaSeleccionadaId;
      }
      if (Array.isArray(nextState.marcas)) {
        state.marcas = [...nextState.marcas];
        if (
          state.marcaParaEliminarId &&
          !state.marcas.some((m) => m.id === state.marcaParaEliminarId)
        ) {
          state.marcaParaEliminarId = null;
        }
      }

      if (modeloCambio) {
        renderSvg();
      }
      syncReadonlyState();
      renderMarkers();
    },

    scrollListaItem(elementId) {
      if (disposed || !elementId) return;
      const el = document.getElementById(elementId);
      if (el && typeof el.scrollIntoView === 'function') {
        el.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
      }
    },

    dispose() {
      if (disposed) return;
      disposed = true;
      limpiarAnimacionCrecimiento();
      limpiarTimerPulsacionLarga();
      containerEl.removeEventListener('pointerdown', handleDiagramPointerDown);
      containerEl.removeEventListener('pointerup', handleDiagramPointerUp);
      containerEl.removeEventListener('pointercancel', handleDiagramCancel);
      containerEl.removeEventListener('lostpointercapture', handleDiagramCancel);
      containerEl.removeEventListener('contextmenu', handleContextMenu);
      containerEl.innerHTML = '';
    },
  };
}

export async function copiarTexto(texto) {
  if (typeof navigator === 'undefined' || !navigator.clipboard) {
    return false;
  }
  try {
    await navigator.clipboard.writeText(texto || '');
    return true;
  } catch {
    return false;
  }
}
