using Mecano.Entidad.Clases;
using Mecano.Entidad.Utilidades;
using Microsoft.EntityFrameworkCore;

namespace Mecano.Data
{
    public class MecanoDBContext : DbContext
    {
        private readonly IReloj? _reloj;

        /// <summary>
        /// El reloj es opcional para que las pruebas y el design-time puedan crear
        /// el contexto sin un host completo. En producción siempre lo inyecta el DI.
        /// </summary>
        public MecanoDBContext(DbContextOptions<MecanoDBContext> options, IReloj? reloj = null)
            : base(options)
        {
            _reloj = reloj;
        }

        public DbSet<Administrador> Administradors { get; set; }
        public DbSet<Categoria> Categorias { get; set; }
        public DbSet<Cita> Cita { get; set; }
        public DbSet<CitaMecanico> CitaMecanico { get; set; }
        public DbSet<CitaRepuesto> CitaRepuesto { get; set; }
        public DbSet<Cliente> Cliente { get; set; }
        public DbSet<Comentario> Comentario { get; set; }
        public DbSet<Mecanico> Mecanico { get; set; }
        public DbSet<NotificacionLog> NotificacionLog { get; set; }
        public DbSet<Repuesto> Repuesto { get; set; }
        public DbSet<Servicio> Servicio { get; set; }
        public DbSet<Vehiculo> Vehiculo { get; set; }
        public DbSet<AuditoriaLog> AuditoriaLogs { get; set; }
        public DbSet<InspeccionVehicular> InspeccionesVehiculares { get; set; }
        public DbSet<InspeccionMarca> InspeccionMarcas { get; set; }
        public DbSet<InspeccionInteriorItem> InspeccionInteriorItems { get; set; }

