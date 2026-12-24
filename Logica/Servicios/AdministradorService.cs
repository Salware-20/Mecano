using Mecano.Data;
using Mecano.Entidad.Clases;
using Mecano.Entidad.DTOs.Administrador;
using Mecano.Entidad.DTOs.Perfil;
using Mecano.Entidad.Utilidades;
using Mecano.Logica.Interfaces;
using Mecano.Logica.Utilidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Mecano.Logica.Servicios;

/// <summary>
/// Servicio de administradores: perfil del administrador autenticado y gestión
/// del staff por parte del Admin Global. El correo de acceso del staff se compone
/// como <c>alias@mecano.cr</c>; el correo de notificaciones es personal y solo se
/// escribe desde /perfil. La verificación de contraseña reutiliza
/// <see cref="PasswordHasher"/> — fuente única de verdad del algoritmo — y admite
/// el formato legado en texto plano con el mismo criterio que
/// <c>AuthServices.VerifyPassword</c>.
/// </summary>
public class AdministradorService : IAdministradorService
{
    private readonly IDbContextFactory<MecanoDBContext> _factory;
    private readonly ILogger<AdministradorService> _logger;
    private readonly IAuditoriaService _auditoria;
    private readonly ITallerContext? _tallerContext;

    public AdministradorService(
        IDbContextFactory<MecanoDBContext> factory,
        ILogger<AdministradorService> logger,
        IAuditoriaService auditoria,
        ITallerContext? tallerContext = null)
    {
        _factory   = factory;
        _logger    = logger;
        _auditoria = auditoria;
        _tallerContext = tallerContext;
    }

    private int TallerRequerido =>
        _tallerContext?.TallerId
        ?? throw new InvalidOperationException("La operación requiere una sesión de taller.");

    /// <summary>
    /// Normaliza y valida el teléfono del administrador con el mismo invariante
    /// que Cliente y Mecánico: se guarda solo con dígitos y debe tener exactamente
    /// <see cref="Formatos.LargoTelefono"/> dígitos. El teléfono es obligatorio.
    /// </summary>
    private static string NormalizarTelefono(string? telefono)
    {
        var tel = Formatos.SoloDigitos(telefono);
        if (tel.Length != Formatos.LargoTelefono)
            throw new InvalidOperationException(
                $"El teléfono debe tener exactamente {Formatos.LargoTelefono} dígitos.");

        return tel;
    }

    public async Task<PerfilAdminDTO?> ObtenerPerfilAsync(int adminId)
    {
        await using var context = await _factory.CreateDbContextAsync();

        return await context.Administradors
            .AsNoTracking()
            .Where(a => a.AdministradorId == adminId)
            .Select(a => new PerfilAdminDTO
            {
                Id                   = a.AdministradorId,
                Nombre               = a.Nombre,
                Cedula               = a.Cedula,
                TipoIdentificacion   = a.TipoIdentificacion,
                Telefono             = a.Telefono,
                Correo               = a.Email,
                CorreoNotificaciones = a.CorreoNotificaciones
            })
            .FirstOrDefaultAsync();
    }

