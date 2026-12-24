using Mecano.Entidad.Clases;
using Mecano.Entidad.Utilidades;
using Mecano.Logica.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Mecano.Data
{
    public class MecanoDBContext : DbContext
    {
        private readonly IReloj? _reloj;
        private readonly ITallerContext? _tallerContext;

        /// <summary>
        /// El reloj y el contexto de taller son opcionales para que las pruebas y el
        /// design-time puedan crear el contexto sin un host completo. En producción
        /// ambos los inyecta el DI.
        /// </summary>
        public MecanoDBContext(
            DbContextOptions<MecanoDBContext> options,
            IReloj? reloj = null,
            ITallerContext? tallerContext = null)
            : base(options)
        {
            _reloj = reloj;
            _tallerContext = tallerContext;
        }

        public DbSet<Taller> Talleres { get; set; }
        public DbSet<Sucursal> Sucursales { get; set; }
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

        // Parámetros de los query filters globales por taller. EF Core los evalúa
        // contra la instancia del contexto en cada consulta.
        private bool AplicarFiltroTaller => _tallerContext?.AplicarFiltro == true;
        private int TallerFiltroId => _tallerContext?.TallerId ?? -1;

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            CompletarMarcasDeTiempo();
            CompletarTallerId();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(
            bool acceptAllChangesOnSuccess,
            CancellationToken cancellationToken = default)
        {
            CompletarMarcasDeTiempo();
            CompletarTallerId();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        /// <summary>
        /// Asigna el TallerId del usuario actual a las entidades nuevas que no lo
        /// traigan. Es una red de seguridad: los servicios también lo asignan al crear.
        /// </summary>
        private void CompletarTallerId()
        {
            if (_tallerContext is null || !_tallerContext.AplicarFiltro)
                return;

            var tallerId = _tallerContext.TallerId ?? -1;

            foreach (var entry in ChangeTracker.Entries())
            {
                if (entry.State != EntityState.Added)
                    continue;

                switch (entry.Entity)
                {
                    case Administrador admin when admin.TallerId is null && !admin.EsAdminGlobal:
                        admin.TallerId = tallerId;
                        break;
                    case AuditoriaLog auditoria when auditoria.TallerId is null:
                        auditoria.TallerId = tallerId;
                        break;
                    case Categoria categoria when categoria.TallerId == 0:
                        categoria.TallerId = tallerId;
                        break;
                    case Cita cita when cita.TallerId == 0:
                        cita.TallerId = tallerId;
                        break;
                    case CitaMecanico citaMec when citaMec.TallerId == 0:
                        citaMec.TallerId = tallerId;
                        break;
                    case CitaRepuesto citaRep when citaRep.TallerId == 0:
                        citaRep.TallerId = tallerId;
                        break;
                    case Cliente cliente when cliente.TallerId == 0:
                        cliente.TallerId = tallerId;
                        break;
                    case Comentario comentario when comentario.TallerId == 0:
                        comentario.TallerId = tallerId;
                        break;
                    case InspeccionVehicular inspeccion when inspeccion.TallerId == 0:
                        inspeccion.TallerId = tallerId;
                        break;
                    case InspeccionMarca marca when marca.TallerId == 0:
                        marca.TallerId = tallerId;
                        break;
                    case InspeccionInteriorItem item when item.TallerId == 0:
                        item.TallerId = tallerId;
                        break;
                    case Mecanico mecanico when mecanico.TallerId == 0:
                        mecanico.TallerId = tallerId;
                        break;
                    case NotificacionLog notificacion when notificacion.TallerId == 0:
                        notificacion.TallerId = tallerId;
                        break;
                    case Repuesto repuesto when repuesto.TallerId == 0:
                        repuesto.TallerId = tallerId;
                        break;
                    case Servicio servicio when servicio.TallerId == 0:
                        servicio.TallerId = tallerId;
                        break;
                    case Vehiculo vehiculo when vehiculo.TallerId == 0:
                        vehiculo.TallerId = tallerId;
                        break;
                }
            }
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
                    case Taller taller when taller.FechaCreacion == default:
                        taller.FechaCreacion = ahora;
                        break;
                    case Sucursal sucursal when sucursal.FechaCreacion == default:
                        sucursal.FechaCreacion = ahora;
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
            modelBuilder.Entity<Taller>()
                .Property(t => t.FechaCreacion)
                .HasColumnType("timestamp without time zone");
            modelBuilder.Entity<Sucursal>()
                .Property(s => s.FechaCreacion)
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
            // Único por taller: dos talleres pueden repetir el mismo SKU.
            modelBuilder.Entity<Repuesto>()
                .HasIndex(r => new { r.TallerId, r.Codigo })
                .IsUnique();

            modelBuilder.Entity<Repuesto>()
                .HasIndex(r => r.Activo);

            // Reportes: rango de fechas + estado (dashboard y reporte financiero).
            modelBuilder.Entity<Cita>()
                .HasIndex(c => new { c.TallerId, c.Fecha, c.Estado });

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

            // Unique index on Cliente: la identidad solo es única dentro de su tipo de
            // documento y del taller. Fase 1 solo usa Nacional, pero el índice compuesto
            // evita tener que migrar en Fase 2.
            modelBuilder.Entity<Cliente>()
                .HasIndex(c => new { c.TallerId, c.CedulaIdentidad, c.TipoIdentificacion })
                .IsUnique();

            // Unique index on Vehiculo.Placa: única por taller.
            modelBuilder.Entity<Vehiculo>()
                .HasIndex(v => new { v.TallerId, v.Placa })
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

            // ~~~ Multi-taller: relaciones con Taller y Sucursal ~~~
            modelBuilder.Entity<Taller>()
                .HasMany(t => t.Sucursales)
                .WithOne(s => s.Taller)
                .HasForeignKey(s => s.TallerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Administrador>()
                .HasOne(a => a.Taller)
                .WithMany()
                .HasForeignKey(a => a.TallerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Categoria>()
                .HasOne<Taller>()
                .WithMany()
                .HasForeignKey(x => x.TallerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Cita>()
                .HasOne<Taller>()
                .WithMany()
                .HasForeignKey(x => x.TallerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CitaMecanico>()
                .HasOne<Taller>()
                .WithMany()
                .HasForeignKey(x => x.TallerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CitaRepuesto>()
                .HasOne<Taller>()
                .WithMany()
                .HasForeignKey(x => x.TallerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Cliente>()
                .HasOne<Taller>()
                .WithMany()
                .HasForeignKey(x => x.TallerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Comentario>()
                .HasOne<Taller>()
                .WithMany()
                .HasForeignKey(x => x.TallerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<InspeccionVehicular>()
                .HasOne<Taller>()
                .WithMany()
                .HasForeignKey(x => x.TallerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<InspeccionMarca>()
                .HasOne<Taller>()
                .WithMany()
                .HasForeignKey(x => x.TallerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<InspeccionInteriorItem>()
                .HasOne<Taller>()
                .WithMany()
                .HasForeignKey(x => x.TallerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Mecanico>()
                .HasOne<Taller>()
                .WithMany()
                .HasForeignKey(x => x.TallerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<NotificacionLog>()
                .HasOne<Taller>()
                .WithMany()
                .HasForeignKey(x => x.TallerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Repuesto>()
                .HasOne<Taller>()
                .WithMany()
                .HasForeignKey(x => x.TallerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Servicio>()
                .HasOne<Taller>()
                .WithMany()
                .HasForeignKey(x => x.TallerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Vehiculo>()
                .HasOne<Taller>()
                .WithMany()
                .HasForeignKey(x => x.TallerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AuditoriaLog>()
                .HasOne<Taller>()
                .WithMany()
                .HasForeignKey(x => x.TallerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Cada cita conserva su sucursal aunque la sucursal se cierre (baja lógica).
            modelBuilder.Entity<Sucursal>()
                .HasMany<Cita>()
                .WithOne(c => c.Sucursal)
                .HasForeignKey(c => c.SucursalId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Cita>()
                .HasIndex(c => new { c.TallerId, c.SucursalId });

            modelBuilder.Entity<Sucursal>()
                .HasIndex(s => new { s.TallerId, s.Activa });

            // ~~~ Query filters globales por taller ~~~
            modelBuilder.Entity<Taller>().HasQueryFilter(t =>
                !AplicarFiltroTaller || t.TallerId == TallerFiltroId);
            modelBuilder.Entity<Sucursal>().HasQueryFilter(s =>
                !AplicarFiltroTaller || s.TallerId == TallerFiltroId);
            modelBuilder.Entity<Administrador>().HasQueryFilter(a =>
                !AplicarFiltroTaller || a.TallerId == TallerFiltroId);
            modelBuilder.Entity<Categoria>().HasQueryFilter(c =>
                !AplicarFiltroTaller || c.TallerId == TallerFiltroId);
            modelBuilder.Entity<Cita>().HasQueryFilter(c =>
                !AplicarFiltroTaller || c.TallerId == TallerFiltroId);
            modelBuilder.Entity<CitaMecanico>().HasQueryFilter(cm =>
                !AplicarFiltroTaller || cm.TallerId == TallerFiltroId);
            modelBuilder.Entity<CitaRepuesto>().HasQueryFilter(cr =>
                !AplicarFiltroTaller || cr.TallerId == TallerFiltroId);
            modelBuilder.Entity<Cliente>().HasQueryFilter(c =>
                !AplicarFiltroTaller || c.TallerId == TallerFiltroId);
            modelBuilder.Entity<Comentario>().HasQueryFilter(c =>
                !AplicarFiltroTaller || c.TallerId == TallerFiltroId);
            modelBuilder.Entity<InspeccionVehicular>().HasQueryFilter(i =>
                !AplicarFiltroTaller || i.TallerId == TallerFiltroId);
            modelBuilder.Entity<InspeccionMarca>().HasQueryFilter(m =>
                !AplicarFiltroTaller || m.TallerId == TallerFiltroId);
            modelBuilder.Entity<InspeccionInteriorItem>().HasQueryFilter(i =>
                !AplicarFiltroTaller || i.TallerId == TallerFiltroId);
            modelBuilder.Entity<Mecanico>().HasQueryFilter(m =>
                !AplicarFiltroTaller || m.TallerId == TallerFiltroId);
            modelBuilder.Entity<NotificacionLog>().HasQueryFilter(n =>
                !AplicarFiltroTaller || n.TallerId == TallerFiltroId);
            modelBuilder.Entity<Repuesto>().HasQueryFilter(r =>
                !AplicarFiltroTaller || r.TallerId == TallerFiltroId);
            modelBuilder.Entity<Servicio>().HasQueryFilter(s =>
                !AplicarFiltroTaller || s.TallerId == TallerFiltroId);
            modelBuilder.Entity<Vehiculo>().HasQueryFilter(v =>
                !AplicarFiltroTaller || v.TallerId == TallerFiltroId);
            modelBuilder.Entity<AuditoriaLog>().HasQueryFilter(l =>
                !AplicarFiltroTaller || l.TallerId == TallerFiltroId);
        }
    }
}
