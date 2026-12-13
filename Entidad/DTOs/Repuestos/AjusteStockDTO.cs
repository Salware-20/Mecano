using System.ComponentModel.DataAnnotations;

namespace Mecano.Entidad.DTOs.Repuestos
{
    /// <summary>
    /// Ajuste manual de existencias. <see cref="Cantidad"/> es un delta con signo:
    /// positivo para entradas y negativo para salidas.
    /// </summary>
    public class AjusteStockDTO
    {
        public int RepuestoId { get; set; }

        [Range(-1000000, 1000000, ErrorMessage = "El ajuste está fuera de rango.")]
        public int Cantidad { get; set; }

        [Required(ErrorMessage = "Indique el motivo del ajuste.")]
        [StringLength(200, MinimumLength = 3, ErrorMessage = "El motivo debe tener entre 3 y 200 caracteres.")]
        public string Motivo { get; set; } = string.Empty;
    }
}
