using Mecano.Data;
using Mecano.Entidad.Clases;
using Mecano.Entidad.Constantes;
using Mecano.Entidad.DTOs.Mecanico;
using Mecano.Entidad.DTOs.Perfil;
using Mecano.Entidad.Utilidades;
using Mecano.Logica.Interfaces;
using Mecano.Logica.Utilidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Mecano.Logica.Servicios;

public class MecanicoService : IMecanicoService
{
    private readonly IDbContextFactory<MecanoDBContext> _factory;
    private readonly ILogger<MecanicoService> _logger;
    private readonly ITallerContext? _tallerContext;

    public MecanicoService(
        IDbContextFactory<MecanoDBContext> factory,
        ILogger<MecanicoService> logger,
        ITallerContext? tallerContext = null)
    {
        _factory = factory;
        _logger = logger;
        _tallerContext = tallerContext;
    }

    private int TallerRequerido =>
        _tallerContext?.TallerId
        ?? throw new InvalidOperationException("La operación requiere una sesión de taller.");

    /// <summary>
    /// Normaliza y valida el teléfono del mecánico con la misma regla que
    /// <c>ClienteService</c>: se guarda solo con dígitos y debe tener exactamente
    /// <see cref="Formatos.LargoTelefono"/> dígitos. El teléfono es obligatorio.
    /// </summary>
    private static string NormalizarTelefono(string? telefono)
    {
        var tel = Formatos.SoloDigitos(telefono);
        if (tel.Length != Formatos.LargoTelefono)
        {
            throw new InvalidOperationException(
                $"El teléfono debe tener exactamente {Formatos.LargoTelefono} dígitos.");
        }

        return tel;
    }

    // ~~~ Métodos existentes — consumidos por AgendarCita. No modificar. ~~~

