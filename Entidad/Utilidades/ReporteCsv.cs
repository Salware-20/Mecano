using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Mecano.Entidad.DTOs.Reportes;

namespace Mecano.Entidad.Utilidades
{
    /// <summary>
    /// Genera el CSV del reporte financiero. Usa punto y coma como separador
    /// (Excel en configuración regional española) y UTF-8 con BOM para que las
    /// tildes se vean bien al abrir el archivo.
    /// </summary>
    public static class ReporteCsv
    {
        private const char Separador = ';';
        private static readonly CultureInfo CulturaCr = CultureInfo.GetCultureInfo("es-CR");

        private const string Encabezado =
            "CitaId;Fecha;HoraInicio;HoraFin;Cliente;Vehiculo;Placa;Servicio;Mecanicos;Estado;PrecioAcordado;" +
            "Repuestos;RepuestosCobrados;CostoRepuestos;TotalFacturado;UtilidadBruta";

        public static string Generar(IEnumerable<CitaReporteDTO> citas)
        {
            var sb = new StringBuilder();
            sb.Append('\uFEFF'); // BOM: Excel reconoce UTF-8 y muestra tildes.
            sb.AppendLine(Encabezado);

            foreach (var cita in citas)
            {
                sb.Append(cita.CitaId.ToString(CultureInfo.InvariantCulture)).Append(Separador);
                sb.Append(cita.Fecha.ToString("dd/MM/yyyy", CulturaCr)).Append(Separador);
                sb.Append(cita.HoraInicio.ToString("HH:mm", CulturaCr)).Append(Separador);
                sb.Append(cita.HoraFin.ToString("HH:mm", CulturaCr)).Append(Separador);
                sb.Append(Escape(cita.ClienteNombre)).Append(Separador);
                sb.Append(Escape(cita.VehiculoDescripcion)).Append(Separador);
                sb.Append(Escape(cita.VehiculoPlaca)).Append(Separador);
                sb.Append(Escape(cita.ServicioNombre)).Append(Separador);
                sb.Append(Escape(cita.MecanicosNombres)).Append(Separador);
                sb.Append(Escape(Formatos.NombreEstado(cita.Estado))).Append(Separador);
                sb.Append(cita.PrecioAcordado.ToString("0.00", CulturaCr)).Append(Separador);
                sb.Append(Escape(cita.RepuestosDetalle)).Append(Separador);
                sb.Append(cita.RepuestosCobrados.ToString("0.00", CulturaCr)).Append(Separador);
                sb.Append(cita.CostoRepuestos.ToString("0.00", CulturaCr)).Append(Separador);
                sb.Append(cita.TotalFacturado.ToString("0.00", CulturaCr)).Append(Separador);
                sb.Append(cita.UtilidadBruta.ToString("0.00", CulturaCr)).AppendLine();
            }

            return sb.ToString();
        }

        private static string Escape(string? valor)
        {
            var texto = valor ?? string.Empty;

            // Mitiga inyección de fórmulas al abrir el CSV en Excel.
            if (texto.Length > 0 && texto[0] is '=' or '+' or '-' or '@')
                texto = "'" + texto;

            if (texto.Contains(Separador) || texto.Contains('"') ||
                texto.Contains('\r') || texto.Contains('\n'))
            {
                texto = "\"" + texto.Replace("\"", "\"\"") + "\"";
            }

            return texto;
        }
    }
}
