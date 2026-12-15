using System.Globalization;
using System.Text;

namespace Mecano.Entidad.Utilidades;

/// <summary>
/// Normalización de texto para los componentes de búsqueda de la interfaz.
/// Convierte a minúsculas, elimina los acentos (por descomposición Unicode) y
/// unifica los espacios para que «José Ángel» y «jose angel» coincidan.
/// </summary>
public static class TextoBusqueda
{
    /// <summary>
    /// Devuelve el texto listo para comparar: minúsculas, sin marcas diacríticas,
    /// con espacios simples y sin espacios al inicio ni al final.
    /// </summary>
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return string.Empty;

        var descompuesto = texto.Normalize(NormalizationForm.FormD);
        var resultado = new StringBuilder(descompuesto.Length);
        var espacioPendiente = false;

        foreach (var caracter in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caracter) == UnicodeCategory.NonSpacingMark)
                continue;

            if (char.IsWhiteSpace(caracter))
            {
                if (resultado.Length > 0)
                    espacioPendiente = true;

                continue;
            }

            if (espacioPendiente)
            {
                resultado.Append(' ');
                espacioPendiente = false;
            }

            resultado.Append(char.ToLowerInvariant(caracter));
        }

        return resultado.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>
    /// Normaliza la consulta y la divide en palabras. Una consulta vacía devuelve
    /// un arreglo vacío, que se interpreta como «mostrar todo».
    /// </summary>
    public static string[] ObtenerTerminos(string? consulta)
    {
        var normalizada = Normalizar(consulta);
        return normalizada.Length == 0
            ? Array.Empty<string>()
            : normalizada.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>
    /// Indica si todas las palabras de la consulta aparecen en el texto normalizado.
    /// No importa el orden: «angel jose» coincide con «jose angel».
    /// </summary>
    public static bool ContieneTodos(string textoNormalizado, IReadOnlyList<string> terminos)
    {
        if (terminos.Count == 0)
            return true;

        foreach (var termino in terminos)
        {
            if (!textoNormalizado.Contains(termino, StringComparison.Ordinal))
                return false;
        }

        return true;
    }
}
