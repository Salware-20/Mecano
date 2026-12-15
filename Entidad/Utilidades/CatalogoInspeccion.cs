using System;
using System.Collections.Generic;
using System.Linq;
using Mecano.Entidad.Clases;

namespace Mecano.Entidad.Utilidades
{
    public sealed record ModeloCarroceriaInfo(string Id, string Etiqueta);

    public sealed record CategoriaAveriaInfo(
        string Id,
        string Etiqueta,
        string Codigo,
        string Color,
        string Fondo,
        string Borde,
        string Descripcion);

    public sealed record NivelCombustibleInfo(int Porcentaje, string Etiqueta);

    public sealed record ItemInteriorPlantilla(string Clave, string Etiqueta);

    /// <summary>
    /// Catálogo canónico compartido entre la UI, el servicio de persistencia y
    /// las pruebas para modelos de carrocería, categorías de avería, niveles de
    /// combustible, checklist interior y detección de vista por cuadrantes.
    /// </summary>
    public static class CatalogoInspeccion
    {
        public const string ModeloPorDefecto = "sedan";
        public const decimal TamanoMinimo = 2.6m;
        public const decimal TamanoMaximo = 18.0m;

        public static readonly IReadOnlyList<ModeloCarroceriaInfo> ModelosVehiculo = new[]
        {
            new ModeloCarroceriaInfo("sedan", "Sedán"),
            new ModeloCarroceriaInfo("hatchback", "Hatchback"),
            new ModeloCarroceriaInfo("cupe", "Cupé"),
            new ModeloCarroceriaInfo("descapotable", "Descapotable"),
            new ModeloCarroceriaInfo("crossover", "Crossover"),
            new ModeloCarroceriaInfo("suv", "SUV"),
            new ModeloCarroceriaInfo("pickup", "Pick-up"),
            new ModeloCarroceriaInfo("minivan", "Minivan"),
            new ModeloCarroceriaInfo("furgoneta", "Furgoneta")
        };

        public static readonly IReadOnlyList<CategoriaAveriaInfo> CategoriasAveria = new[]
        {
            new CategoriaAveriaInfo("golpe", "Golpe", "G", "#b45309", "rgba(217, 119, 6, 0.24)", "#b45309", "Abolladura o hundimiento en lámina o defensa"),
            new CategoriaAveriaInfo("rayon", "Rayón", "R", "#1d4ed8", "rgba(37, 99, 235, 0.22)", "#1d4ed8", "Desgaste superficial, tallón o corte en pintura"),
            new CategoriaAveriaInfo("faltante", "Faltante", "FA", "#334155", "rgba(71, 85, 105, 0.24)", "#334155", "Pieza ausente, moldura, tapón o accesorio"),
            new CategoriaAveriaInfo("fuga", "Fuga", "FU", "#0f766e", "rgba(13, 148, 136, 0.24)", "#0f766e", "Escurrimiento de aceite, refrigerante o fluido"),
            new CategoriaAveriaInfo("fractura", "Fractura", "FR", "#b91c1c", "rgba(220, 38, 38, 0.24)", "#b91c1c", "Grieta o rotura en cristal, mica o plástico")
        };

        public static readonly IReadOnlyList<NivelCombustibleInfo> NivelesCombustibleRapidos = new[]
        {
            new NivelCombustibleInfo(0, "E"),
            new NivelCombustibleInfo(25, "1/4"),
            new NivelCombustibleInfo(50, "1/2"),
            new NivelCombustibleInfo(75, "3/4"),
            new NivelCombustibleInfo(100, "F")
        };

        public static readonly IReadOnlyList<ItemInteriorPlantilla> ItemsInteriorBase = new[]
        {
            new ItemInteriorPlantilla("tablero_testigos", "Tablero y luces testigo"),
            new ItemInteriorPlantilla("aire_acondicionado", "Aire acondicionado / calefacción"),
            new ItemInteriorPlantilla("tapiceria_asientos", "Tapicería, asientos y cinturones"),
            new ItemInteriorPlantilla("audio_pantalla", "Radio, pantalla y controles"),
            new ItemInteriorPlantilla("vidrios_seguros", "Vidrios, espejos y seguros eléctricos"),
            new ItemInteriorPlantilla("kit_emergencia", "Llanta de repuesto, gata y kit de emergencia"),
            new ItemInteriorPlantilla("documentos_llaves", "Documentos de circulación y entrega de llaves")
        };

