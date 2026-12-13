window.mecanoDescargas = {
    /**
     * Descarga un texto como archivo usando un blob temporal.
     * @param {string} nombre Nombre sugerido del archivo.
     * @param {string} contenido Texto completo del archivo.
     * @param {string} tipoMime Tipo MIME (por ejemplo, "text/csv;charset=utf-8").
     */
    descargarTexto: function (nombre, contenido, tipoMime) {
        const blob = new Blob([contenido], { type: tipoMime || 'text/plain;charset=utf-8' });
        const url = URL.createObjectURL(blob);
        const enlace = document.createElement('a');
        enlace.href = url;
        enlace.download = nombre || 'descarga.txt';
        enlace.style.display = 'none';
        document.body.appendChild(enlace);
        enlace.click();
        enlace.remove();
        setTimeout(function () { URL.revokeObjectURL(url); }, 1000);
    }
};
