using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Mecano.Data;
using Mecano.Entidad.Clases;
using Mecano.Entidad.Constantes;
using Mecano.Entidad.DTOs.Repuestos;
using Mecano.Entidad.Utilidades;
using Mecano.Logica.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Mecano.Logica.Servicios
{
    public class RepuestoService : IRepuestoService
    {
        private readonly IDbContextFactory<MecanoDBContext> _factory;
        private readonly ILogger<RepuestoService> _logger;
        private readonly IAuditoriaService _auditoria;
        private readonly ITallerContext? _tallerContext;

        public RepuestoService(
            IDbContextFactory<MecanoDBContext> factory,
            ILogger<RepuestoService> logger,
            IAuditoriaService auditoria,
            ITallerContext? tallerContext = null)
        {
            _factory = factory;
            _logger = logger;
            _auditoria = auditoria;
            _tallerContext = tallerContext;
        }

        private int TallerRequerido =>
            _tallerContext?.TallerId
            ?? throw new InvalidOperationException("La operación requiere una sesión de taller.");

        public async Task<List<RepuestoDTO>> ObtenerTodosAsync(
            FiltroActivo filtro = FiltroActivo.Activos,
            string? termino = null,
            bool soloBajoStock = false)
        {
            await using var context = await _factory.CreateDbContextAsync();
            var query = context.Repuesto.AsNoTracking();

            query = filtro switch
            {
                FiltroActivo.Activos => query.Where(r => r.Activo),
                FiltroActivo.Inactivos => query.Where(r => !r.Activo),
                _ => query
            };

            if (soloBajoStock)
                query = query.Where(r => r.Stock <= r.StockMinimo);

            if (!string.IsNullOrWhiteSpace(termino))
            {
                var patron = $"%{termino.Trim()}%";
                query = query.Where(r =>
                    EF.Functions.ILike(r.Nombre, patron) ||
                    (r.Codigo != null && EF.Functions.ILike(r.Codigo, patron)));
            }

            return await query
                .OrderBy(r => r.Nombre)
                .Select(r => new RepuestoDTO
                {
                    Id = r.RepuestoId,
                    Nombre = r.Nombre,
                    Codigo = r.Codigo,
                    Descripcion = r.Descripcion,
                    Costo = r.Costo,
                    PrecioVenta = r.PrecioVenta,
                    Stock = r.Stock,
                    StockMinimo = r.StockMinimo,
                    Activo = r.Activo
                })
                .ToListAsync();
        }

        public async Task<List<RepuestoDTO>> ObtenerDisponiblesAsync()
        {
            await using var context = await _factory.CreateDbContextAsync();

            return await context.Repuesto
                .AsNoTracking()
                .Where(r => r.Activo && r.Stock > 0)
                .OrderBy(r => r.Nombre)
                .Select(r => new RepuestoDTO
                {
                    Id = r.RepuestoId,
                    Nombre = r.Nombre,
                    Codigo = r.Codigo,
                    Descripcion = r.Descripcion,
                    Costo = r.Costo,
                    PrecioVenta = r.PrecioVenta,
                    Stock = r.Stock,
                    StockMinimo = r.StockMinimo,
                    Activo = r.Activo
                })
                .ToListAsync();
        }

        public async Task<RepuestoDTO?> ObtenerPorIdAsync(int id)
        {
            await using var context = await _factory.CreateDbContextAsync();

            return await context.Repuesto
                .AsNoTracking()
                .Where(r => r.RepuestoId == id)
                .Select(r => new RepuestoDTO
                {
                    Id = r.RepuestoId,
                    Nombre = r.Nombre,
                    Codigo = r.Codigo,
                    Descripcion = r.Descripcion,
                    Costo = r.Costo,
                    PrecioVenta = r.PrecioVenta,
                    Stock = r.Stock,
                    StockMinimo = r.StockMinimo,
                    Activo = r.Activo
                })
                .FirstOrDefaultAsync();
        }

        public async Task<int> CrearAsync(CrearRepuestoDTO dto)
        {
            await using var context = await _factory.CreateDbContextAsync();
            var tallerId = TallerRequerido;

            var nombre = dto.Nombre?.Trim() ?? string.Empty;
            var codigo = NormalizarCodigo(dto.Codigo);
            ValidarMontos(dto.Costo, dto.PrecioVenta, dto.StockInicial, dto.StockMinimo);

            if (string.IsNullOrWhiteSpace(nombre))
                throw new InvalidOperationException("El nombre del repuesto es obligatorio.");

            if (codigo is not null && await context.Repuesto.AnyAsync(r => r.Codigo == codigo))
                throw new InvalidOperationException($"Ya existe un repuesto con el código '{codigo}'.");

            var nuevo = new Repuesto
            {
                TallerId = tallerId,
                Nombre = nombre,
                Codigo = codigo,
                Descripcion = string.IsNullOrWhiteSpace(dto.Descripcion) ? null : dto.Descripcion.Trim(),
                Costo = dto.Costo,
                PrecioVenta = dto.PrecioVenta,
                Stock = dto.StockInicial,
                StockMinimo = dto.StockMinimo,
                Activo = true
            };

            context.Repuesto.Add(nuevo);
            await context.SaveChangesAsync();

            _logger.LogInformation("Repuesto {Id} creado: {Nombre} ({Codigo}), stock {Stock}.",
                nuevo.RepuestoId, nuevo.Nombre, nuevo.Codigo ?? "sin código", nuevo.Stock);

            await _auditoria.RegistrarAsync(
                "CREAR_REPUESTO",
                "Repuesto",
                nuevo.RepuestoId.ToString(),
                $"Repuesto #{nuevo.RepuestoId} ({nuevo.Nombre}) creado con stock {nuevo.Stock}, " +
                $"costo {Formatos.Moneda(nuevo.Costo)} y precio {Formatos.Moneda(nuevo.PrecioVenta)}.");

            return nuevo.RepuestoId;
        }

        public async Task<bool> ActualizarAsync(ActualizarRepuestoDTO dto)
        {
            await using var context = await _factory.CreateDbContextAsync();

            var repuesto = await context.Repuesto
                .FirstOrDefaultAsync(r => r.RepuestoId == dto.Id);
            if (repuesto is null)
                return false;

            var nombre = dto.Nombre?.Trim() ?? string.Empty;
            var codigo = NormalizarCodigo(dto.Codigo);
            ValidarMontos(dto.Costo, dto.PrecioVenta, repuesto.Stock, dto.StockMinimo);

            if (string.IsNullOrWhiteSpace(nombre))
                throw new InvalidOperationException("El nombre del repuesto es obligatorio.");

            if (codigo is not null &&
                await context.Repuesto.AnyAsync(r => r.Codigo == codigo && r.RepuestoId != dto.Id))
            {
                throw new InvalidOperationException($"Ya existe otro repuesto con el código '{codigo}'.");
            }

            var costoAnterior = repuesto.Costo;
            var precioAnterior = repuesto.PrecioVenta;

            repuesto.Nombre = nombre;
            repuesto.Codigo = codigo;
            repuesto.Descripcion = string.IsNullOrWhiteSpace(dto.Descripcion) ? null : dto.Descripcion.Trim();
            repuesto.Costo = dto.Costo;
            repuesto.PrecioVenta = dto.PrecioVenta;
            repuesto.StockMinimo = dto.StockMinimo;

            await context.SaveChangesAsync();

            await _auditoria.RegistrarAsync(
                "EDITAR_REPUESTO",
                "Repuesto",
                repuesto.RepuestoId.ToString(),
                $"Repuesto #{repuesto.RepuestoId} ({repuesto.Nombre}) editado: " +
                $"costo {Formatos.Moneda(costoAnterior)} → {Formatos.Moneda(repuesto.Costo)}; " +
                $"precio {Formatos.Moneda(precioAnterior)} → {Formatos.Moneda(repuesto.PrecioVenta)}; " +
                $"stock mínimo {dto.StockMinimo}.");

            return true;
        }

        public async Task<bool> DesactivarAsync(int id)
        {
            await using var context = await _factory.CreateDbContextAsync();

            var repuesto = await context.Repuesto
                .FirstOrDefaultAsync(r => r.RepuestoId == id);
            if (repuesto is null)
                return false;

            if (!repuesto.Activo)
                return true;

            repuesto.Activo = false;
            await context.SaveChangesAsync();

            await _auditoria.RegistrarAsync(
                "DESACTIVAR_REPUESTO",
                "Repuesto",
                repuesto.RepuestoId.ToString(),
                $"Repuesto #{repuesto.RepuestoId} ({repuesto.Nombre}) desactivado. " +
                $"Stock actual: {repuesto.Stock}.");

            return true;
        }

        public async Task<bool> ReactivarAsync(int id)
        {
            await using var context = await _factory.CreateDbContextAsync();

            var repuesto = await context.Repuesto
                .FirstOrDefaultAsync(r => r.RepuestoId == id);
            if (repuesto is null)
                return false;

            if (repuesto.Activo)
                return true;

            repuesto.Activo = true;
            await context.SaveChangesAsync();

            await _auditoria.RegistrarAsync(
                "REACTIVAR_REPUESTO",
                "Repuesto",
                repuesto.RepuestoId.ToString(),
                $"Repuesto #{repuesto.RepuestoId} ({repuesto.Nombre}) reactivado.");

            return true;
        }

        public async Task<int> AjustarStockAsync(AjusteStockDTO dto)
        {
            await using var context = await _factory.CreateDbContextAsync();

            if (dto.Cantidad == 0)
                throw new InvalidOperationException("El ajuste debe ser distinto de cero.");

            var motivo = dto.Motivo?.Trim() ?? string.Empty;
            if (motivo.Length < 3)
                throw new InvalidOperationException("Indique el motivo del ajuste de stock.");

            var repuesto = await context.Repuesto
                .AsNoTracking()
                .Where(r => r.RepuestoId == dto.RepuestoId)
                .Select(r => new { r.RepuestoId, r.Nombre, r.Stock })
                .FirstOrDefaultAsync();

            if (repuesto is null)
                throw new InvalidOperationException($"El repuesto con Id {dto.RepuestoId} no existe.");

            var delta = dto.Cantidad;

            // Actualización atómica: la condición impide que dos ajustes simultáneos
            // dejen el stock en negativo, sin depender de la lectura previa.
            var afectadas = await context.Repuesto
                .Where(r => r.RepuestoId == dto.RepuestoId && r.Stock + delta >= 0)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Stock, r => r.Stock + delta));

            if (afectadas == 0)
            {
                throw new InvalidOperationException(
                    $"El ajuste dejaría el stock de «{repuesto.Nombre}» en negativo " +
                    $"(stock actual: {repuesto.Stock}).");
            }

            var stockNuevo = await context.Repuesto
                .AsNoTracking()
                .Where(r => r.RepuestoId == dto.RepuestoId)
                .Select(r => r.Stock)
                .FirstAsync();

            await _auditoria.RegistrarAsync(
                "AJUSTAR_STOCK_REPUESTO",
                "Repuesto",
                dto.RepuestoId.ToString(),
                $"Repuesto #{dto.RepuestoId} ({repuesto.Nombre}): ajuste {delta:+#;-#;0} " +
                $"({repuesto.Stock} → {stockNuevo}). Motivo: {motivo}.");

            return stockNuevo;
        }

        private static string? NormalizarCodigo(string? codigo) =>
            string.IsNullOrWhiteSpace(codigo) ? null : codigo.Trim().ToUpperInvariant();

        private static void ValidarMontos(decimal costo, decimal precio, int stock, int stockMinimo)
        {
            if (costo < 0)
                throw new InvalidOperationException("El costo no puede ser negativo.");

            if (precio < 0)
                throw new InvalidOperationException("El precio de venta no puede ser negativo.");

            if (stock < 0)
                throw new InvalidOperationException("El stock no puede ser negativo.");

            if (stockMinimo < 0)
                throw new InvalidOperationException("El stock mínimo no puede ser negativo.");
        }
    }
}
