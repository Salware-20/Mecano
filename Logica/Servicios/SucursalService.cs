using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Mecano.Data;
using Mecano.Entidad.Clases;
using Mecano.Entidad.DTOs.Sucursal;
using Mecano.Entidad.Utilidades;
using Mecano.Logica.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Mecano.Logica.Servicios
{
    /// <summary>
    /// Gestión de sucursales del taller actual. La sucursal principal es la base
    /// implícita del taller y las adicionales son opcionales. El cierre es baja
    /// lógica: las citas históricas conservan su sucursal y no se reasignan.
    /// </summary>
    public class SucursalService : ISucursalService
    {
        private readonly IDbContextFactory<MecanoDBContext> _factory;
        private readonly ITallerContext _tallerContext;
        private readonly IAuditoriaService _auditoria;
        private readonly ILogger<SucursalService> _logger;

        public SucursalService(
            IDbContextFactory<MecanoDBContext> factory,
            ITallerContext tallerContext,
            IAuditoriaService auditoria,
            ILogger<SucursalService> logger)
        {
            _factory = factory;
            _tallerContext = tallerContext;
            _auditoria = auditoria;
            _logger = logger;
        }

        private int TallerRequerido =>
            _tallerContext.TallerId
            ?? throw new InvalidOperationException("La operación requiere una sesión de taller.");

        public async Task<List<SucursalDTO>> ListarAsync(bool incluirInactivas = true)
        {
            await using var context = await _factory.CreateDbContextAsync();
            return await Query(context)
                .Where(s => incluirInactivas || s.Activa)
                .OrderByDescending(s => s.EsPrincipal)
                .ThenBy(s => s.Nombre)
                .Select(Proyeccion)
                .ToListAsync();
        }

        public async Task<List<SucursalDTO>> ListarActivasAsync()
        {
            await using var context = await _factory.CreateDbContextAsync();
            return await Query(context)
                .Where(s => s.Activa)
                .OrderByDescending(s => s.EsPrincipal)
                .ThenBy(s => s.Nombre)
                .Select(Proyeccion)
                .ToListAsync();
        }

        public async Task<SucursalDTO?> ObtenerPorIdAsync(int id)
        {
            await using var context = await _factory.CreateDbContextAsync();
            return await Query(context)
                .Where(s => s.SucursalId == id)
                .Select(Proyeccion)
                .FirstOrDefaultAsync();
        }

        public async Task<SucursalDTO> ObtenerOPrincipalAsync()
        {
            await using var context = await _factory.CreateDbContextAsync();

            var sucursales = await context.Sucursales.AsNoTracking().ToListAsync();

            if (sucursales.Count == 0)
            {
                var tallerId = TallerRequerido;
                var principal = new Sucursal
                {
                    TallerId = tallerId,
                    Nombre = "Sucursal Principal",
                    EsPrincipal = true,
                    Activa = true,
                    FechaCreacion = DateTime.Now
                };
                context.Sucursales.Add(principal);
                await context.SaveChangesAsync();
                return ADto(principal);
            }

            var activa = sucursales.FirstOrDefault(s => s.EsPrincipal && s.Activa)
                ?? sucursales.FirstOrDefault(s => s.Activa);

            if (activa is null)
                throw new InvalidOperationException("No hay sucursales activas para agendar citas.");

            return ADto(activa);
        }

        public async Task<int> CrearAsync(CrearSucursalDTO dto)
        {
            var tallerId = TallerRequerido;
            var nombre = (dto.Nombre ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(nombre))
                throw new InvalidOperationException("El nombre de la sucursal es obligatorio.");

            await using var context = await _factory.CreateDbContextAsync();

            bool existe = await context.Sucursales.AnyAsync(s =>
                s.TallerId == tallerId && s.Nombre.ToLower() == nombre.ToLower());
            if (existe)
                throw new InvalidOperationException($"Ya existe una sucursal llamada '{nombre}'.");

            var sucursal = new Sucursal
            {
                TallerId = tallerId,
                Nombre = nombre,
                Direccion = string.IsNullOrWhiteSpace(dto.Direccion) ? null : dto.Direccion.Trim(),
                Telefono = string.IsNullOrWhiteSpace(dto.Telefono) ? null : dto.Telefono.Trim(),
                EsPrincipal = false,
                Activa = true,
                FechaCreacion = DateTime.Now
            };

            context.Sucursales.Add(sucursal);
            await context.SaveChangesAsync();

            _logger.LogInformation("Sucursal {Nombre} creada en taller {TallerId}.", sucursal.Nombre, tallerId);
            await _auditoria.RegistrarAsync(
                "CREAR_SUCURSAL", "Sucursal", sucursal.SucursalId.ToString(),
                $"Sucursal '{sucursal.Nombre}' creada en el taller #{tallerId}.");

            return sucursal.SucursalId;
        }

        public async Task<bool> ActualizarAsync(ActualizarSucursalDTO dto)
        {
            await using var context = await _factory.CreateDbContextAsync();

            var sucursal = await context.Sucursales
                .FirstOrDefaultAsync(s => s.SucursalId == dto.SucursalId);
            if (sucursal is null)
                return false;

            var nombre = (dto.Nombre ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(nombre))
                throw new InvalidOperationException("El nombre de la sucursal es obligatorio.");

            bool duplicado = await context.Sucursales.AnyAsync(s =>
                s.TallerId == sucursal.TallerId &&
                s.SucursalId != sucursal.SucursalId &&
                s.Nombre.ToLower() == nombre.ToLower());
            if (duplicado)
                throw new InvalidOperationException($"Ya existe una sucursal llamada '{nombre}'.");

            sucursal.Nombre = nombre;
            sucursal.Direccion = string.IsNullOrWhiteSpace(dto.Direccion) ? null : dto.Direccion.Trim();
            sucursal.Telefono = string.IsNullOrWhiteSpace(dto.Telefono) ? null : dto.Telefono.Trim();

            await context.SaveChangesAsync();
            _logger.LogInformation("Sucursal {Id} actualizada.", sucursal.SucursalId);
            return true;
        }

        public async Task<bool> DesactivarAsync(int id)
        {
            await using var context = await _factory.CreateDbContextAsync();

            var sucursal = await context.Sucursales
                .FirstOrDefaultAsync(s => s.SucursalId == id);
            if (sucursal is null)
                return false;

            if (sucursal.EsPrincipal)
                throw new InvalidOperationException("La sucursal principal no se puede cerrar.");

            if (!sucursal.Activa)
                return true;

            sucursal.Activa = false;
            await context.SaveChangesAsync();

            _logger.LogInformation("Sucursal {Id} ({Nombre}) cerrada (baja lógica).", sucursal.SucursalId, sucursal.Nombre);
            await _auditoria.RegistrarAsync(
                "DESACTIVAR_SUCURSAL", "Sucursal", sucursal.SucursalId.ToString(),
                $"Sucursal #{sucursal.SucursalId} ({sucursal.Nombre}) cerrada. Sus citas históricas permanecen.");
            return true;
        }

        public async Task<bool> ReactivarAsync(int id)
        {
            await using var context = await _factory.CreateDbContextAsync();

            var sucursal = await context.Sucursales
                .FirstOrDefaultAsync(s => s.SucursalId == id);
            if (sucursal is null)
                return false;

            if (sucursal.Activa)
                return true;

            sucursal.Activa = true;
            await context.SaveChangesAsync();

            _logger.LogInformation("Sucursal {Id} ({Nombre}) reactivada.", sucursal.SucursalId, sucursal.Nombre);
            await _auditoria.RegistrarAsync(
                "REACTIVAR_SUCURSAL", "Sucursal", sucursal.SucursalId.ToString(),
                $"Sucursal #{sucursal.SucursalId} ({sucursal.Nombre}) reactivada.");
            return true;
        }

        private static IQueryable<Sucursal> Query(MecanoDBContext context) =>
            context.Sucursales.AsNoTracking();

        private static readonly System.Linq.Expressions.Expression<Func<Sucursal, SucursalDTO>> Proyeccion = s => new SucursalDTO
        {
            SucursalId = s.SucursalId,
            TallerId = s.TallerId,
            Nombre = s.Nombre,
            Direccion = s.Direccion,
            Telefono = s.Telefono,
            EsPrincipal = s.EsPrincipal,
            Activa = s.Activa,
            FechaCreacion = s.FechaCreacion
        };

        private static SucursalDTO ADto(Sucursal s) => new()
        {
            SucursalId = s.SucursalId,
            TallerId = s.TallerId,
            Nombre = s.Nombre,
            Direccion = s.Direccion,
            Telefono = s.Telefono,
            EsPrincipal = s.EsPrincipal,
            Activa = s.Activa,
            FechaCreacion = s.FechaCreacion
        };
    }
}
