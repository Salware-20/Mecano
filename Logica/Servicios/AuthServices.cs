using Mecano.Data;
using Mecano.Entidad.Clases;
using Mecano.Entidad.DTOs;
using Mecano.Entidad.Utilidades;
using Mecano.Logica.Excepciones;
using Mecano.Logica.Interfaces;
using Mecano.Logica.Utilidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Mecano.Logica.Servicios
{
    public class AuthServices : IAuthServices
    {
        private readonly IDbContextFactory<MecanoDBContext> _DB;
        private readonly ILogger<AuthServices> _logger;

        public AuthServices(IDbContextFactory<MecanoDBContext> dB, ILogger<AuthServices> logger)
        {
            _DB = dB;
            _logger = logger;
        }

        /// <summary>
        /// Genera un hash seguro para la contraseña proporcionada.
        /// Delega en <see cref="PasswordHasher.Hash"/> — fuente única de verdad para el algoritmo.
        /// Se mantiene public static para que DbSeeder pueda llamarlo sin inyectar el servicio.
        /// </summary>
        public static string HashPassword(string password)
            => PasswordHasher.Hash(password);

        /// <summary>
        /// Verifica la contraseña contra el hash almacenado.
        /// Maneja el caso legado de contraseñas en texto plano (sin '$') con un log de advertencia,
        /// y delega la verificación PBKDF2 en <see cref="PasswordHasher.Verify"/>.
        /// </summary>
        private bool VerifyPassword(string password, string hash)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(password);
            ArgumentException.ThrowIfNullOrWhiteSpace(hash);

            // Compatibilidad: si en la base de datos se insertó la contraseña en texto plano (sin '$')
            if (!hash.Contains('$'))
            {
                if (password == hash)
                {
                    _logger.LogWarning("Contraseña en texto plano detectada en la BD durante el login. Se valida correctamente.");
                    return true;
                }
                return false;
            }

            return PasswordHasher.Verify(password, hash);
        }

        public async Task<bool> EmailExisteAsync(string email)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(email);
            var cleanEmail = email.Trim().ToLowerInvariant();
            using var SQL = await _DB.CreateDbContextAsync();
            return await SQL.Administradors.IgnoreQueryFilters().AnyAsync(a => a.Email.ToLower() == cleanEmail)
                || await SQL.Mecanico.IgnoreQueryFilters().AnyAsync(m => m.Email.ToLower() == cleanEmail);
        }

        public async Task<AuthenticatedUser?> LoginAsync(string email, string password)
        {
            try
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(email);
                ArgumentException.ThrowIfNullOrWhiteSpace(password);

                var cleanEmail = email.Trim();
                using var SQL = await _DB.CreateDbContextAsync();

                // 1. Buscamos en Administradores (insensible a mayúsculas/minúsculas y espacios)
                var admin = await SQL.Administradors.IgnoreQueryFilters().AsNoTracking()
                    .Include(a => a.Taller)
                    .FirstOrDefaultAsync(a => a.Email.ToLower() == cleanEmail.ToLower());

                if (admin is not null)
                {
                    if (!admin.Activo)
                    {
                        _logger.LogWarning("Intento de login rechazado: Administrador inactivo ({Email}).", cleanEmail);
                        return null;
                    }

                    // Fuera del admin global, la cuenta debe pertenecer a un taller activo.
                    if (!admin.EsAdminGlobal && (admin.Taller is null || !admin.Taller.Activo))
                    {
                        _logger.LogWarning("Intento de login rechazado: Administrador sin taller activo ({Email}).", cleanEmail);
                        return null;
                    }

                    if (VerifyPassword(password, admin.HashPassword))
                    {
                        var rol = admin.EsAdminGlobal
                            ? Entidad.Constantes.Roles.Administrador
                            : admin.EsDueno
                                ? Entidad.Constantes.Roles.Dueno
                                : Entidad.Constantes.Roles.Administrador;

                        _logger.LogInformation("Login exitoso como {Rol}: {Email}", rol, cleanEmail);
                        return new AuthenticatedUser(
                            admin.AdministradorId,
                            admin.Email,
                            admin.Nombre,
                            rol,
                            admin.EsAdminGlobal,
                            admin.TallerId,
                            admin.Taller?.ZonaHoraria,
                            admin.EsDueno);
                    }
                    else
                    {
                        _logger.LogWarning("Intento de login rechazado: Contraseña incorrecta para Administrador ({Email}).", cleanEmail);
                        return null;
                    }
                }

                // 2. Si no es Administrador, buscamos en Mecánicos
                var mec = await SQL.Mecanico.IgnoreQueryFilters().AsNoTracking()
                    .FirstOrDefaultAsync(m => m.Email.ToLower() == cleanEmail.ToLower());

                if (mec is not null)
                {
                    if (!mec.Activo)
                    {
                        _logger.LogWarning("Intento de login rechazado: Mecánico inactivo ({Email}).", cleanEmail);
                        return null;
                    }

                    var tallerMec = await SQL.Talleres.IgnoreQueryFilters().AsNoTracking()
                        .FirstOrDefaultAsync(t => t.TallerId == mec.TallerId);
                    if (tallerMec is null || !tallerMec.Activo)
                    {
                        _logger.LogWarning("Intento de login rechazado: Mecánico sin taller activo ({Email}).", cleanEmail);
                        return null;
                    }

                    if (VerifyPassword(password, mec.HashPassword))
                    {
                        _logger.LogInformation("Login exitoso como Mecánico: {Email}", cleanEmail);
                        return new AuthenticatedUser(
                            mec.MecanicoId,
                            mec.Email,
                            mec.Nombre,
                            Entidad.Constantes.Roles.Mecanico,
                            false,
                            mec.TallerId,
                            tallerMec.ZonaHoraria,
                            false);
                    }
                    else
                    {
                        _logger.LogWarning("Intento de login rechazado: Contraseña incorrecta para Mecánico ({Email}).", cleanEmail);
                        return null;
                    }
                }

                _logger.LogWarning("Intento de login rechazado: Correo no encontrado en Administradores ni Mecánicos ({Email}).", cleanEmail);
                return null;
            }
            catch (NpgsqlException ex)
            {
                _logger.LogCritical(ex, "Error de conexión a base de datos durante login para {Email}", email?.Trim());
                throw new ServicioNoDisponibleException("Servicio temporalmente no disponible.", ex);
            }
            catch (System.Data.Common.DbException ex)
            {
                _logger.LogCritical(ex, "Error de conexión a base de datos durante login para {Email}", email?.Trim());
                throw new ServicioNoDisponibleException("Servicio temporalmente no disponible.", ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado durante login para {Email}", email?.Trim());
                throw;
            }
        }

        public Task<bool> RegisterAdminAsync(string email, string nombre, string password)
            => RegisterAdminAsync(email, nombre, password, null, Entidad.Constantes.TipoIdentificacion.Nacional);

        public async Task<bool> RegisterAdminAsync(string email, string nombre, string password, string? cedula, Entidad.Constantes.TipoIdentificacion tipoIdentificacion)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(email);
            ArgumentException.ThrowIfNullOrWhiteSpace(nombre);
            ArgumentException.ThrowIfNullOrWhiteSpace(password);

            var cleanEmail = email.Trim().ToLower();
            using var SQL = await _DB.CreateDbContextAsync();

            bool existeEmail = await SQL.Administradors.IgnoreQueryFilters().AnyAsync(a => a.Email.ToLower() == cleanEmail)
                || await SQL.Mecanico.IgnoreQueryFilters().AnyAsync(m => m.Email.ToLower() == cleanEmail);
            if (existeEmail) return false;

            string? cleanCedula = !string.IsNullOrWhiteSpace(cedula)
                ? Formatos.NormalizarIdentificacion(cedula, tipoIdentificacion)
                : null;

            var admin = new Administrador
            {
                Email = email.Trim(),
                Nombre = nombre.Trim(),
                Cedula = cleanCedula,
                TipoIdentificacion = tipoIdentificacion,
                HashPassword = HashPassword(password),
                Activo = true
            };

            SQL.Administradors.Add(admin);
            await SQL.SaveChangesAsync();

            return true;
        }
    }
}
