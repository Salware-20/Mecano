const registros = new WeakMap();

/**
 * Registra los eventos que requieren DOM real: clic fuera del componente y
 * prevención del comportamiento por defecto de las teclas de navegación.
 */
export function registrar(raiz, entrada, referencia) {
    if (!raiz || !entrada || !referencia) {
        return;
    }

    destruir(raiz);

    const alPuntero = (evento) => {
        if (!raiz.contains(evento.target)) {
            referencia.invokeMethodAsync('CerrarPorClicFuera').catch(() => { });
        }
    };

    const alTecla = (evento) => {
        const abierto = entrada.getAttribute('aria-expanded') === 'true';
        const tecla = evento.key;
        const flecha = tecla === 'ArrowDown' || tecla === 'ArrowUp';
        const teclaDelMenu = abierto &&
            (tecla === 'Enter' || tecla === 'Escape' || tecla === 'Home' || tecla === 'End');

        // Las flechas se bloquean incluso con el menú cerrado para que el
        // desplegable se abra sin desplazar la página. Enter, Escape, Home y
        // End solo se bloquean con el menú abierto: así Enter sigue enviando
        // el formulario cuando el menú está cerrado.
        if (flecha || teclaDelMenu) {
            evento.preventDefault();
        }
    };

    document.addEventListener('pointerdown', alPuntero, true);
    entrada.addEventListener('keydown', alTecla);

    registros.set(raiz, { alPuntero, alTecla, entrada });
}

/** Quita los listeners de una instancia del selector. */
export function destruir(raiz) {
    const registro = registros.get(raiz);
    if (!registro) {
        return;
    }

    document.removeEventListener('pointerdown', registro.alPuntero, true);
    registro.entrada.removeEventListener('keydown', registro.alTecla);
    registros.delete(raiz);
}

/** Mantiene visible la opción activa al navegar con el teclado. */
export function asegurarVisible(raiz, indice) {
    const opcion = raiz?.querySelector(`[data-indice="${indice}"]`);
    opcion?.scrollIntoView({ block: 'nearest' });
}

/** Selecciona el texto del input al enfocar una opción ya elegida. */
export function seleccionarTexto(entrada) {
    entrada?.select();
}