        private static readonly Dictionary<string, ModeloCarroceriaInfo> MapaModelos =
            ModelosVehiculo.ToDictionary(m => m.Id, StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, CategoriaAveriaInfo> MapaCategorias =
            CategoriasAveria.ToDictionary(c => c.Id, StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, ItemInteriorPlantilla> MapaItemsInterior =
            ItemsInteriorBase.ToDictionary(i => i.Clave, StringComparer.OrdinalIgnoreCase);

        public static bool EsModeloValido(string? modeloId) =>
            !string.IsNullOrWhiteSpace(modeloId) && MapaModelos.ContainsKey(modeloId.Trim());

        public static string NormalizarModelo(string? modeloId) =>
            !string.IsNullOrWhiteSpace(modeloId) && MapaModelos.TryGetValue(modeloId.Trim(), out var info)
                ? info.Id
                : ModeloPorDefecto;

        public static string ObtenerEtiquetaModelo(string? modeloId) =>
            !string.IsNullOrWhiteSpace(modeloId) && MapaModelos.TryGetValue(modeloId.Trim(), out var info)
                ? info.Etiqueta
                : "Sedán";

        public static bool EsCategoriaValida(string? categoriaId) =>
            !string.IsNullOrWhiteSpace(categoriaId) && MapaCategorias.ContainsKey(categoriaId.Trim());

        public static CategoriaAveriaInfo ObtenerCategoria(string? categoriaId) =>
            !string.IsNullOrWhiteSpace(categoriaId) && MapaCategorias.TryGetValue(categoriaId.Trim(), out var info)
                ? info
                : CategoriasAveria[0];

        public static bool EsClaveInteriorValida(string? clave) =>
            !string.IsNullOrWhiteSpace(clave) && MapaItemsInterior.ContainsKey(clave.Trim());

        public static string ObtenerEtiquetaInterior(string? clave, string? fallback = null) =>
            !string.IsNullOrWhiteSpace(clave) && MapaItemsInterior.TryGetValue(clave.Trim(), out var item)
                ? item.Etiqueta
                : (string.IsNullOrWhiteSpace(fallback) ? "Ítem interior" : fallback.Trim());

        /// <summary>
        /// Determina la vista del plano SVG (viewBox 880x860) a partir de coordenadas porcentuales (0..100).
        /// Misma regla exacta de cuadrantes que el lienzo interactivo JS.
        /// </summary>
        public static string DetectarVistaPorCoordenadas(decimal xPct, decimal yPct)
        {
            if (yPct < 26m)
                return xPct < 50m ? "Frontal" : "Trasera";

            if (yPct < 53m)
                return "Superior";

            if (yPct < 76.5m)
                return "Lateral Izquierda";

            return "Lateral Derecha";
        }

        public static string FormatearEtiquetaCombustible(int porcentaje)
        {
            var clamped = Math.Clamp(porcentaje, 0, 100);
            foreach (var nivel in NivelesCombustibleRapidos)
            {
                if (Math.Abs(nivel.Porcentaje - clamped) <= 2)
                    return nivel.Etiqueta;
            }
            return $"{clamped}%";
        }

        public static string InferirCarroceriaDesdeTexto(string? textoModelo)
        {
            if (string.IsNullOrWhiteSpace(textoModelo))
                return ModeloPorDefecto;

            var t = textoModelo.Trim().ToLowerInvariant();
            if (t.Contains("pickup") || t.Contains("pick-up") || t.Contains("hilux") || t.Contains("ranger") || t.Contains("frontier") || t.Contains("tacoma") || t.Contains("amarok") || t.Contains("l200"))
                return "pickup";
            if (t.Contains("furgon") || t.Contains("van") && !t.Contains("minivan") || t.Contains("hiace") || t.Contains("sprinter") || t.Contains("transit"))
                return "furgoneta";
            if (t.Contains("minivan") || t.Contains("sienna") || t.Contains("odyssey") || t.Contains("carnival"))
                return "minivan";
            if (t.Contains("suv") || t.Contains("crv") || t.Contains("cr-v") || t.Contains("rav4") || t.Contains("tucson") || t.Contains("vitara") || t.Contains("fortuner") || t.Contains("prado") || t.Contains("sportage"))
                return "suv";
            if (t.Contains("crossover") || t.Contains("kicks") || t.Contains("hr-v") || t.Contains("hrv") || t.Contains("creta") || t.Contains("kona") || t.Contains("tracker"))
                return "crossover";
            if (t.Contains("hatch") || t.Contains("yaris") && t.Contains("hb") || t.Contains("swift") || t.Contains("golf") || t.Contains("picanto") || t.Contains("spark") || t.Contains("fit"))
                return "hatchback";
            if (t.Contains("descapot") || t.Contains("cabrio") || t.Contains("roadster") || t.Contains("convertible"))
                return "descapotable";
            if (t.Contains("cupe") || t.Contains("coupé") || t.Contains("coupe") || t.Contains("mustang") || t.Contains("camaro") || t.Contains("86"))
                return "cupe";

            return ModeloPorDefecto;
        }

        public static string NombreEstadoItem(EstadoItemInspeccion estado) => estado switch
        {
            EstadoItemInspeccion.Bueno => "Bueno",
            EstadoItemInspeccion.Observacion => "Observación",
            EstadoItemInspeccion.Malo => "Malo",
            EstadoItemInspeccion.NoAplica => "N/A",
            _ => estado.ToString()
        };

        public static string BadgeEstadoItem(EstadoItemInspeccion estado) => estado switch
        {
            EstadoItemInspeccion.Bueno => "bg-success-subtle text-success-emphasis border border-success-subtle",
            EstadoItemInspeccion.Observacion => "bg-warning-subtle text-warning-emphasis border border-warning-subtle",
            EstadoItemInspeccion.Malo => "bg-danger-subtle text-danger-emphasis border border-danger-subtle",
            EstadoItemInspeccion.NoAplica => "bg-secondary-subtle text-secondary-emphasis border border-secondary-subtle",
            _ => "bg-secondary-subtle text-secondary-emphasis"
        };
    }
}