    public async Task<bool> ActualizarPerfilAsync(int adminId, ActualizarPerfilAdminDTO dto)
    {
        await using var context = await _factory.CreateDbContextAsync();

        var admin = await context.Administradors
            .FirstOrDefaultAsync(a => a.AdministradorId == adminId);
        if (admin is null) return false;

        var nombre = dto.Nombre.Trim();
        var cedula = Formatos.NormalizarIdentificacion(dto.Cedula, dto.TipoIdentificacion);
        var telefono = NormalizarTelefono(dto.Telefono);

        var correo = string.IsNullOrWhiteSpace(dto.CorreoNotificaciones)
            ? null
            : dto.CorreoNotificaciones.Trim();

        if (correo is not null)
        {
            var correoNormalizado = correo.ToLowerInvariant();
            bool duplicado = await context.Administradors.IgnoreQueryFilters().AnyAsync(a =>
                a.AdministradorId != adminId &&
                a.CorreoNotificaciones != null &&
                a.CorreoNotificaciones.ToLower() == correoNormalizado);

            if (duplicado)
                throw new InvalidOperationException(
                    $"El correo de notificaciones '{correo}' ya está en uso por otro administrador.");
        }

        admin.Nombre               = nombre;
        admin.Cedula               = cedula;
        admin.TipoIdentificacion   = dto.TipoIdentificacion;
        admin.Telefono             = telefono;
        admin.CorreoNotificaciones = correo;
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> CambiarPasswordAsync(int adminId, CambiarPasswordDTO dto)
    {
        await using var context = await _factory.CreateDbContextAsync();

        var admin = await context.Administradors
            .FirstOrDefaultAsync(a => a.AdministradorId == adminId);
        if (admin is null) return false;

        if (string.IsNullOrWhiteSpace(dto.NuevaPassword))
            throw new InvalidOperationException("La nueva contraseña es obligatoria.");

        if (!CoincidePassword(dto.PasswordActual, admin.HashPassword))
            throw new InvalidOperationException("La contraseña actual no es correcta.");

        if (dto.NuevaPassword == dto.PasswordActual)
            throw new InvalidOperationException("La nueva contraseña debe ser diferente a la actual.");

        admin.HashPassword = PasswordHasher.Hash(dto.NuevaPassword);
        await context.SaveChangesAsync();

        _logger.LogInformation("Contraseña actualizada para el administrador {AdminId}.", adminId);
        return true;
    }

    /// <summary>
    /// Verifica la contraseña contra el hash almacenado con el mismo criterio que
    /// <c>AuthServices.VerifyPassword</c>: PBKDF2 cuando el hash contiene '$';
    /// comparación directa cuando es el formato legado en texto plano.
    /// </summary>
    private static bool CoincidePassword(string password, string hash)
    {
        if (string.IsNullOrWhiteSpace(hash)) return false;
        return hash.Contains('$') ? PasswordHasher.Verify(password, hash) : password == hash;
    }

    public async Task<List<AdministradorListaDTO>> ListarAsync(bool incluirInactivos = true)
    {
        await using var context = await _factory.CreateDbContextAsync();

        var query = context.Administradors.AsNoTracking();
        if (!incluirInactivos)
            query = query.Where(a => a.Activo);

        return await query
            .OrderByDescending(a => a.EsAdminGlobal)
            .ThenByDescending(a => a.EsDueno)
            .ThenBy(a => a.Nombre)
            .Select(a => new AdministradorListaDTO
            {
                AdministradorId = a.AdministradorId,
                Nombre = a.Nombre,
                Email = a.Email,
                Cedula = a.Cedula,
                TipoIdentificacion = a.TipoIdentificacion,
                Telefono = a.Telefono,
                Activo = a.Activo,
                EsAdminGlobal = a.EsAdminGlobal,
                EsDueno = a.EsDueno,
                TallerId = a.TallerId,
                TallerNombre = a.Taller != null ? a.Taller.Nombre : null
            })
            .ToListAsync();
    }

    public async Task<AdministradorListaDTO?> ObtenerPorIdAsync(int adminId)
    {
        await using var context = await _factory.CreateDbContextAsync();

        return await context.Administradors
            .AsNoTracking()
            .Where(a => a.AdministradorId == adminId)
            .Select(a => new AdministradorListaDTO
            {
                AdministradorId = a.AdministradorId,
                Nombre = a.Nombre,
                Email = a.Email,
                Cedula = a.Cedula,
                TipoIdentificacion = a.TipoIdentificacion,
                Telefono = a.Telefono,
                Activo = a.Activo,
                EsAdminGlobal = a.EsAdminGlobal,
                EsDueno = a.EsDueno,
                TallerId = a.TallerId,
                TallerNombre = a.Taller != null ? a.Taller.Nombre : null
            })
            .FirstOrDefaultAsync();
    }

    public async Task<int> CrearAsync(CrearAdministradorDTO dto, int creadoPorId)
    {
        if (string.IsNullOrWhiteSpace(dto.Nombre))
            throw new InvalidOperationException("El nombre es obligatorio.");

        var alias = CorreoCorporativo.NormalizarYValidarAlias(dto.AliasCorreo);

        if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 6)
            throw new InvalidOperationException("La contraseña debe tener al menos 6 caracteres.");
        if (dto.Password != dto.ConfirmarPassword)
            throw new InvalidOperationException("Las contraseñas no coinciden.");

        var cedula = Formatos.NormalizarIdentificacion(dto.Cedula, dto.TipoIdentificacion);
        var telefono = NormalizarTelefono(dto.Telefono);

        var tallerId = TallerRequerido;

        await using var context = await _factory.CreateDbContextAsync();

        var email = CorreoCorporativo.Componer(alias);
        bool existeEmail = await context.Administradors.IgnoreQueryFilters().AnyAsync(a => a.Email.ToLower() == email)
            || await context.Mecanico.IgnoreQueryFilters().AnyAsync(m => m.Email.ToLower() == email);
        if (existeEmail)
            throw new InvalidOperationException("Ya existe un usuario con ese correo electrónico.");

        var admin = new Administrador
        {
            TallerId = tallerId,
            Nombre = dto.Nombre.Trim(),
            Email = email,
            Cedula = cedula,
            TipoIdentificacion = dto.TipoIdentificacion,
            Telefono = telefono,
            // El correo de notificaciones es personal: solo se configura desde /perfil.
            CorreoNotificaciones = null,
            HashPassword = PasswordHasher.Hash(dto.Password),
            Activo = true,
            EsAdminGlobal = false,
            EsDueno = false
        };

        context.Administradors.Add(admin);
        await context.SaveChangesAsync();

        _logger.LogInformation("Administrador {Email} creado por {CreadorId}.", admin.Email, creadoPorId);
        return admin.AdministradorId;
    }

