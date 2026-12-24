using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Mecano.Data;
using Mecano.Entidad.Clases;
using Mecano.Entidad.DTOs.Repuestos;
using Mecano.Entidad.Utilidades;
using Mecano.Logica.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Mecano.Logica.Servicios
{
    public class CitaRepuestoService : ICitaRepuestoService
    {
        private readonly IDbContextFactory<MecanoDBContext> _factory;
        private readonly ILogger<CitaRepuestoService> _logger;
        private readonly IAuditoriaService _auditoria;

        public CitaRepuestoService(
            IDbContextFactory<MecanoDBContext> factory,
            ILogger<CitaRepuestoService> logger,
            IAuditoriaService auditoria)
        {
            _factory = factory;
            _logger = logger;
            _auditoria = auditoria;
        }

        public async Task<List<CitaRepuestoDTO>> ObtenerPorCitaAsync(int citaId)
        {
            await using var context = await _factory.CreateDbContextAsync();

            return await context.CitaRepuesto
                .AsNoTracking()
                .Where(cr => cr.CitaId == citaId)
                .OrderBy(cr => cr.Repuesto.Nombre)
                .Select(cr => new CitaRepuestoDTO
                {
                    Id = cr.CitaRepuestoId,
                    RepuestoId = cr.RepuestoId,
                    Nombre = cr.Repuesto.Nombre,
                    Codigo = cr.Repuesto.Codigo,
                    Cantidad = cr.Cantidad,
                    PrecioUnitario = cr.PrecioUnitario,
                    CostoUnitario = cr.CostoUnitario,
                    CobrarAlCliente = cr.CobrarAlCliente,
                    RepuestoActivo = cr.Repuesto.Activo,
                    StockActual = cr.Repuesto.Stock
                })
                .ToListAsync();
        }

        public async Task<CitaRepuestoDTO> AgregarAsync(int citaId, AgregarCitaRepuestoDTO dto)
        {
            if (dto.Cantidad <= 0)
                throw new InvalidOperationException("La cantidad debe ser al menos 1.");

            await using var context = await _factory.CreateDbContextAsync();
            await using var transaction = await context.Database.BeginTransactionAsync();

            try
            {
                var cita = await context.Cita
                    .AsNoTracking()
                    .Where(c => c.CitaId == citaId)
                    .Select(c => new { c.Estado, c.TallerId })
                    .FirstOrDefaultAsync();

                if (cita is null)
                    throw new InvalidOperationException($"La cita con ID {citaId} no existe.");

                ValidarCitaEditable(cita.Estado);

                var repuesto = await context.Repuesto
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r => r.RepuestoId == dto.RepuestoId);

                if (repuesto is null)
                    throw new InvalidOperationException($"El repuesto con ID {dto.RepuestoId} no existe.");

                if (!repuesto.Activo)
                    throw new InvalidOperationException($"El repuesto «{repuesto.Nombre}» está desactivado.");

                if (repuesto.TallerId != cita.TallerId)
                    throw new InvalidOperationException("El repuesto no pertenece al mismo taller de la cita.");

                var existente = await context.CitaRepuesto
                    .FirstOrDefaultAsync(cr => cr.CitaId == citaId && cr.RepuestoId == dto.RepuestoId);

                if (existente is not null)
                {
                    // Se acumula la cantidad en la misma línea y se conserva la
                    // instantánea de precio/costo original de la cita.
                    await DescontarStockAsync(context, repuesto, dto.Cantidad);

                    existente.Cantidad += dto.Cantidad;
                    existente.CobrarAlCliente = existente.CobrarAlCliente || dto.CobrarAlCliente;

                    await context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    await AuditarAsync(
                        "AGREGAR_REPUESTO_CITA",
                        citaId,
                        $"Cita #{citaId}: «{repuesto.Nombre}» +{dto.Cantidad} " +
                        $"(línea #{existente.CitaRepuestoId}, total {existente.Cantidad}).");

                    return Proyectar(existente, repuesto, Math.Max(0, repuesto.Stock - dto.Cantidad));
                }

                await DescontarStockAsync(context, repuesto, dto.Cantidad);

                var linea = new CitaRepuesto
                {
                    TallerId = cita.TallerId,
                    CitaId = citaId,
                    RepuestoId = repuesto.RepuestoId,
                    Cantidad = dto.Cantidad,
                    PrecioUnitario = repuesto.PrecioVenta,
                    CostoUnitario = repuesto.Costo,
                    CobrarAlCliente = dto.CobrarAlCliente
                };

                context.CitaRepuesto.Add(linea);
                await context.SaveChangesAsync();
                await transaction.CommitAsync();

                await AuditarAsync(
                    "AGREGAR_REPUESTO_CITA",
                    citaId,
                    $"Cita #{citaId}: «{repuesto.Nombre}» x{dto.Cantidad} agregado " +
                    $"(precio {Formatos.Moneda(repuesto.PrecioVenta)}, costo {Formatos.Moneda(repuesto.Costo)}, " +
                    $"cobrar al cliente: {(dto.CobrarAlCliente ? "sí" : "no")}).");

                return Proyectar(linea, repuesto, Math.Max(0, repuesto.Stock - dto.Cantidad));
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> ActualizarCantidadAsync(int citaId, int citaRepuestoId, int nuevaCantidad)
        {
            if (nuevaCantidad <= 0)
                throw new InvalidOperationException("La cantidad debe ser al menos 1.");

            await using var context = await _factory.CreateDbContextAsync();
            await using var transaction = await context.Database.BeginTransactionAsync();

            try
            {
                var linea = await context.CitaRepuesto
                    .Include(cr => cr.Cita)
                    .Include(cr => cr.Repuesto)
                    .FirstOrDefaultAsync(cr => cr.CitaRepuestoId == citaRepuestoId && cr.CitaId == citaId);

                if (linea is null)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                ValidarCitaEditable(linea.Cita.Estado);

                var diferencia = nuevaCantidad - linea.Cantidad;
                if (diferencia == 0)
                {
                    await transaction.RollbackAsync();
                    return true;
                }

                if (diferencia > 0)
                {
                    if (!linea.Repuesto.Activo)
                        throw new InvalidOperationException($"El repuesto «{linea.Repuesto.Nombre}» está desactivado.");

                    await DescontarStockAsync(context, linea.Repuesto, diferencia);
                }
                else
                {
                    await DevolverStockAsync(context, linea.RepuestoId, -diferencia);
                }

                var cantidadAnterior = linea.Cantidad;
                linea.Cantidad = nuevaCantidad;

                await context.SaveChangesAsync();
                await transaction.CommitAsync();

                await AuditarAsync(
                    "ACTUALIZAR_CANTIDAD_REPUESTO_CITA",
                    citaId,
                    $"Cita #{citaId}: «{linea.Repuesto.Nombre}» {cantidadAnterior} → {nuevaCantidad} " +
                    $"(línea #{linea.CitaRepuestoId}).");

                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> ActualizarCobroAsync(int citaId, int citaRepuestoId, bool cobrarAlCliente)
        {
            await using var context = await _factory.CreateDbContextAsync();

            var linea = await context.CitaRepuesto
                .Include(cr => cr.Cita)
                .Include(cr => cr.Repuesto)
                .FirstOrDefaultAsync(cr => cr.CitaRepuestoId == citaRepuestoId && cr.CitaId == citaId);

            if (linea is null)
                return false;

            ValidarCitaEditable(linea.Cita.Estado);

            if (linea.CobrarAlCliente == cobrarAlCliente)
                return true;

            linea.CobrarAlCliente = cobrarAlCliente;
            await context.SaveChangesAsync();

            await AuditarAsync(
                "ACTUALIZAR_COBRO_REPUESTO_CITA",
                citaId,
                $"Cita #{citaId}: «{linea.Repuesto.Nombre}» x{linea.Cantidad} " +
                $"{(cobrarAlCliente ? "se cobra" : "no se cobra")} al cliente " +
                $"(subtotal {Formatos.Moneda(linea.Subtotal)}).");

            return true;
        }

        public async Task<bool> QuitarAsync(int citaId, int citaRepuestoId)
        {
            await using var context = await _factory.CreateDbContextAsync();
            await using var transaction = await context.Database.BeginTransactionAsync();

            try
            {
                var linea = await context.CitaRepuesto
                    .Include(cr => cr.Cita)
                    .Include(cr => cr.Repuesto)
                    .FirstOrDefaultAsync(cr => cr.CitaRepuestoId == citaRepuestoId && cr.CitaId == citaId);

                if (linea is null)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                ValidarCitaEditable(linea.Cita.Estado);

                await DevolverStockAsync(context, linea.RepuestoId, linea.Cantidad);

                var nombre = linea.Repuesto.Nombre;
                var cantidad = linea.Cantidad;

                context.CitaRepuesto.Remove(linea);
                await context.SaveChangesAsync();
                await transaction.CommitAsync();

                await AuditarAsync(
                    "QUITAR_REPUESTO_CITA",
                    citaId,
                    $"Cita #{citaId}: «{nombre}» x{cantidad} retirado; stock devuelto.");

                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        /// <summary>
        /// Descuenta stock con una condición en la misma sentencia. Si otra operación
        /// consumió las existencias entre la lectura y la escritura, no se actualiza
        /// ninguna fila y se informa el faltante.
        /// </summary>
        private static async Task DescontarStockAsync(MecanoDBContext context, Repuesto repuesto, int cantidad)
        {
            var afectadas = await context.Repuesto
                .Where(r => r.RepuestoId == repuesto.RepuestoId && r.Activo && r.Stock >= cantidad)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Stock, r => r.Stock - cantidad));

            if (afectadas == 0)
            {
                throw new InvalidOperationException(
                    $"No hay stock suficiente de «{repuesto.Nombre}»: " +
                    $"se necesitan {cantidad} y el stock actual es {repuesto.Stock}.");
            }
        }

        private static Task DevolverStockAsync(MecanoDBContext context, int repuestoId, int cantidad) =>
            context.Repuesto
                .Where(r => r.RepuestoId == repuestoId)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Stock, r => r.Stock + cantidad));

        private static void ValidarCitaEditable(EstadoCita estado)
        {
            if (estado is EstadoCita.Cancelado or EstadoCita.Finalizado)
            {
                throw new InvalidOperationException(
                    "No se pueden modificar los repuestos de una cita cancelada o finalizada.");
            }
        }

        private Task AuditarAsync(string accion, int citaId, string detalles) =>
            _auditoria.RegistrarAsync(accion, "Cita", citaId.ToString(), detalles);

        private static CitaRepuestoDTO Proyectar(CitaRepuesto linea, Repuesto repuesto, int stockActual) => new()
        {
            Id = linea.CitaRepuestoId,
            RepuestoId = repuesto.RepuestoId,
            Nombre = repuesto.Nombre,
            Codigo = repuesto.Codigo,
            Cantidad = linea.Cantidad,
            PrecioUnitario = linea.PrecioUnitario,
            CostoUnitario = linea.CostoUnitario,
            CobrarAlCliente = linea.CobrarAlCliente,
            RepuestoActivo = repuesto.Activo,
            StockActual = stockActual
        };
    }
}