    public async Task<List<Mecanico>> ObtenerPorEspecialidadAsync(int categoriaId)
    {
        using var context = await _factory.CreateDbContextAsync();
        return await context.Mecanico
            .Where(m => m.EspecialidadId == categoriaId && m.Activo)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<List<Mecanico>> ObtenerDisponiblesAsync(int categoriaId, DateTime fecha, TimeOnly horaInicio, TimeOnly horaFin)
    {
        using var context = await _factory.CreateDbContextAsync();

        var busyMechanicIds = await context.Cita
            .Where(c => c.Fecha.Date == fecha.Date
                && c.Estado != EstadoCita.Cancelado
                && c.Estado != EstadoCita.Finalizado
                && c.HoraInicio < horaFin
                && horaInicio < c.HoraFin)
            .SelectMany(c => c.CitaMecanicos.Select(cm => cm.MecanicoId))
            .Distinct()
            .ToListAsync();

        return await context.Mecanico
            .Where(m => m.EspecialidadId == categoriaId
                     && m.Activo
                     && !busyMechanicIds.Contains(m.MecanicoId))
            .AsNoTracking()
            .ToListAsync();
    }

    // ~~~ READ (lista) ~~~

    public async Task<List<MecanicoDTO>> ObtenerTodosAsync(FiltroActivo filtro = FiltroActivo.Activos)
    {
        await using var context = await _factory.CreateDbContextAsync();

        var query = context.Mecanico.AsNoTracking();
        query = filtro switch
        {
            FiltroActivo.Activos => query.Where(m => m.Activo),
            FiltroActivo.Inactivos => query.Where(m => !m.Activo),
            _ => query
        };

        return await query
            .OrderBy(m => m.Nombre)
            .Select(m => new MecanicoDTO
            {
                Id                 = m.MecanicoId,
                Nombre             = m.Nombre,
                Email              = m.Email,
                Cedula             = m.Cedula,
                TipoIdentificacion = m.TipoIdentificacion,
                Telefono           = m.Telefono,
                EspecialidadId     = m.EspecialidadId,
                EspecialidadNombre = m.Especialidad.Nombre,
                Activo             = m.Activo,
                MotivoDesactivacion = m.MotivoDesactivacion
            })
            .ToListAsync();
    }

    // ~~~ READ (conteo para el panel) ~~~
    public async Task<int> ContarActivosAsync()
    {
        await using var context = await _factory.CreateDbContextAsync();

        return await context.Mecanico.AsNoTracking().CountAsync(m => m.Activo);
    }

    // ~~~ READ (uno) ~~~

    public async Task<MecanicoDTO?> ObtenerDetallePorIdAsync(int id)
    {
        await using var context = await _factory.CreateDbContextAsync();

        return await context.Mecanico
            .AsNoTracking()
            .Where(m => m.MecanicoId == id)
            .Select(m => new MecanicoDTO
            {
                Id                 = m.MecanicoId,
                Nombre             = m.Nombre,
                Email              = m.Email,
                Cedula             = m.Cedula,
                TipoIdentificacion = m.TipoIdentificacion,
                Telefono           = m.Telefono,
                EspecialidadId     = m.EspecialidadId,
                EspecialidadNombre = m.Especialidad.Nombre,
                Activo             = m.Activo,
                MotivoDesactivacion = m.MotivoDesactivacion
            })
            .FirstOrDefaultAsync();
    }

    // ~~~ CREATE ~~~

    public async Task<int> CrearAsync(CrearMecanicoDTO dto)
    {
        await using var context = await _factory.CreateDbContextAsync();
        var tallerId = TallerRequerido;

        var nombre = dto.Nombre.Trim();
        var alias = CorreoCorporativo.NormalizarYValidarAlias(dto.AliasCorreo);
        var cedula = Formatos.NormalizarIdentificacion(dto.Cedula, dto.TipoIdentificacion);
        var telefono = NormalizarTelefono(dto.Telefono);

        var email = CorreoCorporativo.Componer(alias);

        // Validar unicidad de email en Administradores y Mecánicos
        if (await ExisteEmailAsync(email))
            throw new InvalidOperationException(
                $"Ya existe un usuario (administrador o mecánico) con el correo '{email}'.");

        // Validar unicidad de identificación
        var mecanicoDuplicado = await context.Mecanico
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Cedula == cedula);

        if (mecanicoDuplicado != null)
        {
            _logger.LogWarning("Identificación duplicada al crear mecánico: {Cedula} ({Tipo})", cedula, dto.TipoIdentificacion);
            var formateada = Formatos.FormatearIdentificacion(cedula, mecanicoDuplicado.TipoIdentificacion);
            if (mecanicoDuplicado.TipoIdentificacion == dto.TipoIdentificacion)
            {
                throw new InvalidOperationException($"Ya existe un mecánico con la identificación {formateada} ({mecanicoDuplicado.TipoIdentificacion}).");
            }
            else
            {
                throw new InvalidOperationException($"La identificación {formateada} ya está registrada para otro mecánico con el tipo '{mecanicoDuplicado.TipoIdentificacion}'.");
            }
        }

        // Validar que la especialidad exista
        if (!await context.Categorias.AnyAsync(c => c.CategoriaId == dto.EspecialidadId))
            throw new InvalidOperationException("La especialidad seleccionada no existe.");

        var mecanico = new Mecanico
        {
            TallerId           = tallerId,
            Nombre             = nombre,
            Email              = email,
            Cedula             = cedula,
            TipoIdentificacion = dto.TipoIdentificacion,
            Telefono           = telefono,
            EspecialidadId     = dto.EspecialidadId!.Value,
            HashPassword       = PasswordHasher.Hash(dto.Password),
            Activo             = true
        };

        context.Mecanico.Add(mecanico);
        await context.SaveChangesAsync();
        return mecanico.MecanicoId;
    }

    // ~~~ UPDATE ~~~

    public async Task<bool> ActualizarAsync(ActualizarMecanicoDTO dto)
    {
        await using var context = await _factory.CreateDbContextAsync();

        var mecanico = await context.Mecanico
            .FirstOrDefaultAsync(m => m.MecanicoId == dto.Id);
        if (mecanico is null) return false;

        var nombre = dto.Nombre.Trim();
        var cedula = Formatos.NormalizarIdentificacion(dto.Cedula, dto.TipoIdentificacion);
        var telefono = NormalizarTelefono(dto.Telefono);

        // Validar unicidad de identificación excluyendo al propio mecánico
        var mecanicoDuplicado = await context.Mecanico
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Cedula == cedula && m.MecanicoId != dto.Id);

        if (mecanicoDuplicado != null)
        {
            _logger.LogWarning("Identificación duplicada al actualizar mecánico {Id}: {Cedula} ({Tipo})", dto.Id, cedula, dto.TipoIdentificacion);
            var formateada = Formatos.FormatearIdentificacion(cedula, mecanicoDuplicado.TipoIdentificacion);
            if (mecanicoDuplicado.TipoIdentificacion == dto.TipoIdentificacion)
            {
                throw new InvalidOperationException($"Ya existe otro mecánico con la identificación {formateada} ({mecanicoDuplicado.TipoIdentificacion}).");
            }
            else
            {
                throw new InvalidOperationException($"La identificación {formateada} ya está registrada para otro mecánico con el tipo '{mecanicoDuplicado.TipoIdentificacion}'.");
            }
        }