    public async Task<bool> ActualizarAsync(ActualizarAdministradorDTO dto)
    {
        await using var context = await _factory.CreateDbContextAsync();

        var admin = await context.Administradors
            .FirstOrDefaultAsync(a => a.AdministradorId == dto.AdministradorId);
        if (admin is null) return false;

        var nombre = dto.Nombre.Trim();
        var cedula = Formatos.NormalizarIdentificacion(dto.Cedula, dto.TipoIdentificacion);
        var telefono = NormalizarTelefono(dto.Telefono);

        admin.Nombre = nombre;
        admin.Cedula = cedula;
        admin.TipoIdentificacion = dto.TipoIdentificacion;
        admin.Telefono = telefono;
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DesactivarAsync(int adminId, int solicitanteId)
    {
        await using var context = await _factory.CreateDbContextAsync();

        if (adminId == solicitanteId)
            throw new InvalidOperationException("No puede desactivar su propia cuenta.");

        var admin = await context.Administradors
            .FirstOrDefaultAsync(a => a.AdministradorId == adminId);
        if (admin is null) return false;
        if (admin.EsAdminGlobal)
            throw new InvalidOperationException("No se puede desactivar al administrador global.");
        if (admin.EsDueno)
            throw new InvalidOperationException("No se puede desactivar al dueño del taller.");

        admin.Activo = false;
        await context.SaveChangesAsync();
        _logger.LogInformation("Administrador {AdminId} desactivado por {SolicitanteId}.", adminId, solicitanteId);
        await _auditoria.RegistrarAsync("DESACTIVAR_ADMIN", "Administrador", adminId.ToString(), $"Administrador #{adminId} ({admin.Nombre} - {admin.Email}) desactivado por #{solicitanteId}", solicitanteId.ToString());
        return true;
    }

    public async Task<bool> ReactivarAsync(int adminId)
    {
        await using var context = await _factory.CreateDbContextAsync();

        var admin = await context.Administradors
            .FirstOrDefaultAsync(a => a.AdministradorId == adminId);
        if (admin is null) return false;

        if (admin.EsDueno)
            throw new InvalidOperationException("No se puede cambiar el estado del dueño del taller.");

        admin.Activo = true;
        await context.SaveChangesAsync();
        _logger.LogInformation("Administrador {AdminId} reactivado.", adminId);
        await _auditoria.RegistrarAsync("REACTIVAR_ADMIN", "Administrador", adminId.ToString(), $"Administrador #{adminId} ({admin.Nombre} - {admin.Email}) reactivado");
        return true;
    }

    public async Task<bool> ExisteEmailAsync(string email, int? excluirId = null)
    {
        await using var context = await _factory.CreateDbContextAsync();
        var cleanEmail = email.Trim().ToLowerInvariant();

        bool existe = await context.Administradors.IgnoreQueryFilters().AnyAsync(a =>
            a.Email.ToLower() == cleanEmail && (!excluirId.HasValue || a.AdministradorId != excluirId.Value))
            || await context.Mecanico.IgnoreQueryFilters().AnyAsync(m => m.Email.ToLower() == cleanEmail);

        return existe;
    }

    public async Task DeleteAsync(int id)
    {
        await using var context = await _factory.CreateDbContextAsync();

        var admin = await context.Administradors
            .FirstOrDefaultAsync(a => a.AdministradorId == id);
        if (admin is null)
        {
            throw new InvalidOperationException("El administrador no existe.");
        }

        if (admin.EsAdminGlobal)
        {
            throw new InvalidOperationException("No se puede eliminar al administrador global.");
        }

        if (admin.EsDueno)
        {
            throw new InvalidOperationException("No se puede eliminar al dueño del taller.");
        }

        var idStr = id.ToString();
        bool tieneAuditorias = await context.AuditoriaLogs.IgnoreQueryFilters().AnyAsync(a =>
            a.UsuarioId == idStr || (a.EntidadAfectada == "Administrador" && a.EntidadId == idStr));

        if (tieneAuditorias)
        {
            throw new InvalidOperationException("No se puede eliminar: tiene auditorías registradas");
        }

        context.Administradors.Remove(admin);
        await context.SaveChangesAsync();

        _logger.LogInformation("Administrador {AdminId} ({Email}) eliminado correctamente.", id, admin.Email);
    }
}