        private DateTime Ahora => _reloj?.Ahora ?? TimeProvider.System.GetLocalNow().DateTime;

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            CompletarMarcasDeTiempo();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(
            bool acceptAllChangesOnSuccess,
            CancellationToken cancellationToken = default)
        {
            CompletarMarcasDeTiempo();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        /// <summary>
        /// Completa los sellos de tiempo de las entidades nuevas si el servicio no los
        /// asignó. Centralizarlo aquí evita que una pantalla o un servicio futuro
        /// vuelva a introducir la hora del host con <c>DateTime.Now</c>.
        /// </summary>
        private void CompletarMarcasDeTiempo()
        {
            var ahora = Ahora;

            foreach (var entry in ChangeTracker.Entries())
            {
                if (entry.State == EntityState.Modified && entry.Entity is Repuesto repuestoModificado)
                {
                    repuestoModificado.FechaActualizacion = ahora;
                }
                else if (entry.State == EntityState.Modified && entry.Entity is InspeccionVehicular inspeccionModificada)
                {
                    inspeccionModificada.FechaActualizacion = ahora;
                }

                if (entry.State != EntityState.Added)
                    continue;

                switch (entry.Entity)
                {
                    case Cita cita when cita.FechaCreacion == default:
                        cita.FechaCreacion = ahora;
                        break;
                    case Cliente cliente when cliente.FechaRegistro == default:
                        cliente.FechaRegistro = ahora;
                        break;
                    case Comentario comentario when comentario.FechaHora == default:
                        comentario.FechaHora = ahora;
                        break;
                    case NotificacionLog notificacion when notificacion.FechaEnvio == default:
                        notificacion.FechaEnvio = ahora;
                        break;
                    case AuditoriaLog auditoria when auditoria.FechaHora == default:
                        auditoria.FechaHora = ahora;
                        break;
                    case Repuesto repuesto when repuesto.FechaCreacion == default:
                        repuesto.FechaCreacion = ahora;
                        repuesto.FechaActualizacion = ahora;
                        break;
                    case CitaRepuesto citaRepuesto when citaRepuesto.FechaAgregado == default:
                        citaRepuesto.FechaAgregado = ahora;
                        break;
                    case InspeccionVehicular inspeccion:
                        if (inspeccion.FechaCreacion == default)
                            inspeccion.FechaCreacion = ahora;
                        if (inspeccion.FechaActualizacion == default)
                            inspeccion.FechaActualizacion = ahora;
                        break;
                    case InspeccionMarca marca when marca.CreadoEn == default:
                        marca.CreadoEn = ahora;
                        break;
                }
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Npgsql mapea DateTime a "timestamp with time zone" por defecto y
            // rechaza escribir DateTime con Kind Local/Unspecified. El dominio
            // guarda hora de pared del taller (DateTime sin Kind UTC), así que
            // se fuerza "timestamp without time zone" en todas las propiedades
            // DateTime/DateTime?.

            modelBuilder.Entity<Cita>()
                .Property(c => c.Fecha)
                .HasColumnType("timestamp without time zone");
            modelBuilder.Entity<Cita>()
                .Property(c => c.FechaCreacion)
                .HasColumnType("timestamp without time zone");
            modelBuilder.Entity<CitaRepuesto>()
                .Property(cr => cr.FechaAgregado)
                .HasColumnType("timestamp without time zone");
            modelBuilder.Entity<AuditoriaLog>()
                .Property(a => a.FechaHora)
                .HasColumnType("timestamp without time zone");
            modelBuilder.Entity<Repuesto>()
                .Property(r => r.FechaCreacion)
                .HasColumnType("timestamp without time zone");
            modelBuilder.Entity<Repuesto>()
                .Property(r => r.FechaActualizacion)
                .HasColumnType("timestamp without time zone");
            modelBuilder.Entity<NotificacionLog>()
                .Property(n => n.FechaEnvio)
                .HasColumnType("timestamp without time zone");
            modelBuilder.Entity<InspeccionMarca>()
                .Property(m => m.CreadoEn)
                .HasColumnType("timestamp without time zone");
            modelBuilder.Entity<Comentario>()
                .Property(cm => cm.FechaHora)
                .HasColumnType("timestamp without time zone");
            modelBuilder.Entity<Comentario>()
                .Property(cm => cm.EditadoEn)
                .HasColumnType("timestamp without time zone");
            modelBuilder.Entity<Cliente>()
                .Property(c => c.FechaRegistro)
                .HasColumnType("timestamp without time zone");
            modelBuilder.Entity<InspeccionVehicular>()
                .Property(i => i.FechaCreacion)
                .HasColumnType("timestamp without time zone");
            modelBuilder.Entity<InspeccionVehicular>()
                .Property(i => i.FechaActualizacion)
                .HasColumnType("timestamp without time zone");

            // Cliente - Cita: One client has many appointments
            modelBuilder.Entity<Cliente>()
                .HasMany(c => c.Citas)
                .WithOne(ci => ci.Cliente)
                .HasForeignKey(ci => ci.ClienteId)
                .OnDelete(DeleteBehavior.Cascade);

            // Cliente - Vehiculo: One client has many vehicles
            modelBuilder.Entity<Cliente>()
                .HasMany(c => c.Vehiculos)
                .WithOne(v => v.Cliente)
                .HasForeignKey(v => v.ClienteId)
                .OnDelete(DeleteBehavior.Cascade);

            // Vehiculo - Citas
            modelBuilder.Entity<Vehiculo>()
                .HasMany(v => v.Citas)
                .WithOne(c => c.Vehiculo)
                .HasForeignKey(c => c.VehiculoId)
                .OnDelete(DeleteBehavior.Restrict);

            // Mecanico - Cita (N:M a través de CitaMecanico): una cita puede tener
            // varios mecánicos de la misma especialidad. Al borrar la cita se borran
            // sus asignaciones; el mecánico no se puede borrar si todavía está asignado.
            modelBuilder.Entity<CitaMecanico>()
                .HasKey(cm => new { cm.CitaId, cm.MecanicoId });

            modelBuilder.Entity<CitaMecanico>()
                .HasOne(cm => cm.Cita)
                .WithMany(c => c.CitaMecanicos)
                .HasForeignKey(cm => cm.CitaId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CitaMecanico>()
                .HasOne(cm => cm.Mecanico)
                .WithMany(m => m.CitaMecanicos)
                .HasForeignKey(cm => cm.MecanicoId)
                .OnDelete(DeleteBehavior.Restrict);

            // Mecanico - Especialidad (Categoria)
            modelBuilder.Entity<Mecanico>()
                .HasOne(m => m.Especialidad)
                .WithMany(c => c.Mecanicos)
                .HasForeignKey(m => m.EspecialidadId)
                .OnDelete(DeleteBehavior.Restrict);

            // Servicio - Cita
            modelBuilder.Entity<Servicio>()
                .HasMany(s => s.Citas)
                .WithOne(ci => ci.Servicio)
                .HasForeignKey(ci => ci.ServicioId)
                .OnDelete(DeleteBehavior.Restrict);

            // Categoria - Servicio
            modelBuilder.Entity<Categoria>()
                .HasMany(c => c.servicios)
                .WithOne(s => s.Categoria)
                .HasForeignKey(s => s.CategoriaId)
                .OnDelete(DeleteBehavior.SetNull);

            // Cita - NotificacionLog
            modelBuilder.Entity<Cita>()
                .HasMany(c => c.Notificaciones)
                .WithOne(nl => nl.Cita)
                .HasForeignKey(nl => nl.CitaId)
                .OnDelete(DeleteBehavior.Cascade);

            // Cita - Repuesto (N:M a través de CitaRepuesto): al borrar la cita se
            // borran sus líneas, pero un repuesto con historial no se puede borrar.
            modelBuilder.Entity<CitaRepuesto>()
                .HasOne(cr => cr.Cita)
                .WithMany(c => c.Repuestos)
                .HasForeignKey(cr => cr.CitaId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CitaRepuesto>()
                .HasOne(cr => cr.Repuesto)
                .WithMany(r => r.Citas)
                .HasForeignKey(cr => cr.RepuestoId)
                .OnDelete(DeleteBehavior.Restrict);

            // Una cita no repite el mismo repuesto: la cantidad se acumula en una línea.
            modelBuilder.Entity<CitaRepuesto>()
                .HasIndex(cr => new { cr.CitaId, cr.RepuestoId })
                .IsUnique();

            modelBuilder.Entity<CitaRepuesto>()
                .Property(cr => cr.PrecioUnitario)
                .HasPrecision(10, 2);

            modelBuilder.Entity<CitaRepuesto>()
                .Property(cr => cr.CostoUnitario)
                .HasPrecision(10, 2);

            // Los repuestos se incluyen por defecto en el precio acordado; solo se
            // cobran aparte cuando la línea lo indica explícitamente.
            modelBuilder.Entity<CitaRepuesto>()
                .Property(cr => cr.CobrarAlCliente)
                .HasDefaultValue(false);

            modelBuilder.Entity<Repuesto>()
                .Property(r => r.Costo)
                .HasPrecision(10, 2);

            modelBuilder.Entity<Repuesto>()
                .Property(r => r.PrecioVenta)
                .HasPrecision(10, 2);

            // El código es opcional; PostgreSQL permite varios NULL en un índice único.
            modelBuilder.Entity<Repuesto>()
                .HasIndex(r => r.Codigo)
                .IsUnique();

            modelBuilder.Entity<Repuesto>()
                .HasIndex(r => r.Activo);

            // Reportes: rango de fechas + estado (dashboard y reporte financiero).
            modelBuilder.Entity<Cita>()
                .HasIndex(c => new { c.Fecha, c.Estado });

            // Auditoría: consultas por fecha y por entidad afectada.
            modelBuilder.Entity<AuditoriaLog>()
                .HasIndex(l => l.FechaHora);

            modelBuilder.Entity<AuditoriaLog>()
                .HasIndex(l => new { l.EntidadAfectada, l.EntidadId });

            // Cliente - Comentario: un cliente tiene muchos comentarios
            modelBuilder.Entity<Cliente>()
                .HasMany(c => c.Comentarios)
                .WithOne(cm => cm.Cliente)
                .HasForeignKey(cm => cm.ClienteId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Comentario>()
                .HasIndex(cm => cm.ClienteId);

            // Unique index on Cliente: la identidad solo es única dentro de su tipo de documento.
            // Fase 1 solo usa Nacional, pero el índice compuesto evita tener que migrar en Fase 2.
            modelBuilder.Entity<Cliente>()
                .HasIndex(c => new { c.CedulaIdentidad, c.TipoIdentificacion })
                .IsUnique();

            // Unique index on Vehiculo.Placa
            modelBuilder.Entity<Vehiculo>()
                .HasIndex(v => v.Placa)
                .IsUnique();

            // Cita - InspeccionVehicular (1:0..1): cada cita tiene a lo sumo una hoja de inspección.
            modelBuilder.Entity<InspeccionVehicular>()
                .HasOne(i => i.Cita)
                .WithOne(c => c.Inspeccion)
                .HasForeignKey<InspeccionVehicular>(i => i.CitaId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<InspeccionVehicular>()
                .HasIndex(i => i.CitaId)
                .IsUnique();

            modelBuilder.Entity<InspeccionVehicular>()
                .HasMany(i => i.Marcas)
                .WithOne(m => m.InspeccionVehicular)
                .HasForeignKey(m => m.InspeccionVehicularId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<InspeccionVehicular>()
                .HasMany(i => i.ItemsInterior)
                .WithOne(it => it.InspeccionVehicular)
                .HasForeignKey(it => it.InspeccionVehicularId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<InspeccionMarca>()
                .Property(m => m.PosX)
                .HasPrecision(5, 2);

            modelBuilder.Entity<InspeccionMarca>()
                .Property(m => m.PosY)
                .HasPrecision(5, 2);

            modelBuilder.Entity<InspeccionMarca>()
                .Property(m => m.Tamano)
                .HasPrecision(5, 2);

            modelBuilder.Entity<InspeccionInteriorItem>()
                .HasIndex(it => new { it.InspeccionVehicularId, it.Clave })
                .IsUnique();
        }
    }
}