        // Validar que la especialidad exista
        if (!await context.Categorias.AnyAsync(c => c.CategoriaId == dto.EspecialidadId))
            throw new InvalidOperationException("La especialidad seleccionada no existe.");

        // Contraseña: solo re-hashear si se proporcionó un valor nuevo
        if (!string.IsNullOrWhiteSpace(dto.Password))
        {
            // [Compare] en el DTO cubre "ambas llenas pero distintas".
            // Aquí cubrimos el caso asimétrico: Password llena, ConfirmarPassword vacía.
            if (string.IsNullOrWhiteSpace(dto.ConfirmarPassword))
                throw new InvalidOperationException("Debe confirmar la contraseña.");

            mecanico.HashPassword = PasswordHasher.Hash(dto.Password);
        }

        // El correo de acceso (Email) NO se modifica en edición
        mecanico.Nombre             = nombre;
        mecanico.Cedula             = cedula;
        mecanico.TipoIdentificacion = dto.TipoIdentificacion;
        mecanico.Telefono           = telefono;
        mecanico.EspecialidadId     = dto.EspecialidadId!.Value;
        // Activo no se toca en una actualización de datos

        await context.SaveChangesAsync();
        return true;
    }

    // ~~~ DESACTIVAR / REACTIVAR ~~~

    public async Task<bool> DesactivarAsync(int id, string motivoDesactivacion)
    {
        await using var context = await _factory.CreateDbContextAsync();

        var mecanico = await context.Mecanico
            .FirstOrDefaultAsync(m => m.MecanicoId == id);
        if (mecanico is null) return false;

        if (string.IsNullOrWhiteSpace(motivoDesactivacion))
            throw new InvalidOperationException("Debe indicar el motivo de desactivación.");

        mecanico.Activo = false;
        mecanico.MotivoDesactivacion = motivoDesactivacion.Trim();
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ReactivarAsync(int id)
    {
        await using var context = await _factory.CreateDbContextAsync();

        var mecanico = await context.Mecanico
            .FirstOrDefaultAsync(m => m.MecanicoId == id);
        if (mecanico is null) return false;

        mecanico.Activo = true;
        // Se conserva MotivoDesactivacion como histórico según requerimiento
        await context.SaveChangesAsync();
        return true;
    }

    // ~~~ HELPER ~~~

    public async Task<bool> ExisteEmailAsync(string email, int? excluirId = null)
    {
        var normalized = email.Trim().ToLowerInvariant();
        await using var context = await _factory.CreateDbContextAsync();

        // Los emails de Administrador pueden no estar en minúsculas (RegisterAdminAsync
        // guarda email.Trim() sin ToLower), por lo que se normaliza en la consulta.
        // PostgreSQL no tiene colación case-insensitive por defecto, así que normalizamos
        // explícitamente para coherencia con el valor ya normalizado.
        // El correo de acceso es único globalmente (se usa para iniciar sesión), por
        // eso se comprueba en todos los talleres sin aplicar el filtro de tenant.
        if (await context.Administradors.IgnoreQueryFilters().AnyAsync(a => a.Email.ToLower() == normalized))
            return true;

        // Los emails de Mecánico siempre se almacenan en minúsculas (invariante de este servicio),
        // por lo que la comparación directa es suficiente y evita la función por fila.
        return await context.Mecanico.IgnoreQueryFilters().AnyAsync(m =>
            m.Email == normalized &&
            (excluirId == null || m.MecanicoId != excluirId));
    }

    // ~~~ Perfil del mecánico autenticado ~~~
    public async Task<bool> CambiarPasswordAsync(int mecanicoId, CambiarPasswordDTO dto)
    {
        await using var context = await _factory.CreateDbContextAsync();

        var mecanico = await context.Mecanico
            .FirstOrDefaultAsync(m => m.MecanicoId == mecanicoId);
        if (mecanico is null) return false;

        if (string.IsNullOrWhiteSpace(dto.NuevaPassword))
            throw new InvalidOperationException("La nueva contraseña es obligatoria.");

        if (!CoincidePassword(dto.PasswordActual, mecanico.HashPassword))
            throw new InvalidOperationException("La contraseña actual no es correcta.");

        if (dto.NuevaPassword == dto.PasswordActual)
            throw new InvalidOperationException("La nueva contraseña debe ser diferente a la actual.");

        mecanico.HashPassword = PasswordHasher.Hash(dto.NuevaPassword);
        await context.SaveChangesAsync();

        _logger.LogInformation("Contraseña actualizada para el mecánico {MecanicoId}.", mecanicoId);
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
}
