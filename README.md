# Mecano

**Aplicación web de gestión para un taller mecánico.**

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Blazor](https://img.shields.io/badge/Blazor-Server-512BD4?logo=blazor&logoColor=white)](https://learn.microsoft.com/aspnet/core/blazor/)
[![EF Core](https://img.shields.io/badge/EF%20Core-9.0.20-512BD4)](https://learn.microsoft.com/ef/core/)
[![MySQL](https://img.shields.io/badge/MySQL-8.0.41-4479A1?logo=mysql&logoColor=white)](https://www.mysql.com/)
[![Estado](https://img.shields.io/badge/estado-MVP%20funcional-2ea44f)](#que-es-mecano)

**Mecano** permite operar un taller mecánico desde el navegador: registrar clientes y vehículos, administrar el catálogo de servicios y repuestos, controlar existencias, agendar citas con uno o varios mecánicos, seguir el estado de cada trabajo, consultar los indicadores del día y revisar la auditoría de las acciones sensibles.

Los **clientes no tienen cuenta**. El personal del taller es quien agenda y gestiona; la comunicación con el cliente se resuelve con mensajes prellenados de WhatsApp o correo. La aplicación está pensada para dos roles internos: **Administrador** y **Mecánico**, con un **Administrador Global** que administra al resto del personal y la auditoría.

El proyecto nace como trabajo académico de **Análisis de Sistemas II** y hoy es un **MVP funcional**: cubre el flujo operativo completo, pero antes de usarlo como producto real conviene resolver los puntos de [Limitaciones y deuda técnica](#limitaciones). La documentación de detalle de la etapa de desarrollo se conserva en [`docs/PROJECT_STATE.md`](docs/PROJECT_STATE.md).

> **Estado:** MVP funcional con autenticación por roles, auditoría, panel de control y configuración de despliegue para hosting compartido. La cadena de conexión y las credenciales de demostración deben cambiarse antes de cualquier puesta en producción.

---

## Tabla de contenido

- [¿Qué es Mecano?](#que-es-mecano)
- [Características principales](#caracteristicas)
- [Stack tecnológico](#stack)
- [Arquitectura](#arquitectura)
- [Estructura del repositorio](#estructura)
- [Requisitos](#requisitos)
- [Instalación y configuración](#instalacion)
- [Ejecución](#ejecucion)
- [Datos de demostración](#datos-demo)
- [Roles y permisos](#roles)
- [Rutas y módulos](#rutas)
- [API HTTP](#api)
- [Modelo de datos](#modelo-datos)
- [Reglas de negocio](#reglas-negocio)
- [Seguridad y auditoría](#seguridad)
- [Despliegue](#despliegue)
- [Bitácora del proyecto](#bitacora)
- [Limitaciones y deuda técnica](#limitaciones)
- [Pruebas y calidad](#pruebas)
- [Convenciones de desarrollo](#convenciones)
- [Créditos y documentación](#creditos)

---

<a id="que-es-mecano"></a>
## ¿Qué es Mecano?

Mecano es una aplicación **full-stack en un solo proyecto** construida con **ASP.NET Core 10**, **Blazor Server** y **MySQL 8**. No hay una API REST separada para el dominio: las páginas Blazor consumen directamente los servicios de aplicación, que a su vez usan Entity Framework Core para leer y escribir la base de datos. Solo existen dos endpoints HTTP para el ciclo de sesión (`login` y `logout` con cookie).

El flujo principal es:

1. El taller registra **clientes** y sus **vehículos**.
2. Mantiene un catálogo de **categorías** y **servicios** (precio, duración y estado).
3. Asigna **mecánicos** a una **cita** en una fecha y hora concretas.
4. La cita avanza por estados: `Pendiente → Confirmado → EnProceso → Finalizado`, o se cancela.
5. El **panel de control** resume citas, ocupación y carga de trabajo; la **auditoría** registra las acciones sensibles.

El taller atiende de **lunes a sábado, de 8:00 a 18:00**, y no abre los domingos. Esas reglas están centralizadas en el dominio y se aplican tanto en la interfaz como en los servicios.

### Para quién es

| Perfil | Uso |
|---|---|
| **Administrador** | Opera el taller: agenda, clientes, vehículos, catálogo, mecánicos y reportes. |
| **Administrador Global** | Además de lo anterior, crea y desactiva cuentas de staff y consulta la auditoría. |
| **Mecánico** | Consulta su panel y su agenda, abre la ficha de sus citas e inicia/finaliza trabajos. |
| **Cliente** | No inicia sesión: recibe mensajes de WhatsApp o correo con la información de su cita. |

---

<a id="caracteristicas"></a>
## Características principales

### Panel de control y reportes

- KPIs del día: total de citas, desglose por estado, ocupación del taller, mecánicos activos y con citas, clientes y vehículos activos.
- Gráfico de dona por estado y barras horizontales de carga por mecánico, con conmutador **Semana / Mes**.
- **Resumen financiero del período**: facturado, proyectado, ticket promedio, no realizado, repuestos cobrados, costo de repuestos, utilidad bruta y margen; ingresos por servicio, ingresos por día y utilidad por repuesto.
- Descarga **CSV** del detalle de citas del período (cliente, vehículo, servicio, mecánicos, estado, precio acordado, repuestos, costo y utilidad).
- Informe del taller imprimible desde el navegador (Imprimir / Guardar como PDF), con encabezado, ocupación y finanzas, y estilos de impresión.
- La ocupación se calcula por **minutos-mecánico**: una cita con dos mecánicos ocupa a dos personas.

### Agenda semanal

- Tablero propio de **mecánicos (filas) × días de lunes a sábado (columnas)**, sin depender de FullCalendar.
- Clic en una celda para agendar; el mecánico de la fila llega preseleccionado.
- Varios mecánicos por cita, siempre de la **misma especialidad**.
- Servicios filtrados por la especialidad de los mecánicos y solo activos.
- Horarios ocupados deshabilitados para cualquiera de los mecánicos elegidos.
- Chips de cita con color por estado y enlace a la ficha; leyenda de estados.
- Preselección de cliente mediante `/agendar?clienteId=N`.
- Los mecánicos inactivos con citas en la semana se muestran atenuados, con badge y sin posibilidad de agendar sobre ellos.

### Ciclo de vida de la cita

- Listado con filtros por rango de fechas, mecánico, estado y búsqueda por cliente o placa; paginación.
- Ficha con datos del cliente, vehículo, servicio, mecánicos y notas internas.
- **Precio acordado congelado** al agendar; el cambio posterior del catálogo no reescribe la cita.
- **Repuestos por cita** con cantidad, precio y costo congelados por línea; cada línea decide si se cobra aparte o queda incluida en el precio acordado.
- Al asignar un repuesto se descuenta stock; al quitarlo o cancelar la cita, las existencias vuelven al inventario.
- Edición de vehículo, servicio y notas; el precio solo se actualiza si cambia el servicio.
- Reprogramación de fecha, hora y mecánicos, revalidando horario y solapes.
- Transiciones de estado con reglas por rol.
- Advertencia de **cancelación tardía** cuando faltan menos de 24 horas.
- Vista recortada para el mecánico: solo sus citas, sin precio, sin datos personales del cliente y sin notas administrativas.
- La ficha de cita incluye la **hoja de inspección vehicular** asociada a la cita; es editable solo si la cita no está finalizada ni cancelada.

### Selector buscable reutilizable

- Componente genérico `SelectorBuscable<TItem, TValue>` en `Components/Shared/` (`.razor`, `.razor.cs`, `.razor.css`).
- Permite buscar entre una lista de elementos por texto y seleccionar uno con el ratón o el teclado (flechas, Enter).
- La búsqueda de texto vive en `Entidad/Utilidades/TextoBusqueda.cs`; la interacción con el navegador está en `wwwroot/js/selectorBuscable.js`.
- Uso actual: en la ficha de cita, para elegir el repuesto al agregar una línea de repuesto.

### Inspección vehicular integral

- Entidades: `InspeccionVehicular`, `InspeccionMarca` e `InspeccionInteriorItem` (`Entidad/Clases/`).
- DTOs en `Entidad/DTOs/Inspeccion/`; servicio `IInspeccionService` / `InspeccionService` (`Logica/Interfaces/`, `Logica/Servicios/`).
- Componente de UI `InspeccionVehicular` (`Components/Shared/`), usado en la ficha de cita y en el listado de inspecciones de un vehículo.
- Contenido típico: placa, modelo, tipo de carrocería, kilometraje, nivel de combustible, orden de servicio, asesor, marcas de avería (categoría, estado) e ítems de interior (clave, descripción, estado).
- Relación: cada cita tiene a lo sumo una hoja de inspección.
- Edición restringida: solo si la cita no está finalizada ni cancelada.

### Clientes, vehículos, catálogo e inventario

- CRUD de clientes con búsqueda, paginación y panel expandible de vehículos y citas.
- Identificación por **Nacional, DIMEX o Pasaporte**, normalizada por tipo.
- CRUD de vehículos con kilometraje, color, notas e historial de citas.
- Transferencia de vehículo a otro cliente, bloqueada si hay citas futuras activas.
- CRUD de categorías y servicios con precio de catálogo en colones, duración legible y baja lógica.
- **Catálogo de repuestos** con código único opcional, costo, precio de venta, stock actual, stock mínimo y baja lógica.
- **Control de existencias** con descuento automático al asociar repuestos a una cita, devolución al quitarlos o cancelar, y ajustes manuales auditados con motivo.
- El precio del catálogo es la fuente para citas nuevas; las citas existentes conservan su **precio acordado**.
- Los repuestos de una cita conservan el **costo y precio vigentes al agregarlos**; los cambios posteriores del catálogo no reescriben el historial.
- La administración ve costo, precio y utilidad; el mecánico solo ve el nombre, código y cantidad de los repuestos que debe instalar.
- CRUD de mecánicos con especialidad, correo corporativo, contraseña y motivo de desactivación.
- Gestión de staff por parte del Administrador Global.
- Las fichas de vehículo muestran el **listado de inspecciones vehiculares** registradas.

### Comunicación, auditoría y experiencia

- Mensajes prellenados de **WhatsApp** y **correo** desde la ficha del cliente o de la cita.
- La apertura del protocolo externo queda auditada en el servidor.
- Comentarios internos por cliente: crear, listar, editar **una sola vez** y eliminar solo el propio autor.
- Visor de auditoría con filtros por fecha, acción y usuario; columna de rol y exportación `mailto:` al correo de notificaciones del Administrador Global.
- Tema claro/oscuro persistido en `localStorage`, con re-render de los gráficos.
- Interfaz responsive con Bootstrap 5, iconografía de Bootstrap Icons y tokens CSS propios.
- Revalidación de sesión cada 10 minutos: si el usuario es desactivado, el circuito deja de considerarlo autenticado.

---

<a id="stack"></a>
## Stack tecnológico

| Capa | Tecnología | Versión / nota |
|---|---|---|
| Runtime | .NET SDK | `net10.0` |
| Web | ASP.NET Core + Blazor Server (Interactive Server) | Render interactivo por circuito |
| ORM | Entity Framework Core | `9.0.20` |
| Proveedor MySQL | Pomelo.EntityFrameworkCore.MySql | `9.0.0` |
| Base de datos | MySQL | `8.0.41` |
| Gráficos | Blazor-ApexCharts | `7.0.0` |
| Autenticación | Cookies de ASP.NET Core | 8 h, deslizante |
| Hash de contraseñas | PBKDF2-SHA256 | 310 000 iteraciones |
| UI | Bootstrap 5 + CSS propio “Industrial Clean” | Tema claro/oscuro |
| Iconos | Bootstrap Icons | `1.13.1` vía CDN |
| Herramienta EF | `dotnet-ef` | `10.0.12` (tool local) |
| Despliegue | Self-contained `win-x64` | Configurado para SmarterASP |
| Pruebas | xUnit + Testcontainers.MySql | 99 unitarias y 14 de integración; MySQL 8 efímero |

### Dependencias NuGet

```xml
<PackageReference Include="Blazor-ApexCharts" Version="7.0.0" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="9.0.20" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Relational" Version="9.0.20" />
<PackageReference Include="Pomelo.EntityFrameworkCore.MySql" Version="9.0.0" />
```

El proyecto de pruebas agrega:

```xml
<PackageReference Include="xunit" Version="2.9.3" />
<PackageReference Include="Testcontainers.MySql" Version="4.17.0" />
<PackageReference Include="Xunit.SkippableFact" Version="1.5.85" />
<PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
```

> **Aviso NuGet:** Pomelo 9.0.0 arrastra `MySqlConnector` 2.4.0, que reporta `NU1902` por [GHSA-473q-m89c-ghf8](https://github.com/advisories/GHSA-473q-m89c-ghf8). La versión corregida es 2.6.1 y el rango de Pomelo la admite, pero no se fuerza aquí para no cambiar el runtime de producción sin una prueba de regresión dedicada.

### Decisiones de stack

- **Blazor Server** en lugar de una SPA + API: menos piezas, un solo despliegue y acceso directo a los servicios del servidor.
- **MySQL** como base relacional, con Pomelo como proveedor de EF Core.
- **Cookie auth** en lugar de ASP.NET Core Identity: el alcance son dos roles internos y no hay registro público.
- **ApexCharts** para los gráficos del panel, servido desde el propio proyecto (RCL), sin CDN ni claves.
- **Sin servicios de correo**: los avisos se generan como enlaces `mailto:` o `wa.me`; no hay SMTP.

---

<a id="arquitectura"></a>
## Arquitectura

### Un solo proyecto, capas lógicas

El repositorio contiene un único proyecto (`Mecano.csproj`) con carpetas que separan responsabilidades:

| Carpeta | Responsabilidad |
|---|---|
| `Components/` | Presentación Blazor: páginas, layouts, componentes compartidos y estado de tema. |
| `Endpoints/` | Minimal API para `login` y `logout` con cookie. |
| `Logica/Interfaces/` | Contratos de los servicios de aplicación. |
| `Logica/Servicios/` | Implementación de casos de uso, validaciones de negocio y auditoría. |
| `Entidad/Clases/` | Entidades EF Core (POCO). |
| `Entidad/DTOs/` | Modelos de lectura y escritura por caso de uso. |
| `Entidad/Utilidades/` | Reglas compartidas: horario, cancelación tardía, formatos, patrones. |
| `Entidad/Constantes/` | Roles, tipos de identificación, filtros y autores de comentario. |
| `Data/` | `MySQLDBContext`, `DbSeeder` y migraciones. |
| `wwwroot/` | CSS global, JavaScript de tema/auth/WhatsApp e imágenes. |

No hay capas físicas separadas (proyectos .NET) para mantener el alcance simple (**YAGNI/KISS**). La separación es por carpetas y depende de convenciones, no de barreras de compilación.

### Diagrama de capas

```mermaid
flowchart TB
    subgraph Navegador["Navegador"]
        UI["Componentes Blazor<br/>Razor + Bootstrap"]
    end

    subgraph Servidor["Servidor ASP.NET Core (.NET 10)"]
        EP["Endpoints<br/>/api/auth"]
        PAGES["Páginas Blazor<br/>Interactive Server"]
        SVC["Servicios de aplicación<br/>Logica/Servicios"]
        DOM["Dominio<br/>Entidad: clases, DTOs, reglas"]
        DATA["Infraestructura de datos<br/>MySQLDBContext + migraciones"]
        AUD["Auditoría<br/>IAuditoriaService"]
    end

    DB[("MySQL 8")]

    UI <-->|"SignalR / HTTP"| PAGES
    UI -->|"fetch con cookie"| EP
    PAGES --> SVC
    EP --> SVC
    SVC --> DOM
    SVC --> DATA
    SVC --> AUD
    DATA --> DB
    AUD --> DB
```

### Flujo de autenticación

```mermaid
sequenceDiagram
    participant U as Usuario
    participant L as Login.razor
    participant A as POST /api/auth/login
    participant S as AuthServices
    participant DB as MySQL

    U->>L: correo + contraseña
    L->>A: fetch JSON
    A->>S: LoginAsync()
    S->>DB: buscar Administrador / Mecánico
    DB-->>S: hash + Activo
    S-->>A: AuthenticatedUser o null
    alt credenciales válidas
        A->>A: crea claims + cookie (8 h)
        A-->>L: 200 { user }
        L->>U: redirige a ReturnUrl o según rol
    else credenciales inválidas
        A-->>L: 401
    end
```

### Decisiones de arquitectura

- **`IDbContextFactory<MySQLDBContext>` en lugar de un `DbContext` scoped**: los circuitos de Blazor Server son de larga vida; crear un contexto por operación evita contextos compartidos entre usuarios y fugas de memoria.
- **DTOs en la UI**: las páginas no exponen entidades directamente. Hay proyecciones específicas para administración y para el mecánico (por ejemplo, `CitaListaMecanicoDTO` no incluye cédula, teléfono, correo ni notas administrativas).
- **Validación en dos capas**: DataAnnotations en los DTOs para la UI y guardas en los servicios como última barrera ante llamadas directas o datos manipulados.
- **Reglas compartidas en `Entidad/Utilidades`**: `HorarioAtencion`, `ReglasCita`, `Formatos`, `CorreoCorporativo`, `Patrones` y `Reloj` evitan duplicar umbrales, formatos y decisiones de tiempo entre UI y servicios.
- **Un `ThemeState` scoped por circuito** para que el cambio de tema re-renderice los gráficos ApexCharts, coordinado con `localStorage` mediante `theme.js`.
- **Auditoría con snapshots**: `AuditoriaLog` guarda el nombre y el rol del actor en el momento del evento, no solo su ID.

---

<a id="estructura"></a>
## Estructura del repositorio

```text
Mecano/
├─ Mecano.csproj                 # net10.0, self-contained win-x64, nullable e implicit usings
├─ Program.cs                    # DI, autenticación, autorización, pipeline y seed
├─ appsettings.json              # Configuración base (connection string por entorno)
├─ appsettings.Development.json  # DatabaseSettings de desarrollo
├─ Properties/launchSettings.json# Perfiles http (5023) y https (7274)
├─ dotnet-tools.json             # Manifiesto local de dotnet-ef 10.0.12
├─ Entidad/
│  ├─ Clases/                    # 13 entidades EF Core
│  ├─ Constantes/                # Roles, TipoIdentificacion, FiltroActivo, TipoAutorComentario
│  ├─ DTOs/                      # 58 modelos de lectura/escritura por caso de uso
│  ├─ Excepciones/               # InactiveMechanic, InactiveService, AppointmentOverlap
│  └─ Utilidades/                # Formatos, HorarioAtencion, ReglasCita, CorreoCorporativo, Patrones, Reloj
├─ Data/
│  ├─ MySQLDBContext.cs          # DbSets, relaciones, índices y borrados
│  ├─ MySQLDBContextFactory.cs   # Fábrica design-time para dotnet ef
│  ├─ DbSeeder.cs                # Migraciones + datos demo + Admin Global
│  └─ Migrations/                # Baseline + 4 migraciones incrementales
├─ Logica/
│  ├─ Interfaces/                # 15 contratos de servicio
│  ├─ Servicios/                 # 16 servicios + CustomAuthenticationStateProvider
│  └─ Utilidades/                # PasswordHasher (PBKDF2-SHA256)
├─ Endpoints/
│  └─ AuthEndpoints.cs           # POST /api/auth/login y /api/auth/logout
├─ Components/
│  ├─ App.razor / Routes.razor
│  ├─ Layout/                    # MainLayout, LoginLayout, NavMenu, ReconnectModal
│  ├─ Pages/                     # 20 páginas (ver tabla de rutas)
│  └─ Shared/                    # RedirectToLogin, TransicionCita, ThemeState, VehiculoFormModal
├─ wwwroot/
│  ├─ app.css                    # Tokens “Industrial Clean”, tema claro/oscuro, impresión
│  └─ js/                        # auth.js, theme.js, whatsapp.js
├─ tests/
│  └─ Mecano.Tests/              # xUnit: unitarias + integración con Testcontainers
│     ├─ Unit/                   # Reglas, horario, formatos, correo, hasher, reloj y rentabilidad
│     └─ Integration/            # MySQL 8 efímero y pruebas de CitaService
├─ .github/
│  └─ workflows/ci.yml           # Unitarias en Windows; integración con Docker en Linux
└─ docs/
   └─ PROJECT_STATE.md           # Documento histórico archivado (no es la fuente vigente)
```

### Las 20 páginas

Las páginas viven en `Components/Pages` y subcarpetas por módulo. La tabla completa, con ruta y autorización, está en [Rutas y módulos](#rutas).

---

<a id="requisitos"></a>
## Requisitos

- **.NET SDK 10** (el proyecto apunta a `net10.0`).
- **MySQL 8.0.41** o una versión 8.x compatible. La conexión se configura con Pomelo.
- **Docker Desktop** (opcional) para las pruebas de integración con MySQL efímero. Sin Docker, esas pruebas se omiten.
- **Git** para clonar el repositorio.
- **`dotnet-ef` 10.0.12** como herramienta local (ya declarada en `dotnet-tools.json`).
- **Windows x64** si se va a publicar con el `RuntimeIdentifier` actual (`win-x64`). Para desarrollo en Linux/macOS se puede quitar el RID o publicar con el RID correspondiente.
- Navegador basado en **Chromium (Chrome/Edge)** o Safari para la experiencia completa del campo de contraseña (ver [Limitaciones](#limitaciones)).

### Base de datos

El proyecto aplica las migraciones al arrancar. Basta con que la base exista y el usuario tenga permisos para crear/alterar tablas:

```sql
CREATE DATABASE mecano
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;
```

También se puede dejar que EF Core cree la base si el usuario tiene permisos, pero en un entorno compartido conviene crearla explícitamente.

---

<a id="instalacion"></a>
## Instalación y configuración

### 1. Clonar y restaurar

```bash
git clone https://github.com/Salware-20/Mecano.git
cd Mecano
dotnet restore
dotnet tool restore
```

### 2. Configurar la cadena de conexión

No se debe versionar una contraseña real. Para desarrollo local, la opción recomendada es **user-secrets**:

```bash
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "server=localhost;port=3306;database=mecano;user=root;password=TU_PASSWORD;SslMode=Preferred;"
```

En producción, usar variables de entorno:

```bash
# Windows PowerShell
$env:ConnectionStrings__DefaultConnection="server=TU_HOST;port=3306;database=TU_BD;user=TU_USUARIO;password=TU_PASSWORD;SslMode=Preferred;"

# Linux / contenedor
export ConnectionStrings__DefaultConnection="server=TU_HOST;port=3306;database=TU_BD;user=TU_USUARIO;password=TU_PASSWORD;SslMode=Preferred;"
```

`appsettings.json` debe quedar con un placeholder, no con credenciales reales:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "server=localhost;port=3306;database=mecano;user=root;password=CAMBIAR;SslMode=Preferred;"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

> **Importante:** el árbol de trabajo actual contiene una cadena de conexión de hosting en `appsettings.json`. Antes de publicar el repositorio o desplegar, **rotar esa contraseña** y moverla a user-secrets o variables de entorno. Este README no reproduce el valor.

### 3. Configurar el seed de desarrollo

`appsettings.Development.json` controla la base de datos de desarrollo:

```json
{
  "DatabaseSettings": {
    "ResetOnStartup": false,
    "SeedDemoData": true
  }
}
```

| Clave | Efecto |
|---|---|
| `ResetOnStartup` | Si es `true`, **elimina la base** antes de migrar. Solo se permite en `Development`; el seeder lanza una excepción si se intenta en otro entorno. |
| `SeedDemoData` | Si es `true` y la tabla `Categorias` está vacía, siembra categorías, servicios, repuestos, mecánicos, clientes, vehículos y 53 citas. Si se omite, el valor por defecto es `true` en Development y `false` en el resto. |

El **Administrador Global** se asegura en cada arranque, aunque el seed demo esté desactivado. Sus credenciales se pueden sobreescribir:

```bash
dotnet user-secrets set "Seed:GlobalAdmin:Email" "admin@tu-dominio.cr"
dotnet user-secrets set "Seed:GlobalAdmin:Password" "UNA_CLAVE_LARGA_Y_UNICA"
```

### 4. Zona horaria del taller

La aplicación no usa la hora del navegador ni la del servidor para decidir “hoy”: el reloj de negocio se resuelve con la zona horaria configurada.

```json
{
  "ZonaHoraria": "America/Costa_Rica"
}
```

| Clave | Efecto |
|---|---|
| `ZonaHoraria` | Identificador IANA (o de Windows) de la zona del taller. Si se omite, se usa `America/Costa_Rica`. Si el identificador no existe en el servidor, el arranque falla con un mensaje explícito en lugar de caer a la hora del host. |

- Se puede sobrescribir con la variable de entorno `ZonaHoraria`.
- Afecta la fecha de “hoy” para agendar, los sellos de creación/auditoría y la etiqueta de zona de los reportes.
- `Cita.Fecha`, `HoraInicio` y `HoraFin` son hora de pared del taller: no se convierten a UTC al guardar ni al leer.
- En reportes, las marcas de tiempo usan 12 horas con segundos y cultura `es-CR` (`06/12/2026 02:40:30 p. m.`); los horarios de agenda conservan `hh:mm tt` sin segundos.

### 5. Data Protection

`Program.cs` persiste las llaves de Data Protection en:

```text
App_Data/Keys/
```

Eso evita que las cookies de autenticación se invaliden cuando el proceso se recicla o el hosting reinicia la aplicación. La carpeta debe ser **persistente y escribible** en producción. No debe versionarse: agregar `App_Data/` al `.gitignore` si se genera localmente.

### 6. Migraciones

La aplicación ejecuta `Database.MigrateAsync()` al arrancar. Para trabajar con migraciones manualmente:

```bash
dotnet ef migrations add NombreDelCambio --output-dir Data/Migrations
dotnet ef database update
```

La fábrica design-time (`Data/MySQLDBContextFactory.cs`) usa `MECANO_DESIGN_CONNECTION` o una cadena ficticia, de modo que `dotnet ef` no necesita leer `appsettings.json` ni una base real para generar la migración.

El historial actual es un **baseline** (`20261025052645_InitialCreate`) más cuatro migraciones incrementales:

- `20261103175908_AgregarRolUsuarioAuditoria`
- `20261108042248_AgregarEdicionComentario`
- `20261205011821_AgregarPrecioAcordadoCita`
- `20261206162654_AgregarRepuestosStock`

---

<a id="ejecucion"></a>
## Ejecución

### Perfiles de lanzamiento

| Perfil | URLs |
|---|---|
| `http` | `http://localhost:5023` |
| `https` | `https://localhost:7274` y `http://localhost:5023` |

```bash
dotnet run --launch-profile http
# http://localhost:5023

dotnet run --launch-profile https
# https://localhost:7274
```

Al arrancar se aplican las migraciones pendientes y, si corresponde, el seed. La primera ejecución puede tardar unos segundos porque el hash PBKDF2 se calcula para las cuentas sembradas.

### Dominio local `mecano`

El proyecto permite usar un dominio local para pruebas. Agregar al archivo `hosts` de Windows (`C:\Windows\System32\drivers\etc\hosts`, requiere permisos de administrador):

```text
127.0.0.1  mecano
```

Luego arrancar ampliando el binding, porque el perfil solo fija `localhost`:

```bash
dotnet run --launch-profile http -- --urls "http://mecano:5023"
```

Y abrir `http://mecano:5023`. En macOS/Linux el archivo equivalente es `/etc/hosts`.

---

<a id="datos-demo"></a>
## Datos de demostración

Con `DatabaseSettings:SeedDemoData` activo y la base vacía, el seeder crea:

- 4 categorías: Frenos, Motor, Suspensión y Mantenimiento General.
- 8 servicios con precios en colones y duraciones entre 30 y 120 minutos.
- 8 repuestos de demostración (frenos, motor, suspensión, eléctrico y accesorios) con código, costo, precio, stock y mínimo.
- 5 mecánicos (4 activos y 1 inactivo).
- 3 clientes y 5 vehículos.
- 53 citas: 3 base y 50 de demostración, distribuidas entre días pasados, el día actual y días futuros, con los cinco estados.

### Cuentas sembradas

| Cuenta | Correo | Contraseña | Rol | Nota |
|---|---|---|---|---|
| Administrador Global | `adminglobal@mecano.cr` | `AdminGlobal123*` | Administrador + `EsAdminGlobal` | Se crea/actualiza en cada arranque. |
| Mecánico | `carlos@mecano.cr` | `Mecanico123*` | Mecánico | Especialidad Frenos. |
| Mecánico | `maria@mecano.cr` | `Mecanico123*` | Mecánico | Especialidad Motor. |
| Mecánico | `jose@mecano.cr` | `Mecanico123*` | Mecánico | Especialidad Suspensión. |
| Mecánico | `ana@mecano.cr` | `Mecanico123*` | Mecánico | Especialidad Mantenimiento General. |
| Mecánico | `pedro@mecano.cr` | `Mecanico123*` | Mecánico | **Inactivo**; sirve para probar badges y reasignación. |

> **Advertencia:** estas credenciales son de demostración y están documentadas en el código. Cambiarlas antes de cualquier despliegue real. El Administrador Global se puede configurar con `Seed:GlobalAdmin:Email` y `Seed:GlobalAdmin:Password`; los mecánicos demo se siembran solo cuando la base está vacía.

### Qué se puede probar

- Entrar como Administrador Global y revisar `/`, `/agendar`, `/citas`, `/clientes`, `/categorias`, `/repuestos`, `/mecanicos`, `/administradores` y `/auditoria`.
- Agregar repuestos a una cita finalizada o activa, cambiar cantidades y verificar el descuento/devolución de stock y la utilidad en `/`.
- Entrar como un mecánico y revisar `/mecanico`, `/mecanico/citas`, `/perfil` y la ficha de una cita asignada.
- Desactivar un mecánico y comprobar que sus citas siguen visibles con badge `Inactivo` y que se pueden reasignar.
- Cancelar una cita con menos de 24 horas y verificar el evento `CANCELAR_CITA_TARDIA` en auditoría.
- Editar un comentario una vez y comprobar que la segunda edición se rechaza.

---

<a id="roles"></a>
## Roles y permisos

### Modelo de roles

| Rol | Origen | Alcance |
|---|---|---|
| **Administrador** | Tabla `Administradors` | Operación general del taller. |
| **Administrador Global** | `Administradors.EsAdminGlobal = true` + claim `EsAdminGlobal=true` | Todo lo del Administrador, más staff y auditoría. |
| **Mecánico** | Tabla `Mecanico` | Su panel, su agenda y las citas donde está asignado. |

El claim `NameIdentifier` guarda el ID del administrador o del mecánico. El claim `Role` usa los valores `Administrador` y `Mecanico`. El claim `EsAdminGlobal` solo existe cuando corresponde.

### Matriz de permisos

| Capacidad | Admin Global | Administrador | Mecánico |
|---|:---:|:---:|:---:|
| Iniciar sesión | Sí | Sí | Sí |
| Panel global `/` | Sí | Sí | No (se redirige a `/mecanico`) |
| Panel propio `/mecanico` | No | No | Sí |
| Agendar cita | Sí | Sí | No |
| Listado general de citas | Sí | Sí | No |
| Ficha de cita | Sí | Sí | Solo si está asignado |
| Confirmar cita | Sí | Sí | No |
| Cancelar cita | Sí | Sí | No |
| Iniciar / finalizar cita | Sí | Sí | Solo si está asignado |
| Reprogramar cita | Sí | Sí | No |
| CRUD de clientes | Sí | Sí | No |
| Ver ficha de cliente | Sí | Sí | Sí, vista recortada y solo sus citas |
| CRUD de vehículos | Sí | Sí | No |
| Transferir vehículo | Sí | Sí | No |
| CRUD de categorías y servicios | Sí | Sí | No |
| Catálogo y stock de repuestos | Sí | Sí | No |
| Ver repuestos de una cita | Sí | Sí | Solo nombre, código y cantidad |
| CRUD de mecánicos | Sí | Sí | No |
| Gestionar staff | Sí | No | No |
| Ver auditoría | Sí | No | No |
| Comentarios internos | Sí | Sí | Sí |
| Editar/eliminar comentario | Solo el autor, una edición | Solo el autor, una edición | Solo el autor, una edición |
| Editar perfil | Sí | Sí | No (datos de solo lectura) |
| Cambiar contraseña | Sí | Sí | Sí |
| Informes imprimibles | Sí | Sí | No |

### Políticas de autorización

```csharp
options.AddPolicy("Administrador", policy =>
    policy.RequireRole(Roles.Administrador));

options.AddPolicy("AdminGlobal", policy =>
    policy.RequireRole(Roles.Administrador)
          .RequireClaim("EsAdminGlobal", "true"));
```

- `/administradores` y `/auditoria` usan la política `AdminGlobal`.
- El resto de páginas administrativas usan `[Authorize(Roles = Roles.Administrador)]`.
- Las páginas del mecánico usan `[Authorize(Roles = Roles.Mecanico)]`.
- `Routes.razor` usa `AuthorizeRouteView`: si el usuario es anónimo, redirige a `/login`; si está autenticado pero no tiene permiso, muestra el acceso denegado.

---

<a id="rutas"></a>
## Rutas y módulos

### Páginas Blazor

| Ruta | Página | Autorización | Propósito |
|---|---|---|---|
| `/` | `Home.razor` | Administrador; el Mecánico se redirige | Panel de control con KPIs, gráficos e informe imprimible. |
| `/login` | `Login.razor` | Anónima | Inicio de sesión; respeta `ReturnUrl` local. |
| `/agendar` | `AgendarCita.razor` | Administrador | Tablero semanal y modal de agendado. Acepta `?clienteId=N`. |
| `/citas` | `Citas.razor` | Administrador | Listado paginado con filtros. |
| `/citas/{Id:int}` | `CitaDetalle.razor` | Administrador / Mecánico | Ficha, edición, reprogramación y transiciones. |
| `/clientes` | `Clientes.razor` | Administrador | Listado, búsqueda, paginación y panel expandible. |
| `/clientes/{Id:int}` | `ClienteDetalle.razor` | Administrador / Mecánico | Ficha, vehículos, citas y comentarios. |
| `/vehiculos/{Id:int}` | `VehiculoDetalle.razor` | Administrador | Ficha, historial, edición, reporte y transferencia. |
| `/categorias` | `Categorias.razor` | Administrador | CRUD de categorías. |
| `/categorias/{Id:int}` | `CategoriaDetalle.razor` | Administrador | Servicios de la categoría y su estado. |
| `/repuestos` | `Repuestos.razor` | Administrador | Catálogo, existencias, ajustes de stock y bajas lógicas. |
| `/mecanicos` | `Mecanicos.razor` | Administrador | CRUD de mecánicos. |
| `/mecanico` | `PanelMecanico.razor` | Mecánico | KPIs y carga semanal propios. |
| `/mecanico/citas` | `MisCitas.razor` | Mecánico | Agenda paginada solo de sus citas. |
| `/perfil` | `Perfil.razor` | Administrador / Mecánico | Datos personales y cambio de contraseña. |
| `/administradores` | `Administradores.razor` | Política `AdminGlobal` | Alta, edición y estado del staff. |
| `/auditoria` | `Auditoria.razor` | Política `AdminGlobal` | Visor de auditoría y reporte `mailto:`. |
| `/acceso-denegado` | `AccesoDenegado.razor` | Anónima | Pantalla de acceso denegado. |
| `/not-found` | `NotFound.razor` | Anónima | Página 404 re-ejecutada por el pipeline. |
| `/Error` | `Error.razor` | Anónima | Página de error no controlado. |

### Layouts

- `MainLayout`: sidebar, header, toggle de tema y menú de usuario; se usa en las páginas autenticadas.
- `LoginLayout`: layout anónimo sin sidebar; se usa en Login y Acceso Denegado.
- `NavMenu`: menú consciente del rol. El mecánico ve **Panel**, **Mis citas** y **Mi perfil**; el administrador ve el menú de gestión. **Administradores** se anida en un `AuthorizeView` con política `AdminGlobal`.
- `ReconnectModal`: modal de reconexión del circuito Blazor.

---

<a id="api"></a>
## API HTTP

La aplicación no expone una API REST del dominio. Las páginas Blazor consumen los servicios directamente. Solo hay dos endpoints para la sesión:

| Método | Ruta | Autorización | Descripción |
|---|---|---|---|
| `POST` | `/api/auth/login` | Anónima | Valida correo/contraseña, crea la cookie y devuelve el usuario. |
| `POST` | `/api/auth/logout` | Requiere cookie | Elimina la cookie de sesión. |

### `POST /api/auth/login`

```json
{
  "email": "adminglobal@mecano.cr",
  "password": "AdminGlobal123*"
}
```

Respuestas:

| Código | Cuándo |
|---|---|
| `200` | Credenciales válidas. Devuelve `{ message, user: { id, nombre, email, rol } }`. |
| `401` | Campos vacíos o credenciales inválidas. |
| `503` | La base de datos no está disponible (`ServicioNoDisponibleException`). |
| `500` | Error inesperado. |

La cookie se emite con `HttpOnly`, `SameSite=Lax`, expiración de 8 horas y `SlidingExpiration`. El detalle de seguridad está en [Seguridad y auditoría](#seguridad).

### `POST /api/auth/logout`

Requiere estar autenticado. Elimina la cookie y devuelve `200`.

> Las rutas `/api/*` están excluidas de `UseStatusCodePagesWithReExecute` para que conserven su código real (por ejemplo, el `401` del login) y no se conviertan en un `400` de Blazor.

---

<a id="modelo-datos"></a>
## Modelo de datos

### Entidades

| Entidad | Clave | Campos relevantes | Notas |
|---|---|---|---|
| `Administrador` | `AdministradorId` | Cédula, tipo, nombre, email, correo de notificaciones, hash, teléfono, activo, `EsAdminGlobal` | No tiene relación FK con otras entidades. El email de login es único a nivel de servicio. |
| `Mecanico` | `MecanicoId` | Cédula, tipo, nombre, email, hash, teléfono, `EspecialidadId`, activo, motivo de desactivación | `EspecialidadId` apunta a `Categoria`. |
| `Cliente` | `ClienteId` | Cédula, tipo, nombre, teléfono, correo, dirección, fecha de registro, activo | No tiene login. Índice único compuesto `(CedulaIdentidad, TipoIdentificacion)`. |
| `Vehiculo` | `VehiculoId` | `ClienteId`, placa, marca, modelo, año, kilometraje, color, notas, activo | Placa única. `ClienteId` es opcional para permitir la transferencia. |
| `Categoria` | `CategoriaId` | Nombre, descripción | Agrupa servicios y especialidades de mecánicos. Sin borrado lógico propio. |
| `Servicio` | `ServicioId` | Nombre, descripción, **precio de catálogo**, duración, activo, `CategoriaId` | Precio `decimal(10,2)`; duración en minutos. El precio solo se copia a citas nuevas. |
| `Repuesto` | `RepuestoId` | Nombre, código único opcional, descripción, **costo**, **precio de venta**, stock, stock mínimo, activo | Costo y precio `decimal(10,2)`. La baja es lógica; un repuesto con historial no se borra. |
| `Cita` | `CitaId` | Cliente, vehículo, servicio, **precio acordado**, fecha, hora inicio/fin, estado, notas, fecha de creación | El estado inicial es `Pendiente`. `PrecioAcordado` es una instantánea del precio al agendar. `HoraFin` se calcula con la duración del servicio. |
| `CitaMecanico` | `(CitaId, MecanicoId)` | — | Tabla de unión N:M; permite varios mecánicos por cita. |
| `CitaRepuesto` | `CitaRepuestoId` | Cita, repuesto, cantidad, **precio unitario**, **costo unitario**, `CobrarAlCliente`, fecha de agregado | Instantánea de costo/precio por línea. `CitaId + RepuestoId` es único: agregar el mismo repuesto acumula cantidad. |
| `Comentario` | `ComentarioId` | Cliente, texto, fecha/hora, autor, tipo de autor, `EditadoEn` | `EditadoEn` nulo = nunca editado; una sola edición permitida. |
| `NotificacionLog` | `NotificacionLogId` | Cita, destinatario, asunto, cuerpo, fecha, enviado | Estructura preparada; el envío real no está implementado. |
| `AuditoriaLog` | `Id` (long) | Fecha/hora, tipo de acción, usuario, rol, entidad, ID de entidad, detalles | Snapshots del actor. Índices por fecha y por entidad. |

### Diagrama entidad-relación

```mermaid
erDiagram
    CLIENTE ||--o{ VEHICULO : posee
    CLIENTE ||--o{ CITA : agenda
    CLIENTE ||--o{ COMENTARIO : recibe
    VEHICULO ||--o{ CITA : participa
    SERVICIO ||--o{ CITA : define
    REPUESTO ||--o{ CITA_REPUESTO : usa
    CITA ||--o{ CITA_REPUESTO : incluye
    CATEGORIA ||--o{ SERVICIO : agrupa
    CATEGORIA ||--o{ MECANICO : especialidad
    CITA ||--o{ CITA_MECANICO : asigna
    MECANICO ||--o{ CITA_MECANICO : atiende
    CITA ||--o{ NOTIFICACION_LOG : registra

    CLIENTE {
        int ClienteId PK
        string CedulaIdentidad
        string TipoIdentificacion
        string NombreCompleto
        string Telefono
        string Correo
        bool Activo
    }

    VEHICULO {
        int VehiculoId PK
        int ClienteId FK
        string Placa
        string Marca
        string Modelo
        int Anio
        int Kilometraje
        bool Activo
    }

    SERVICIO {
        int ServicioId PK
        int CategoriaId FK
        string Nombre
        decimal Precio
        int DuracionMinutos
        bool Activo
    }

    REPUESTO {
        int RepuestoId PK
        string Nombre
        string Codigo
        decimal Costo
        decimal PrecioVenta
        int Stock
        int StockMinimo
        bool Activo
    }

    CATEGORIA {
        int CategoriaId PK
        string Nombre
        string Descripcion
    }

    MECANICO {
        int MecanicoId PK
        int EspecialidadId FK
        string Nombre
        string Email
        bool Activo
    }

    CITA {
        int CitaId PK
        int ClienteId FK
        int VehiculoId FK
        int ServicioId FK
        decimal PrecioAcordado
        datetime Fecha
        time HoraInicio
        time HoraFin
        string Estado
        string NotasAdmin
    }

    CITA_REPUESTO {
        int CitaRepuestoId PK
        int CitaId FK
        int RepuestoId FK
        int Cantidad
        decimal PrecioUnitario
        decimal CostoUnitario
        bool CobrarAlCliente
    }

    CITA_MECANICO {
        int CitaId PK
        int MecanicoId PK
    }

    COMENTARIO {
        int ComentarioId PK
        int ClienteId FK
        string Texto
        string AutorNombre
        string AutorTipo
        datetime EditadoEn
    }

    NOTIFICACION_LOG {
        int NotificacionLogId PK
        int CitaId FK
        string DestinatarioCorreo
        bool EnviadoExitosamente
    }

    AUDITORIA_LOG {
        long Id PK
        datetime FechaHora
        string TipoAccion
        string UsuarioId
        string UsuarioRol
        string EntidadAfectada
        string EntidadId
        string Detalles
    }
```

`Administrador` y `AuditoriaLog` no tienen relaciones FK: el primero es una cuenta independiente y el segundo guarda snapshots para no depender de que la entidad siga existiendo.

### Relaciones y borrado

| Relación | FK | Comportamiento |
|---|---|---|
| `Cliente → Cita` | `Cita.ClienteId` | `Cascade` |
| `Cliente → Vehiculo` | `Vehiculo.ClienteId` | `Cascade` |
| `Cliente → Comentario` | `Comentario.ClienteId` | `Cascade` |
| `Vehiculo → Cita` | `Cita.VehiculoId` | `Restrict` |
| `Servicio → Cita` | `Cita.ServicioId` | `Restrict` |
| `Categoria → Servicio` | `Servicio.CategoriaId` | `SetNull` |
| `Categoria → Mecanico` | `Mecanico.EspecialidadId` | `Restrict` |
| `Cita → CitaMecanico` | `CitaMecanico.CitaId` | `Cascade` |
| `Mecanico → CitaMecanico` | `CitaMecanico.MecanicoId` | `Restrict` |
| `Cita → CitaRepuesto` | `CitaRepuesto.CitaId` | `Cascade` |
| `Repuesto → CitaRepuesto` | `CitaRepuesto.RepuestoId` | `Restrict`; impide borrar un repuesto con historial |
| `Cita → NotificacionLog` | `NotificacionLog.CitaId` | `Cascade` |

### Índices

- **Único** en `Cliente(CedulaIdentidad, TipoIdentificacion)`: la identidad es única dentro de su tipo de documento.
- **Único** en `Vehiculo(Placa)`.
- **Único** en `Repuesto(Codigo)`: el código es opcional; MySQL permite varios `NULL`.
- **Único** en `CitaRepuesto(CitaId, RepuestoId)`: una cita acumula cantidades en una sola línea por repuesto.
- Índice en `Repuesto(Activo)`.
- Índice en `AuditoriaLog(FechaHora)`.
- Índice compuesto en `AuditoriaLog(EntidadAfectada, EntidadId)`.
- Índice en `Comentario(ClienteId)`.
- Índice compuesto en `Cita(Fecha, Estado)`: acelera los reportes por período y estado.

### Invariantes de almacenamiento

- `Cliente.CedulaIdentidad` y `Cliente.Telefono` se guardan **solo con dígitos**.
- `Vehiculo.Placa` se guarda en **mayúsculas y sin guiones** (`ABC123`); el formato legible (`ABC-123`) es de presentación.
- `Servicio.Precio` se guarda como `decimal(10,2)` y se presenta en colones; es el precio **de catálogo**.
- `Repuesto.Costo` y `Repuesto.PrecioVenta` se guardan como `decimal(10,2)`. `Stock` nunca debe quedar negativo: las salidas usan una actualización condicional.
- `Cita.PrecioAcordado` se guarda como `decimal(10,2)` y es una **instantánea** del precio del servicio al agendar (o al cambiar de servicio). No se recalcula al leer la cita.
- `CitaRepuesto.PrecioUnitario` y `CitaRepuesto.CostoUnitario` son **instantáneas** tomadas del catálogo al agregar la línea; no se recalculan si el catálogo cambia después.
- `Cita.Fecha` es una fecha local; `HoraInicio` y `HoraFin` son `TimeOnly` de pared del taller. Los sellos como `Cita.FechaCreacion`, `Repuesto.FechaCreacion` y `AuditoriaLog.FechaHora` usan la hora local del taller provista por `IReloj`, no UTC.
- `Comentario.AutorNombre` es una **instantánea** del nombre del autor; no se resuelve luego por ID.

---

<a id="reglas-negocio"></a>
## Reglas de negocio

### 1. Horario y agenda

- El taller atiende de **lunes a sábado, de 08:00 a 18:00**.
- **Domingo cerrado**: no se pueden agendar ni reprogramar citas.
- No se permiten fechas pasadas.
- En el día actual, la hora de inicio debe ser posterior a la hora actual.
- `HoraFin = HoraInicio + Servicio.DuracionMinutos`.
- La cita debe terminar **a más tardar a las 18:00**.
- La duración sale del servicio; el precio se copia al agendar y queda congelado en `Cita.PrecioAcordado`.

### 2. Solapes y mecánicos

- Una cita ocupa el tramo para **todos** los mecánicos asignados.
- Si **cualquiera** de los mecánicos ya tiene una cita activa en ese horario, se rechaza la cita completa.
- Para detectar solapes se ignoran las citas `Cancelado` y `Finalizado`; las `Pendiente`, `Confirmado` y `EnProceso` sí bloquean.
- Al reprogramar, la cita que se está moviendo no se compara consigo misma.
- Una cita debe tener **al menos un mecánico**.
- Todos los mecánicos deben estar **activos** y pertenecer a la **misma especialidad**.
- La interfaz solo ofrece servicios de la especialidad de los mecánicos elegidos y solo servicios activos.
- El servicio debe existir y estar **activo** para agendar.

### 3. Estados de la cita

```text
Pendiente ──► Confirmado ──► EnProceso ──► Finalizado
    │              │              │
    └──────────────┴──────────────┴──► Cancelado
```

| Estado actual | Estado destino | Quién puede |
|---|---|---|
| `Pendiente` | `Confirmado` | Administrador |
| `Pendiente` | `Cancelado` | Administrador |
| `Confirmado` | `EnProceso` | Administrador o mecánico asignado |
| `Confirmado` | `Cancelado` | Administrador |
| `EnProceso` | `Finalizado` | Administrador o mecánico asignado |
| `EnProceso` | `Cancelado` | Administrador |
| `Finalizado` / `Cancelado` | — | Nadie: son terminales |

- **No** se permite saltar de `Pendiente` a `EnProceso`.
- El mecánico solo puede **iniciar** o **finalizar**, y solo si está asignado a la cita.
- Confirmar y cancelar son funciones exclusivas de administración.
- Una cita finalizada o cancelada no se puede volver a modificar.

### 4. Cancelación tardía

- Se considera **tardía** si faltan **menos de 24 horas** para el inicio programado.
- El límite es estricto: exactamente 24 horas **no** es tardía.
- Una cita que ya comenzó también cuenta como cancelación tardía.
- La decisión se toma **siempre en el servidor**; la UI solo muestra el aviso ámbar.
- Se registra como `CANCELAR_CITA_TARDIA` con el detalle de la antelación; si no es tardía, se registra como `CANCELAR_CITA`.

### 5. Reprogramación y edición

- La reprogramación reemplaza fecha, hora y el conjunto de mecánicos.
- Se revalidan horario, duración, solapes y mecánicos activos.
- Los mecánicos inactivos asignados se marcan con badge y se excluyen de la preselección para forzar la reasignación.
- La edición permite cambiar vehículo, servicio y notas administrativas.
- La UI solo ofrece estas acciones para citas que no estén canceladas ni finalizadas.

### 6. Comentarios internos

- Son notas internas de la ficha del cliente; el cliente no las ve ni tiene acceso.
- El texto máximo es de **1000 caracteres**.
- Se guarda el nombre y el tipo de autor (`Administrador` o `Mecanico`) como instantánea.
- **Solo el autor** puede editar o eliminar su comentario.
- Un comentario se puede editar **una única vez**; a partir de ahí, `EditadoEn` queda con fecha y se rechaza otra edición.
- La auditoría guarda el **texto anterior** al editar y el **texto eliminado** al borrar; nunca guarda el texto nuevo.
- Un administrador no puede editar el comentario de otra persona.

### 7. Identificaciones, teléfonos y placas

| Dato | Regla | Almacenamiento | Presentación |
|---|---|---|---|
| Cédula nacional | Exactamente 9 dígitos | Solo dígitos | `1-0111-0111` |
| DIMEX | Entre 11 y 12 dígitos | Solo dígitos | Crudo |
| Pasaporte | Hasta 20 caracteres, no vacío | `Trim`, preserva mayúsculas | Crudo |
| Teléfono | Exactamente 8 dígitos | Solo dígitos | Según la UI |
| Placa | 6 caracteres | Mayúsculas, sin guiones | `ABC-123` |

- La identificación es única por la combinación **(número, tipo)**.
- La placa es única.
- Los correos de staff se componen como `<alias>@mecano.cr`; el dominio es fijo y el alias se normaliza.
- La unicidad de correo se valida en el servicio contra administradores y mecánicos.

### 8. Precios, duraciones, repuestos y rentabilidad

#### Formato

- Los precios se presentan en **colones costarricenses** con formato fijo: punto de miles, coma decimal y decimales dinámicos.
  - `35000` → `₡35.000`
  - `35000.5` → `₡35.000,50`
- Las duraciones se presentan en español legible:
  - `90` → `1 hora 30 minutos`
  - `45` → `45 minutos`
  - `120` → `2 horas`
- Las **marcas de tiempo** de reportes usan 12 horas con segundos (`dd/MM/yyyy hh:mm:ss tt`) y la zona del taller: `06/12/2026 02:40:30 p. m.` Los **horarios de agenda** conservan `hh:mm tt`, sin segundos.

#### Precio acordado (snapshot)

```mermaid
flowchart LR
    S[Servicio.Precio<br/>catálogo actual] -->|al agendar| C[Cita.PrecioAcordado<br/>precio congelado]
    S -.->|cambio posterior| X[No reescribe citas existentes]
    C --> R[Reporte financiero]
```

| Momento | Efecto sobre `Cita.PrecioAcordado` |
|---|---|
| Agendar la cita | Se copia `Servicio.Precio` actual. |
| Cambiar el servicio de la cita | Se copia el precio actual del nuevo servicio. |
| Reprogramar fecha, hora o mecánicos | **No cambia**. |
| Cambiar vehículo o notas | **No cambia**. |
| Actualizar el precio del catálogo | **No cambia** en citas existentes. |
| Finalizar, cancelar o desactivar el servicio | **No cambia**. |

- El precio se congela **por cita**, no por servicio: dos citas del mismo servicio pueden tener precios distintos si se agendaron antes y después de un cambio de catálogo.
- Varios mecánicos en una cita **no multiplican** el precio; la cita tiene un solo servicio y un solo `PrecioAcordado`.
- La ficha muestra el precio acordado y, si difiere, el precio actual del catálogo como referencia.
- Los mensajes de WhatsApp usan el precio acordado, no el precio vivo del catálogo.
- Al cambiar el precio de un servicio se registra `ACTUALIZAR_PRECIO_SERVICIO` en auditoría con el valor anterior y el nuevo.
- Las citas creadas **antes** de la migración se rellenaron con el precio actual del servicio. Es una aproximación: el sistema no guardaba historial de precios y no es posible reconstruir el valor exacto de cada cita antigua.
- `PrecioAcordado` cubre el **servicio/mano de obra**; los repuestos se guardan en líneas aparte. Los repuestos incluidos (`CobrarAlCliente = false`) se consideran parte de ese precio y **no se suman otra vez** al facturado.

#### Repuestos, stock y cobro

El catálogo de repuestos es independiente del catálogo de servicios. Cada repuesto tiene costo de compra, precio de venta, existencias y un mínimo para resaltarlo como **bajo stock**. El mecánico no ve costos ni precios: solo nombre, código y cantidad a instalar.

```mermaid
flowchart LR
    R[Repuesto<br/>costo y precio de catálogo] -->|agregar a la cita| CR[CitaRepuesto<br/>snapshot por línea]
    CR -->|descuenta| S[Stock actual]
    S -->|quitar, reducir o cancelar| D[Devolución al inventario]
    CR -->|CobrarAlCliente = true| F[Total facturado]
    CR -->|costo de todas las líneas| U[Utilidad bruta]
```

| Acción | Efecto en stock | Efecto en la línea |
|---|---|---|
| Agregar un repuesto | Descuenta la cantidad; falla si no hay existencias suficientes. | Crea la línea con precio y costo actuales. Si ya existía, **acumula cantidad** y conserva el snapshot original. |
| Aumentar la cantidad | Descuenta la diferencia. | Actualiza `Cantidad`; no cambia precio ni costo. |
| Reducir la cantidad | Devuelve la diferencia. | Actualiza `Cantidad`. |
| Quitar la línea | Devuelve toda la cantidad. | Elimina la línea y deja el movimiento en auditoría. |
| Cancelar la cita | Devuelve todas las líneas. | Las líneas se conservan para el historial, pero la cita ya no es editable. |
| Finalizar la cita | No devuelve nada: los repuestos quedaron consumidos. | Las líneas quedan congeladas para el reporte. |

- Las salidas usan una actualización condicional (`Stock >= cantidad`) dentro de una transacción; el stock **no puede quedar negativo**.
- El ajuste manual de inventario exige un motivo, acepta cantidades positivas o negativas y registra `AJUSTAR_STOCK_REPUESTO` en auditoría.
- La baja de un repuesto es **lógica** (`Activo = false`): deja de ofrecerse en citas nuevas, pero las líneas históricas y sus costos se conservan.
- Un repuesto asignado a una cita no se puede borrar físicamente (`Restrict`).

**Regla de cobro:** por defecto `CobrarAlCliente = false`. Eso significa que el repuesto está **incluido en el precio acordado** del servicio: no aumenta el ingreso, pero su costo sí reduce la utilidad. Solo las líneas marcadas para cobrar aparte suman al total facturado.

| Caso | ¿Suma al facturado? | ¿Reduce la utilidad? |
|---|---|---|
| Repuesto incluido en el precio acordado | No | Sí, por su costo |
| Repuesto marcado «Cobrar al cliente» | Sí, por `Cantidad × PrecioUnitario` | Sí, por su costo |
| Repuesto con precio de venta `0` (obsequio) | No | Sí, por su costo |
| Repuesto agregado y luego retirado | No | No, la línea desaparece y el stock vuelve |

```text
Total facturado   = PrecioAcordado + Σ(Cantidad × PrecioUnitario de líneas cobradas)
Costo de repuestos = Σ(Cantidad × CostoUnitario de todas las líneas)
Utilidad bruta     = Total facturado − Costo de repuestos
Margen bruto       = Utilidad bruta ÷ Total facturado × 100
```

> La utilidad bruta es una estimación operativa: **no descuenta mano de obra, alquileres, servicios, impuestos ni gastos generales**. No es utilidad neta.

#### Reglas del reporte

| Métrica | Cálculo |
|---|---|
| **Facturado** | Suma de `PrecioAcordado` más los repuestos cobrados de las citas `Finalizado` del período. |
| **Proyectado** | Misma suma para citas `Pendiente`, `Confirmado` y `EnProceso`. |
| **No realizado** | Misma suma para citas `Cancelado`. |
| **Ticket promedio** | Facturado / cantidad de citas finalizadas; `0` si no hay finalizadas. |
| **Repuestos cobrados** | Suma de `Cantidad × PrecioUnitario` de las líneas con `CobrarAlCliente = true` en citas finalizadas. |
| **Costo de repuestos** | Suma de `Cantidad × CostoUnitario` de **todas** las líneas de citas finalizadas, se cobren o no. |
| **Utilidad bruta** | Facturado − costo de repuestos. |
| **Margen bruto** | Utilidad bruta / facturado × 100; `0` si no hay facturado. |
| **Ingresos por servicio** | Agrupación de citas finalizadas por `ServicioId`; incluye el servicio y los repuestos cobrados, ordenada de mayor a menor. |
| **Ingresos por día** | Agrupación de citas finalizadas por `Cita.Fecha`; los días sin ingresos aparecen en `0`. |
| **Utilidad por repuesto** | Agrupación de líneas de citas finalizadas por repuesto: cantidad, cobrado, costo y `Utilidad = Cobrado − Costo`. |

- El período se toma por **`Cita.Fecha`** (fecha del servicio), no por fecha de creación ni de finalización.
- `Finalizado` significa **trabajo terminado**, no pago recibido. El sistema no registra pagos, facturas, IVA, descuentos, abonos ni moneda extranjera; por eso el reporte habla de **facturado/estimado**, no de cobrado.
- Las canceladas se muestran como **no realizado** y no suman al facturado. Si se devolvieron repuestos al cancelar, su costo tampoco se descuenta de la utilidad del período.
- El CSV incluye **todas** las citas del período (todos los estados) con precio acordado, detalle de repuestos, repuestos cobrados, costo, total facturado y utilidad, para poder conciliar el detalle contra los totales.
- El reporte es visible para el rol **Administrador** en el dashboard (`/`). El mecánico sigue sin ver precios ni costos; en la ficha de su cita solo ve los repuestos a instalar.

#### Semántica de facturado, proyectado y no realizado

- **Facturado**: citas `Finalizado` del período. Suma de `TotalFacturado`.
- **Proyectado**: citas `Pendiente`, `Confirmado` y `EnProceso`. Misma suma sobre esas citas.
- **No realizado**: citas `Cancelado`. Misma suma sobre esas citas.
- “Facturado” significa **trabajo terminado**, no pago recibido. El sistema no registra pagos, facturas, IVA, descuentos, abonos ni moneda extranjera.

#### Descomposición del total facturado

```text
Facturado = IngresosServiciosFacturados + RepuestosCobrados
```

- `IngresosServiciosFacturados` = Σ `PrecioAcordado` de las citas finalizadas.
- `RepuestosCobrados` = Σ `Cantidad × PrecioUnitario` de las líneas con `CobrarAlCliente = true`.
- `RepuestosCobrados` es **parte** del total facturado, no un monto adicional.

#### Fórmulas por cita y por período

```text
Por cita:
  Repuestos cobrados = Σ (Cantidad × PrecioUnitario) de líneas con CobrarAlCliente = true
  Costo de repuestos = Σ (Cantidad × CostoUnitario) de todas las líneas
  Total facturado    = PrecioAcordado + Repuestos cobrados
  Utilidad bruta     = Total facturado − Costo de repuestos

Por período (sobre las citas del período):
  Facturado      = Σ TotalFacturado de las citas Finalizado
  Proyectado     = Σ TotalFacturado de las citas Pendiente/Confirmado/EnProceso
  No realizado   = Σ TotalFacturado de las citas Cancelado
  Utilidad bruta = Facturado − Costo de repuestos (solo sobre finalizadas)
  Margen bruto   = Utilidad bruta ÷ Facturado × 100
  Ticket promedio = Facturado ÷ número de citas finalizadas
```

Ejemplo con una cita de servicio ₡20.000, dos filtros cobrados de ₡9.000 cada uno y dos pastillas incluidas de costo ₡18.000:

- Servicio: ₡20.000
- Repuestos cobrados: ₡18.000
- Total facturado: ₡38.000
- Costo de repuestos: ₡27.000
- Utilidad bruta: ₡11.000

La fila de pastillas (incluidas) no suma al total facturado, pero su costo sí resta.

#### Ticket promedio y margen bruto

- `Ticket promedio` = Facturado ÷ número de citas finalizadas; `0` si no hay finalizadas.
- `Margen bruto` = Utilidad bruta ÷ Facturado × 100; `0` si no hay facturado.
- Ambos se calculan sobre las citas finalizadas.

#### Utilidad por repuesto

| Métrica | Cálculo |
|---|---|
| **Cantidad** | Σ cantidades usadas en las citas finalizadas |
| **Cobrado** | Σ(Cantidad × PrecioUnitario) solo de líneas con `CobrarAlCliente = true` |
| **Costo** | Σ(Cantidad × CostoUnitario) de todas las líneas |
| **Utilidad** | Cobrado − Costo |

- Las líneas incluidas tienen `Cobrado = 0`, por lo que su utilidad es negativa (el costo sí se descuenta).
- La suma de las utilidades por repuesto **no es** la utilidad bruta global: la global suma también el ingreso del servicio.

Ejemplo con los dos filtros y las pastillas incluidas:

| Repuesto | Cobrado | Costo | Utilidad |
|---|---:|---:|---:|
| Filtro de aceite | ₡18.000 | ₡9.000 | ₡9.000 |
| Pastillas de freno | ₡0 | ₡18.000 | −₡18.000 |

#### Gráficos financieros

- **Ingresos por servicio**: agrupa las citas finalizadas por `ServicioId`; `Ingresos` = Σ `TotalFacturado`; se ordena de mayor a menor e incluye los 8 servicios con mayores ingresos.
- **Ingresos por día**: agrupa las citas finalizadas por `Cita.Fecha`; cada día del período aparece, con `0` si no tuvo ingresos (serie continua).
- El período se toma por `Cita.Fecha` (fecha del servicio), no por fecha de finalización.

#### CSV del reporte financiero

- Columnas: `CitaId;Fecha;HoraInicio;HoraFin;Cliente;Vehiculo;Placa;Servicio;Mecanicos;Estado;PrecioAcordado;Repuestos;RepuestosCobrados;CostoRepuestos;TotalFacturado;UtilidadBruta`
- Separador `;` y UTF-8 con BOM (para Excel en configuración regional española).
- Fechas `dd/MM/yyyy`, horas en 24 h, montos con dos decimales.
- El campo `Repuestos` describe cada línea, por ejemplo `Filtro de aceite x2 (cobrado); Pastillas de freno x1 (incluido)`.
- Se neutraliza la inyección de fórmulas (si un texto empieza por `=`, `+`, `-` o `@`, se antepone `'`) y se escapan `;`, comillas y saltos de línea.
- El CSV incluye **todas** las citas del período (todos los estados). Para conciliar contra “Facturado” hay que filtrar `Estado = Finalizado`.

#### Informe imprimible

- Se genera con `window.print()` desde el dashboard; el navegador permite “Guardar como PDF”.
- El informe tiene un encabezado propio (“Informe de Ocupación, Métricas y Finanzas del Taller”) con fecha, período financiero y hora de generación, y muestra la ocupación y las finanzas del período seleccionado.

#### Casos límite

- Repuestos incluidos (`CobrarAlCliente = false`): no suman al total facturado, pero su costo sí reduce la utilidad.
- Repuesto con precio de venta `0` (obsequio): no suma ingreso, pero su costo reduce la utilidad.
- El período se toma por `Cita.Fecha`; finalizar una cita de un período pasado cambia retroactivamente el total de ese período.
- Las citas previas a la migración tienen `PrecioAcordado` aproximado (precio actual del servicio al migrar).

### 9. Bajas lógicas

- Clientes, vehículos, mecánicos, administradores, servicios y repuestos usan `Activo` como baja lógica.
- Al desactivar un **cliente**, sus vehículos activos pasan también a inactivos; el historial de citas se conserva.
- Un cliente inactivo puede seguir apareciendo en el agendado con advertencia visual (contrato heredado); no se bloquea la creación de la cita.
- Un **vehículo** inactivo conserva su historial. La transferencia a otro cliente se bloquea si tiene citas futuras activas y, al transferirlo, se reactiva.
- Un **mecánico** inactivo no se puede asignar a citas nuevas; sus citas existentes se muestran con badge y se pueden reasignar. La desactivación exige un motivo.
- Un **servicio** inactivo no se puede agendar; las citas existentes muestran la insignia “Servicio inactivo”.
- Un **repuesto** inactivo no se puede agregar a citas nuevas; las líneas existentes conservan su nombre, costo y precio congelados.
- Un **administrador** no puede desactivar su propia cuenta ni al Administrador Global. El borrado definitivo se bloquea si tiene auditorías registradas.
- Las sesiones de usuarios desactivados se invalidan en la siguiente revalidación (cada 10 minutos).

### 10. Ocupación del panel

- Se suman los minutos de las citas **no canceladas** (incluidas las finalizadas) multiplicados por la cantidad de mecánicos asignados.
- El denominador es `mecánicos activos × 600 minutos` (10 horas por día laboral).
- Los domingos el taller está cerrado y la ocupación se reporta como cerrada.
- `MecanicosEnAgenda` cuenta los mecánicos distintos con citas ese día; no es lo mismo que `MecanicosActivos`.

---

<a id="seguridad"></a>
## Seguridad y auditoría

### Autenticación por cookies

| Opción | Valor actual |
|---|---|
| `HttpOnly` | `true` |
| `SecurePolicy` | `SameAsRequest` |
| `SameSite` | `Lax` |
| `ExpireTimeSpan` | 8 horas |
| `SlidingExpiration` | `true` |
| `LoginPath` | `/login` |
| `AccessDeniedPath` | `/acceso-denegado` |

La cookie se emite desde `AuthEndpoints` con `IsPersistent = true` y `ExpiresUtc = ahora + 8 h`.

> `SameAsRequest` permite que la cookie funcione en el hosting HTTP compartido. En producción real se debe servir **siempre por HTTPS** para que la cookie viaje con `Secure`. El `UseHttpsRedirection()` está comentado en `Program.cs` precisamente por el despliegue HTTP actual.

### Claims

| Claim | Contenido |
|---|---|
| `NameIdentifier` | ID del administrador o del mecánico. |
| `Name` | Nombre visible. |
| `Email` | Correo de login. |
| `Role` | `Administrador` o `Mecanico`. |
| `EsAdminGlobal` | `"true"` solo para el Administrador Global. |

### Revalidación de sesión

`CustomAuthenticationStateProvider` hereda de `RevalidatingServerAuthenticationStateProvider`:

- Revalida cada **10 minutos**.
- Busca el ID en `Administradors` y luego en `Mecanico`.
- Si el usuario fue eliminado o desactivado, devuelve `false` y el circuito deja de considerarlo autenticado.
- Usa `IServiceScopeFactory` para crear un scope corto y no mantener un `DbContext` vivo durante todo el circuito.

### Hash de contraseñas

- Algoritmo: **PBKDF2-SHA256**.
- Salt: 16 bytes aleatorios.
- Hash: 32 bytes.
- Iteraciones: **310 000**.
- Formato almacenado: `{saltBase64}${hashBase64}`.
- `PasswordHasher` es la fuente única del algoritmo; `AuthServices` y los servicios de usuarios lo reutilizan.

> **Deuda de seguridad:** `AuthServices.VerifyPassword` todavía acepta hashes sin `$` comparando en texto plano (compatibilidad con datos legados) y registra una advertencia. Esa rama debe eliminarse y migrar los hashes existentes.

### Autorización

- Atributos `[Authorize]` por página y por rol.
- Política `Administrador`.
- Política `AdminGlobal` (rol + claim).
- `AuthorizeView` para ocultar acciones de escritura y datos sensibles.
- `AuthorizeRouteView` para redirigir a login o mostrar acceso denegado.
- El mecánico se resuelve de forma **fail-closed**: sin claim de Administrador se asume Mecánico, y los servicios vuelven a filtrar por asignación.

### Auditoría

Eventos registrados actualmente:

| Acción | Entidad | Cuándo |
|---|---|---|
| `INICIAR_CITA` | Cita | Paso a `EnProceso`. |
| `FINALIZAR_CITA` | Cita | Paso a `Finalizado`. |
| `CANCELAR_CITA` | Cita | Cancelación con 24 h o más. |
| `CANCELAR_CITA_TARDIA` | Cita | Cancelación con menos de 24 h. |
| `REPROGRAMAR_CITA` | Cita | Cambio de fecha, hora o mecánicos. |
| `EDITAR_COMENTARIO` | Comentario | Edición única; guarda el texto anterior. |
| `ELIMINAR_COMENTARIO` | Comentario | Borrado; guarda el texto eliminado. |
| `DESACTIVAR_CLIENTE` / `REACTIVAR_CLIENTE` | Cliente | Baja lógica y reactivación. |
| `DESACTIVAR_VEHICULO` / `REACTIVAR_VEHICULO` | Vehículo | Baja lógica y reactivación. |
| `CREAR_REPUESTO` / `EDITAR_REPUESTO` | Repuesto | Alta y edición de costo, precio y mínimo. |
| `DESACTIVAR_REPUESTO` / `REACTIVAR_REPUESTO` | Repuesto | Baja lógica y reactivación. |
| `AJUSTAR_STOCK_REPUESTO` | Repuesto | Ajuste manual con motivo; guarda stock anterior y nuevo. |
| `AGREGAR_REPUESTO_CITA` | Cita | Alta o acumulación de una línea; descuenta stock. |
| `ACTUALIZAR_CANTIDAD_REPUESTO_CITA` | Cita | Cambio de cantidad; descuenta o devuelve la diferencia. |
| `ACTUALIZAR_COBRO_REPUESTO_CITA` | Cita | Cambio de `CobrarAlCliente`. |
| `QUITAR_REPUESTO_CITA` | Cita | Baja de la línea; devuelve stock. |
| `ACTUALIZAR_PRECIO_SERVICIO` | Servicio | Cambio del precio de catálogo; guarda valor anterior y nuevo. |
| `DESACTIVAR_ADMIN` / `REACTIVAR_ADMIN` | Administrador | Gestión de staff. |

Cada registro guarda fecha/hora, tipo de acción, `UsuarioId`, `UsuarioNombre`, `UsuarioRol`, entidad afectada, ID de entidad y detalles. El visor `/auditoria` permite filtrar por rango de fechas, acción y usuario, y exportar hasta 50 registros por `mailto:` al correo de notificaciones del Administrador Global.

> **No hay envío de correo desde el servidor.** `AuditoriaService` y las fichas de cita/cliente construyen enlaces `mailto:`/`wa.me`; el envío lo hace el cliente de correo o WhatsApp del usuario. `NotificationService` es un stub con logging.

### Otras medidas

- `UseAntiforgery()` en el pipeline.
- `UseStatusCodePagesWithReExecute("/not-found")` solo para rutas que no son `/api/*`.
- `UseExceptionHandler("/Error")` y `UseHsts()` en entornos no Development.
- Data Protection persistido en `App_Data/Keys`.
- `EnableSensitiveDataLogging` y `EnableDetailedErrors` solo en Development.
- Validación de entrada con DataAnnotations + guardas de servicio.
- El login no usa `type="password"` para evitar que el navegador ofrezca guardar contraseñas en equipos compartidos; se oculta con `-webkit-text-security` y un botón de ojo.

---

<a id="despliegue"></a>
## Despliegue

### Publicación self-contained

El proyecto está configurado con `SelfContained=true` y `RuntimeIdentifier=win-x64`:

```bash
dotnet publish Mecano.csproj -c Release -r win-x64 --self-contained true -o publish
```

El resultado en `publish/` incluye el runtime, por lo que el servidor no necesita instalar .NET. Está pensado para **SmarterASP.NET** (hosting compartido Windows).

### Configuración del hosting

1. Subir el contenido de `publish/`.
2. Configurar `ASPNETCORE_ENVIRONMENT=Production`.
3. Definir la cadena de conexión por variable de entorno o secreto del panel:
   ```text
   ConnectionStrings__DefaultConnection=server=...;database=...;user=...;password=...;SslMode=Preferred;
   ```
4. Desactivar el seed de demostración:
   ```text
   DatabaseSettings__SeedDemoData=false
   ```
5. Mantener `DatabaseSettings__ResetOnStartup=false`.
6. Configurar la zona horaria del taller (si no es Costa Rica):
   ```text
   ZonaHoraria=America/Costa_Rica
   ```
7. Asegurar que `App_Data/Keys/` exista y sea escribible para conservar las cookies entre reciclajes.
8. Verificar que el usuario MySQL tenga permisos de migración en el primer arranque (o ejecutar `dotnet ef database update` antes de publicar).

### Particularidades del despliegue actual

- **HTTP compartido:** `app.UseHttpsRedirection()` está comentado para evitar redirecciones problemáticas en SmarterASP. La cookie usa `SameAsRequest`.
- **HSTS:** `UseHsts()` se activa solo fuera de Development, pero sobre HTTP el encabezado no protege la conexión. Migrar a HTTPS en cuanto el hosting lo permita.
- **Migraciones al arranque:** `DbSeeder.InitializeAsync()` ejecuta `MigrateAsync()`. Es cómodo para una instancia única, pero en producción conviene ejecutar las migraciones como paso de despliegue y no depender de permisos DDL del usuario de la app.
- **Seed del Admin Global:** se ejecuta en cada arranque para asegurar que existe. Cambiar la contraseña por `Seed:GlobalAdmin:Password` antes del primer despliegue.
- **Cadena de conexión:** el `appsettings.json` del árbol de trabajo apunta a una base remota. Rotar la contraseña y moverla fuera del repositorio.

### Checklist de producción

- [ ] Contraseña de MySQL rotada y fuera de `appsettings.json`.
- [ ] `Seed:GlobalAdmin:Password` cambiado.
- [ ] `DatabaseSettings:SeedDemoData=false`.
- [ ] `DatabaseSettings:ResetOnStartup=false`.
- [ ] `ZonaHoraria` verificada en el servidor (por defecto `America/Costa_Rica`).
- [ ] HTTPS habilitado (o proxy con TLS) y cookie `Secure` cuando sea posible.
- [ ] `App_Data/Keys` persistente y con backup.
- [ ] Copias de seguridad de MySQL.
- [ ] Migraciones probadas contra una copia de la base.
- [ ] Logs revisados y sin datos sensibles.
- [ ] Rate limiting / bloqueo de intentos de login (pendiente).

---

<a id="bitacora"></a>
## Bitácora del proyecto

Esta bitácora se reconstruyó el **3 de diciembre de 2026** a partir del historial de Git: **97 commits** entre el **28 de septiembre** y el **10 de noviembre de 2026**, **14 pull requests** y el estado del árbol de trabajo al momento de documentar. Las fechas corresponden a los commits; los hitos agrupan varios commits del mismo frente.

### Hitos

| Fecha | Hito | Referencias |
|---|---|---|
| 2026-09-28 | Repositorio, `.gitignore` y proyecto base | `c91a5f0`, `7f59a79` |
| 2026-09-29 | EF Core + MySQL, entidades y primer agendado | `3fa581b`, `ce51e17` |
| 2026-09-30 | Estilos, menú y configuración de despliegue; PR #1 | `d946976`, `9288f2e` |
| 2026-10-02 / 04 | Autenticación por cookies y autorización por roles | `3005efc`, `31e5e1a` |
| 2026-10-06 / 07 | CRUD de clientes, categorías, mecánicos y vehículos; PR #2 | `0a0cc85`, `2927ceb`, `4f7764d`, `3944307` |
| 2026-10-09 / 10 | Tema claro/oscuro y menú moderno; PR #3 | `4d6ff61`, `94924ad`, `38052f6` |
| 2026-10-11 | Tipos de identificación y comentarios internos; PR #4 | `8ec693b`, `139b52c`, `d63d477`, `ec4f9dc` |
| 2026-10-12 | Layout anónimo y reemplazo de FullCalendar por tablero Blazor | `e96a4f9`, `0ad82a2`, `a0c3eba` |
| 2026-10-13 | Listado, edición y reprogramación de citas; PR #5 y #6 | `3dd77e4`, `496c38f`, `50e6ce6`, `dcf8b96`, `468f4d6` |
| 2026-10-16 | Ficha de vehículo, reportes, validaciones y badges; PR #7 | `3304c2b`, `1d97a75`, `240d209`, `d9bad58` |
| 2026-10-18 | Precios, duraciones, fix de login y multi-mecánico | `98e9c32`, `c9e0f01`, `ed241c0`, `e32439e`, `4707ca5` |
| 2026-10-19 / 21 | Perfil, CRUDs rediseñados, dashboard, gráficos y vista del mecánico; PR #8 y #9 | `2a052b3`, `f9083ee`, `23fd886`, `016a876`, `ffba162`, `5470b24`, `5335c18`, `840e520` |
| 2026-10-24 / 26 | Auditoría, contacto WhatsApp/correo, staff y baseline de migraciones; PR #10 y #11 | `cd4135c`, `75eae98`, `18ce007`, `999b025`, `271774b`, `7a393d5` |
| 2026-10-28 / 30 | Navegación, informe imprimible, transferencia y cancelación | `0c3aace`, `ba0c2ec`, `c71ac67` |
| 2026-11-02 / 03 | Paginación, confirmación de citas y auditoría con rol; PR #12 y #13 | `c743500`, `bfe5e34`, `0d8b68e`, `6f3a5e8`, `dcf0386` |
| 2026-11-07 / 10 | Ficha de cliente, comentarios editables y cierre de PR #14 | `dbd2af1`, `7e70bbb`, `c0cd209`, `601215e` |
| 2026-12-03 | Despliegue en SmarterASP, pruebas automatizadas y reescritura de la documentación | Cambios aún sin commitear |

### Cronología detallada

#### 2026-09-28 — Fundación

Se crea el repositorio con `.gitignore`, `.gitattributes` y los archivos del proyecto. La decisión inicial fue **un solo proyecto** con carpetas por responsabilidad, sin separar API, dominio e infraestructura en proyectos independientes. El alcance académico y el tamaño del equipo no justificaban más ceremonia.

#### 2026-09-29 — Dominio y datos

Entran EF Core, Pomelo y MySQL, las primeras entidades y una prueba de conexión. También aparece la pantalla de agendamiento y los primeros servicios de dominio. Se fija la separación `Entidad` / `Logica` / `Data` que se mantuvo hasta el final.

#### 2026-09-30 — Primera capa visual

Se agregan estilos, menú y configuración de despliegue; se mergea el PR #1. La aplicación ya tenía una base visual reconocible, aunque todavía sin el tema claro/oscuro actual.

#### 2026-10-02 / 04 — Autenticación y roles

Se implementa la autenticación por **cookies** y la autorización por roles en Blazor Server. Se descarta ASP.NET Core Identity: solo hay dos roles internos y no hay registro público. La cookie queda con expiración de 8 horas y `SlidingExpiration`.

#### 2026-10-06 / 07 — CRUDs y normalización

Se construyen los CRUD de clientes, categorías, mecánicos y vehículos. Aparecen las primeras validaciones estrictas y la normalización de cédula, teléfono y placa para que los índices únicos no acepten duplicados con formatos distintos. Se mergea el PR #2.

#### 2026-10-09 / 12 — Identidad visual, comentarios y tablero propio

Se agrega el tema claro/oscuro, se moderniza el menú y se crea el layout anónimo para Login y Acceso Denegado. Llegan los **tipos de identificación** y el primer hilo de **comentarios internos** por cliente. FullCalendar se usa brevemente para la agenda y se reemplaza por un **tablero Blazor propio** (`a0c3eba`): más control sobre la lógica de mecánicos, horarios y chips, y menos dependencia externa.

#### 2026-10-13 / 18 — Ciclo de citas, vehículos y multi-mecánico

Se completa el ciclo de citas en tres fases: listado/detalle, edición y reprogramación. Se agrega la ficha de vehículo con kilometraje, color y notas; el reporte imprimible; badges de estado; validaciones estrictas; precios en colones y duraciones legibles. También se corrige el login (`401` y `ReturnUrl`) y se introduce la relación **N:M Cita–Mecánico** con backfill de las citas existentes.

#### 2026-10-19 / 21 — Perfil, dashboard y vista del mecánico

Se agrega el perfil del administrador (nombre, identificación, correo de notificaciones y contraseña), se rediseñan los CRUD al patrón de Clientes y se construye el **panel de control** con KPIs, dona por estado y carga por mecánico. En paralelo nace la **vista del mecánico**: panel propio, agenda filtrada, ficha de cita recortada y guards de backend. Se mergean los PR #8 y #9.

#### 2026-10-24 / 26 — Auditoría, contacto, staff y baseline

Se agrega el contacto rápido por **WhatsApp/correo**, la auditoría de acciones, el motivo de desactivación de mecánicos y la gestión de **staff** por el Administrador Global con correo corporativo `@mecano.cr`. Se consolida el historial de migraciones en un **baseline único** (`20261025052645_InitialCreate`) y se adopta `MigrateAsync()` al arranque. Llega la página `/auditoria` con filtros y exportación `mailto:`. Se mergean los PR #10 y #11.

#### 2026-10-28 / 11-03 — Madurez funcional

Se mejora la navegación y la gestión de administradores, se agrega el informe imprimible y la transferencia de vehículos, la preselección de cliente al agendar, la cancelación con aviso de 24 h, la paginación de citas en la ficha del cliente y la auditoría con rol del actor. Se mergean los PR #12 y #13.

#### 2026-11-07 / 10 — Cierre funcional

Se amplía la ficha del cliente, se permite **editar una vez** los comentarios con auditoría del texto anterior, se mejoran las duraciones y el acceso al perfil del cliente. Se cierra el PR #14 (`Fix-update`), último merge del historial.

#### 2026-12-03 — Despliegue, pruebas y documentación

Se prepara el despliegue en **SmarterASP**: se persisten las llaves de Data Protection en `App_Data/Keys`, la cookie pasa a `SameAsRequest` y se desactiva `UseHttpsRedirection()` por el hosting HTTP compartido. La cadena de conexión remota queda en `appsettings.json` (pendiente de mover a secretos). Se reescribe este README y se archiva `PROJECT_STATE.md` en `docs/`.

También se agrega `tests/Mecano.Tests` con **84 pruebas unitarias** de reglas, formatos, correo y hashing, y **11 pruebas de integración** de `CitaService` contra MySQL 8 efímero con Testcontainers. Las pruebas de integración se omiten con un motivo claro cuando Docker no está disponible. Se suma un workflow de CI con jobs separados para unitarias (Windows) e integración (Linux con Docker).

#### 2026-12-04 — Precio acordado y reporte financiero

Se corrige el modelo económico: antes cada lectura de una cita usaba el `Servicio.Precio` actual, por lo que un cambio de catálogo reescribía el pasado de todas las citas. Se agrega `Cita.PrecioAcordado` (`decimal(10,2)`), se congela al agendar, solo se actualiza al cambiar de servicio y se conserva al reprogramar. La migración rellena las citas existentes con el precio actual del servicio y crea el índice `Cita(Fecha, Estado)`.

El dashboard suma un **resumen financiero** por período: facturado, proyectado, ticket promedio, no realizado, ingresos por servicio e ingresos por día, con nota explícita de que no representa cobros. Se agrega descarga **CSV** del detalle, se ajusta el informe imprimible y se audita `ACTUALIZAR_PRECIO_SERVICIO`. La suite crece a **91 unitarias y 14 de integración** (105 en total), incluyendo pruebas del snapshot, del cambio de servicio, de la reprogramación y del CSV.

#### 2026-12-06 — Repuestos, stock, rentabilidad y reloj del taller

Se incorpora el inventario: entidades `Repuesto` y `CitaRepuesto`, catálogo `/repuestos`, snapshot de costo/precio por línea, `CobrarAlCliente` con valor inicial `false`, descuento y devolución automática de stock, ajustes auditados y baja lógica. La migración `20261206162654_AgregarRepuestosStock` crea ambas tablas sin alterar las existentes.

La ficha de cita permite agregar, cambiar cantidad y quitar repuestos; el mecánico solo ve nombre, código y cantidad. El dashboard, el informe imprimible y el CSV suman repuestos cobrados, costo, total facturado, utilidad bruta, margen y utilidad por repuesto. Se aclara que se trata de utilidad bruta: no descuenta mano de obra ni gastos generales.

También se centraliza el tiempo en `IReloj`/`RelojTaller`, con zona configurable (`ZonaHoraria`, por defecto `America/Costa_Rica`) y fallo explícito si el identificador no existe. Las marcas de tiempo de reportes pasan a 12 horas con segundos; los horarios de agenda siguen sin segundos. La suite queda en **99 unitarias y 14 de integración** (113 en total), con pruebas de reloj, formato y cálculos de rentabilidad.

#### 2026-12-15 — Selector buscable e inspección vehicular

Se agrega un componente genérico `SelectorBuscable<TItem, TValue>` para buscar y seleccionar entre listas por texto (usado, de forma actual, para elegir repuestos en la ficha de cita) y se incorpora la hoja de inspección vehicular integral: entidades `InspeccionVehicular`, `InspeccionMarca` e `InspeccionInteriorItem`, DTOs, servicio y su uso en la ficha de cita y en el listado de inspecciones de un vehículo.

También se amplía la documentación del apartado financiero: semántica de facturado/proyectado/no realizado, descomposición del total facturado, fórmulas por cita y período con ejemplos, ticket promedio y margen, utilidad por repuesto, gráficos financieros, formato del CSV y casos límite.

### Decisiones e incidencias relevantes

| Tema | Decisión / incidencia | Referencia |
|---|---|---|
| `DbContext` en Blazor Server | Se usa `IDbContextFactory` y contextos cortos por operación para no compartir estado entre circuitos. | `Program.cs`, servicios |
| FullCalendar | Se reemplaza por un tablero Blazor propio para controlar mecánicos, horarios, chips y leyenda sin depender del calendario externo. | `a0c3eba` |
| Migraciones | Se consolida un baseline y se elimina el historial disperso; el arranque aplica `MigrateAsync()`. | `18ce007` |
| N:M Cita–Mecánico | Se crea `CitaMecanico` con PK compuesta y backfill de las citas existentes. | `4707ca5` |
| Repuestos por cita | `CitaRepuesto` guarda snapshot de costo/precio; `CobrarAlCliente` inicia en `false` para incluirlos en el precio acordado. | `CitaRepuesto.cs`, migración `AgregarRepuestosStock` |
| Reloj del taller | La zona se configura en `ZonaHoraria`; `IReloj` evita depender de la hora del servidor o del navegador. | `Program.cs`, `Reloj.cs` |
| `401` del login convertido en `400` | `UseStatusCodePagesWithReExecute` re-ejecutaba el `401` contra `/not-found` y Blazor intentaba leer el POST como formulario. Se excluyen `/api/*` y se registra `UseRouting()` explícito. | `c9e0f01`, `Program.cs` |
| `ReturnUrl` | El login siempre iba a `/`; ahora respeta solo rutas locales y rechaza `//` y `/\` para evitar open redirects. | `c9e0f01` |
| `[EmailAddress]` en campos opcionales | Rechazaba la cadena vacía e impedía borrar el correo de notificaciones. Se reemplaza por `[RegularExpression]` que acepta vacío. | `56e5851`, `2a052b3` |
| Regex de contraseña | `[RegularExpression]` ancla el patrón; los lookaheads solos nunca validaban. Se corrige con `.+$` para consumir el texto. | `2a052b3` |
| Error `RZ9999` | Un `AuthorizeView` anidado dentro de `EditForm` colisiona por el parámetro `context`; se usa `Context="authCtx"`. También aparece al duplicar `IDisposable` en `.razor` y code-behind. | Varias páginas |
| Placeholder del login | El CSS aislado de Blazor no alcanza el `<input>` que renderiza `InputText`; se corrige con `::deep` y el token `--placeholder-color`. | `406871a` |
| `@` en `Roles` | En `NavMenu`, `Roles="Mecano...Roles.Mecanico"` sin `@` se interpreta como string literal y el menú del mecánico no coincide. | `NavMenu.razor` |
| `@bind-Value:event` en `InputNumber` | El modificador `:event` no aplica a componentes `InputBase`; provocaba una excepción que rompía el circuito. Se usa un handler `@oninput` explícito. | `CategoriaDetalle.razor.cs` |
| Seed determinista | Se reemplaza la generación algorítmica de citas por una lista literal de 50 citas para que el panel siempre tenga datos reproducibles. | `594b8fd` |
| Edición de comentarios | Se limita a una edición por autor y se audita solo el texto anterior; el texto nuevo no se guarda en el log. | `ComentarioService.cs` |
| Data Protection | Se persisten las llaves en `App_Data/Keys` para que las cookies sobrevivan a los reciclajes del hosting. | `Program.cs` |
| Hosting HTTP | `UseHttpsRedirection()` se comenta y la cookie usa `SameAsRequest` por SmarterASP; es una solución temporal, no un modelo de seguridad final. | `Program.cs` |

### Plantilla para nuevas entradas

Agregar una entrada por cada cambio relevante o PR mergeado. No reescribir las entradas anteriores: la bitácora es acumulativa.

```markdown
### AAAA-MM-DD — Título breve

- **Cambio:** qué se hizo y en qué archivos/módulos.
- **Motivo:** problema o necesidad que resolvió.
- **Referencias:** commits, PR o issue.
- **Pendientes:** lo que quedó fuera de alcance, si aplica.
```

---

<a id="limitaciones"></a>
## Limitaciones y deuda técnica

| Tema | Estado actual | Recomendación |
|---|---|---|
| Pruebas automatizadas | Hay 99 unitarias y 14 de integración; las de integración se omiten sin Docker. La interfaz sigue sin pruebas E2E y solo `CitaService` tiene cobertura de servicios. | Completar servicios/API y agregar Playwright. |
| Reporte financiero sin pagos | `Finalizado` no significa cobrado: no hay pagos, facturas, IVA, descuentos, abonos ni historial de precios anterior a la migración. La **utilidad bruta** solo resta el costo de repuestos: no descuenta mano de obra ni gastos generales. | Agregar `Pagado`/`FechaPago`, costos operativos e historial de precios si se necesita contabilidad real. |
| Inventario sin compras ni proveedores | El stock se ajusta a mano o por el uso en citas; no hay órdenes de compra, recepciones, proveedores ni costo promedio ponderado. | Integrar compras y un método de costeo si el taller lo requiere. |
| Stock reservado desde ya | Asignar un repuesto a una cita futura descuenta existencias de inmediato; cancelar o quitar la línea las devuelve. No hay reservas parciales ni sugerencias automáticas de reposición. | Separar stock físico/reservado y generar alertas de compra. |
| Credenciales en configuración | `appsettings.json` contiene una cadena de conexión de hosting con contraseña real en el árbol de trabajo. | Rotar la contraseña, moverla a user-secrets/variables de entorno y limpiar el historial si se publicó. |
| Correo del owner hardcodeado | `Auditoria.razor.cs` tiene un correo personal fijo para el reporte `mailto:`. | Moverlo a configuración o al `CorreoNotificaciones` del Admin Global (la consulta ya existe comentada). |
| Notificaciones | `NotificationService` solo registra en log; no hay SMTP. `NotificacionLog` está preparado pero no se usa para envíos reales. | Integrar un proveedor de correo y persistir el resultado. |
| Rate limiting / bloqueo | El login no tiene límite de intentos ni bloqueo temporal. | Agregar rate limiting y política de bloqueo. |
| Hash legado | `AuthServices.VerifyPassword` acepta contraseñas en texto plano si el hash no contiene `$`. | Migrar esos registros y eliminar la rama. |
| Autoría de comentarios | Se compara por nombre + tipo, no por ID; un cambio de nombre puede romper la edición/borrado del autor. | Guardar `AutorId` y usarlo como fuente de verdad. |
| Solapes concurrentes | La validación de solape es “consultar y luego insertar”; dos solicitudes simultáneas podrían pasar. | Usar transacción con aislamiento adecuado o restricción a nivel de base. |
| Filtrado en memoria | Algunos listados e historiales filtran/paginan en memoria (por ejemplo, citas de la ficha del cliente). | Mover a consultas paginadas cuando el volumen crezca. |
| RID `win-x64` | La publicación self-contained está atada a Windows x64. | Parametrizar el RID o publicar por plataforma. |
| Código legado | `CalendarQueryService`, `RegistroAdminDTO` y `AuthServices.RegisterAdminAsync` quedaron sin uso o con reglas obsoletas. | Eliminar o reactivar con la lógica actual. |
| `PageTitle` | El `<HeadOutlet />` es estático; el título no se actualiza en navegación client-side. | Renderizar el `HeadOutlet` de forma interactiva. |
| Campo de contraseña | `-webkit-text-security` solo funciona en WebKit/Blink; en Firefox el campo se vería en claro. | Usar `type="password"` o una solución compatible si se requiere Firefox. |
| Cultura de `InputNumber` | El precio se muestra en formato es-CR fijo, pero `InputNumber` parsea con la cultura del circuito. Un servidor con `en-US` puede rechazar `35000,50`. | Agregar localización de requests o un parser explícito. |
| TLS | El despliegue actual es HTTP compartido; la cookie no lleva `Secure`. | Migrar a HTTPS y activar `UseHttpsRedirection`. |
| Migraciones al arranque | La app necesita permisos DDL y compite si hay varias instancias. | Ejecutar migraciones como paso de despliegue. |
| Auditoría incompleta | Las altas de citas, clientes, vehículos y servicios no se auditan; las ediciones de cita, los cambios de precio de servicio y los movimientos de repuestos/stock sí. | Extender la auditoría si es un requisito de negocio. |
| Dependencia de CDN | Bootstrap Icons se carga desde jsDelivr. | Servir los iconos localmente para entornos sin Internet. |

---

<a id="pruebas"></a>
## Pruebas y calidad

La validación original fue manual: se recorrieron los flujos en el navegador y se usó Playwright de forma puntual durante algunos hitos. En diciembre de 2026 se agregó `tests/Mecano.Tests`, un proyecto **xUnit** que convierte las reglas críticas en pruebas repetibles. La suite no pretende cubrir la interfaz completa; prioriza la lógica donde un error tiene costo real: horarios, solapes, transiciones de estado, precio acordado, reloj del taller, stock, rentabilidad, CSV y auditoría.

### Estrategia por nivel

| Nivel | Alcance | Herramientas | Requisito |
|---|---|---|---|
| Unitarias | Reglas puras de dominio, sin base de datos ni reloj real. | xUnit 2.9.3 | Ninguno |
| Integración | `CitaService` con EF Core, Pomelo, migraciones y auditoría sobre MySQL 8.0.41 efímero. | xUnit + Testcontainers.MySql 4.17.0 | Docker |
| E2E (futuro) | Flujos Blazor completos: login, agenda, cancelación y vista del mecánico. | Playwright | App + MySQL |

```mermaid
flowchart LR
    A[dotnet test] --> B{Categoría}
    B -->|Unitaria| C[Reglas puras<br/>sin Docker]
    B -->|Integración| D{Docker disponible}
    D -->|Sí| E[MySQL 8.0.41<br/>contenedor efímero]
    D -->|No| F[SKIP con motivo]
    E --> G[Migraciones reales + seed]
    G --> H[CitaService + auditoría]
```

La decisión de usar **MySQL real** y no SQLite o el proveedor en memoria es deliberada: Pomelo traduce `TimeOnly`, `decimal`, índices únicos y borrados de forma distinta; además, las pruebas de integración aplican las **migraciones reales**, no un `EnsureCreated()`. Un proveedor en memoria habría aprobado consultas que MySQL rechaza.

### Cobertura actual

| Archivo | Qué verifica |
|---|---|
| `Unit/ReglasCitaTests.cs` | Límite estricto de 24 h para cancelación tardía, un segundo antes/después, cita ya iniciada y combinación de fecha + hora. |
| `Unit/HorarioAtencionTests.cs` | Apertura 8:00, cierre 18:00, 600 minutos por mecánico y cierre dominical. |
| `Unit/FormatosTests.cs` | Cédula nacional, DIMEX, pasaporte, teléfono, placa, colones y duraciones legibles. |
| `Unit/CorreoCorporativoTests.cs` | Normalización de alias, composición de `@mecano.cr`, longitud máxima y patrón permitido. |
| `Unit/PasswordHasherTests.cs` | Formato salt + hash, salts distintos, verificación correcta/incorrecta y hashes malformados. |
| `Unit/RelojTests.cs` | Hora local del taller independiente del servidor, `Hoy` cuando en UTC ya cambió el día y etiqueta con desplazamiento. |
| `Unit/ReporteCsvTests.cs` | Encabezado, una fila por cita, fechas/horas, columnas de repuestos/total/utilidad, escape de punto y coma/comillas/saltos, neutralización de fórmulas y CSV vacío. |
| `Unit/RentabilidadTests.cs` | Repuestos cobrados vs. incluidos, costo total, total facturado, utilidad bruta y cálculos por línea. |
| `Integration/CitaServiceTests.cs` | Domingo, cierre, mecánico y servicio inactivos, especialidad, solape, cancelación tardía/no tardía, transiciones de estado, congelamiento del precio, cambio de precio al cambiar de servicio y conservación al reprogramar. |

**Total: 113 pruebas** (99 unitarias + 14 de integración). Las unitarias corren en menos de un segundo; las de integración tardan lo que tarda en arrancar el contenedor (decenas de segundos la primera vez).

### Ejecución local

Requisitos: .NET SDK 10 y, para integración, Docker Desktop en ejecución.

```bash
# Suite completa (las de integración se omiten si Docker no está disponible)
dotnet test tests/Mecano.Tests/Mecano.Tests.csproj

# Solo unitarias: rápidas y sin Docker
dotnet test tests/Mecano.Tests/Mecano.Tests.csproj --filter "Category!=Integration"

# Solo integración: requiere Docker
dotnet test tests/Mecano.Tests/Mecano.Tests.csproj --filter "Category=Integration"
```

La salida de una corrida unitaria sana termina así:

```text
Correctas! - Con error: 0, Superado: 99, Omitido: 0, Total: 99
```

Las pruebas de integración usan `[SkippableFact]` y `Skip.IfNot`; si el daemon de Docker no responde, aparecen como **omitidas** con un motivo explícito, no como fallos. Eso evita confundir un entorno incompleto con una regresión.

### Ejemplo de prueba

El límite de 24 horas es un buen ejemplo porque combina una regla de negocio con un borde temporal. La prueba fija el “ahora” y verifica el segundo exacto. Fragmento de `Unit/ReglasCitaTests.cs`:

```csharp
public class ReglasCitaTests
{
    private static readonly DateTime Ahora = new(2026, 12, 3, 8, 0, 0);

    [Theory]
    [InlineData(24, 0, 0, false)]   // exactamente 24 h: todavía no es tardía
    [InlineData(23, 59, 59, true)]  // un segundo menos: tardía
    [InlineData(24, 0, 1, false)]   // un segundo más: no es tardía
    [InlineData(-1, 0, 0, true)]    // la cita ya comenzó
    public void EsCancelacionTardia_respeta_el_limite_estricto_de_24_horas(
        int horas, int minutos, int segundos, bool esperado)
    {
        var inicio = Ahora.AddHours(horas).AddMinutes(minutos).AddSeconds(segundos);

        Assert.Equal(esperado, ReglasCita.EsCancelacionTardia(inicio, Ahora));
    }
}
```

### Integración con MySQL efímero

`Integration/MySqlFixture.cs` implementa `IAsyncLifetime` y:

1. Comprueba que Docker responda; si no, marca la suite como omitida.
2. Levanta `mysql:8.0.41` con Testcontainers y una base `mecano_tests` desechable.
3. Aplica `Database.MigrateAsync()` con las migraciones del proyecto.
4. Siembra un conjunto mínimo: dos categorías, tres servicios (uno inactivo), tres mecánicos (uno inactivo), un cliente y un vehículo.

Cada prueba crea su propio `MySQLDBContext` con `TestDbContextFactory` y llama a los servicios reales. `FakeAuthenticationStateProvider` simula una sesión sin usuario autenticado para que `AuditoriaService` conserve la identidad que recibe. No se usan credenciales de producción: la contraseña del contenedor es efímera y solo existe mientras dura la prueba.

Los casos sensibles al reloj —cancelación con 23 h y con 25 h— insertan la cita directamente con la fecha y hora calculadas, en lugar de depender de un reloj real dentro del servicio. `CitaService` recibe `IReloj`; en integración se usa `RelojTaller` con `TimeProvider.System` y la zona del host, mientras que `Unit/RelojTests.cs` prueba el reloj determinista sin base de datos.

### Integración continua

El workflow vive en [`.github/workflows/ci.yml`](.github/workflows/ci.yml) y separa lo rápido de lo que necesita contenedor:

| Job | Runner | Contenido |
|---|---|---|
| `unitarias` | `windows-latest` | Restore, build en `Release` y las 99 pruebas unitarias. Publica el `.trx` como artefacto. |
| `integracion` | `ubuntu-latest` | Restore/build con RID `linux-x64` y las 14 pruebas contra MySQL. Docker ya está disponible en el runner. |

El proyecto web se publica `self-contained win-x64`. Para el job Linux se pasan `-p:SelfContained=false -p:RuntimeIdentifier=linux-x64`: se compila y prueba el mismo código sin descargar el runtime de Windows. El artefacto de despliegue no cambia.

```yaml
jobs:
  unitarias:
    runs-on: windows-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: 10.0.x
      - run: dotnet test tests/Mecano.Tests/Mecano.Tests.csproj -c Release --filter "Category!=Integration"

  integracion:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: 10.0.x
      - run: >-
          dotnet test tests/Mecano.Tests/Mecano.Tests.csproj -c Release
          -p:SelfContained=false -p:RuntimeIdentifier=linux-x64
          --filter "Category=Integration"
```

El archivo completo agrega `restore`/`build` explícitos, `--no-build`, `permissions`, `concurrency` para cancelar corridas viejas y carga de resultados `.trx` con `actions/upload-artifact@v4`.

### Valor para el desarrollo asistido por agentes

Para un agente de código, la suite funciona como un contrato ejecutable: puede cambiar una regla, correr las pruebas y saber si rompió algo sin abrir la aplicación ni reconstruir datos manualmente. Las decisiones que más aportan son:

| Decisión | Valor para un agente |
|---|---|
| Reglas puras en `Entidad/Utilidades` | Feedback en segundos, sin Docker ni base de datos. |
| Integración con MySQL real | Detecta traducciones EF, migraciones y constraints que un mock ocultaría. |
| `[SkippableFact]` con motivo | Distingue “no hay Docker” de “hay una regresión”. |
| Filtros por categoría | Permite iterar con la suite rápida y reservar el contenedor para el cierre. |
| Workflow con jobs separados | El agente recibe una señal clara de qué falló: compilación, reglas o infraestructura. |

### Deuda pendiente de la suite

| Tema | Estado | Siguiente paso |
|---|---|---|
| Cobertura de servicios | Solo `CitaService` tiene pruebas de integración; `RepuestoService` y `CitaRepuestoService` se validan por reglas unitarias y uso manual. | Agregar pruebas de `ClienteService`, `VehiculoService`, `AuthServices`, `AuditoriaService` y del flujo de stock con MySQL. |
| API HTTP | `/api/auth/login` y `/logout` no tienen pruebas. | Usar `WebApplicationFactory` para códigos, cookies y `ReturnUrl`. |
| E2E | Sin pruebas de interfaz automatizadas. | Playwright para login, agenda y cancelación. |
| Aviso NuGet | `MySqlConnector` 2.4.0 (transitivo de Pomelo 9.0.0) reporta `NU1902` moderado; 2.6.1 corrige el aviso. | Agregar una referencia directa a 2.6.1, correr la suite completa y desplegar. |

---

<a id="convenciones"></a>
## Convenciones de desarrollo

### Ramas y commits

- El repositorio usa ramas por frente (`Frontend`, `BackEnd`, `DashBoard`, `Mecanico-view`, `Fix-update`, `Correo-Auditoria`, entre otras) y merges vía **pull request**.
- La rama actual de trabajo es `Smart`; el historial principal está en `master`.
- Los mensajes de commit están en español y mezclan estilo libre con prefijos convencionales (`feat:`, `fix:`, `docs:`).
- Para cambios nuevos: crear rama desde `master`, abrir PR y describir el alcance y las verificaciones realizadas.

### Organización del código

- **Entidad**: POCOs, DTOs, constantes, excepciones y utilidades de dominio. No debe depender de `Logica` ni de `Components`.
- **Logica**: interfaces e implementaciones de servicios. Orquesta entidades, DTOs, `IDbContextFactory` y auditoría.
- **Data**: `DbContext`, seeder y migraciones.
- **Components**: páginas y componentes Blazor. Inyectan interfaces, no implementaciones.
- **Endpoints**: Minimal API para auth.

### Patrones

- Un DTO de lectura y uno o más DTOs de escritura por caso de uso; no reutilizar entidades como modelos de formulario.
- DataAnnotations para validación de forma y guardas en el servicio para reglas de negocio.
- `async`/`await` en todo el acceso a datos; contextos creados con `await _factory.CreateDbContextAsync()`.
- `AsNoTracking()` en lecturas.
- Registro de auditoría después de guardar el cambio, salvo en operaciones atómicas donde se usa `AgregarEnContextoAsync`.
- Las reglas compartidas entre UI y servicio viven en `Entidad/Utilidades` para que no puedan divergir.

### Pruebas

- Cada regla compartida en `Entidad/Utilidades` debe tener al menos una prueba unitaria en `tests/Mecano.Tests/Unit`.
- Los cambios en `CitaService` deben acompañarse de una prueba de integración; no se reemplaza el `DbContext` por mocks.
- Las pruebas que necesitan MySQL llevan `[Trait("Category", "Integration")]` para poder filtrarlas.
- No commitear credenciales reales en fixtures: los contenedores usan credenciales efímeras.
- Antes de abrir un PR: `dotnet test tests/Mecano.Tests/Mecano.Tests.csproj`.

### Migraciones

```bash
dotnet ef migrations add NombreDelCambio
dotnet ef database update
```

- No editar el `ModelSnapshot` a mano.
- Revisar el SQL generado antes de aplicarlo en producción.
- El baseline actual es `20261025052645_InitialCreate`; las migraciones posteriores son incrementales.

### Seguridad y secretos

- No commitear contraseñas, cadenas de conexión reales ni llaves de Data Protection.
- Usar user-secrets en desarrollo y variables de entorno en producción.
- Revisar `git status` antes de commitear `App_Data/`.

### Documentación

- Este README es la fuente vigente.
- `docs/PROJECT_STATE.md` es histórico y no debe actualizarse salvo que se decida reactivarlo.
- Las nuevas entradas de la bitácora se agregan al final de [Bitácora del proyecto](#bitacora).

---

<a id="creditos"></a>
## Créditos y documentación

### Contexto académico

Mecano es un proyecto académico de **Análisis de Sistemas II**, XII cuatrimestre, desarrollado durante el segundo semestre de 2026. El objetivo fue cubrir el ciclo completo de un sistema de gestión de taller: relevamiento, modelo de datos, reglas de negocio, interfaz, autenticación, auditoría y despliegue.

### Repositorio

- GitHub: [https://github.com/Salware-20/Mecano](https://github.com/Salware-20/Mecano)
- Rama principal: `master`
- Rama de trabajo al cierre: `Smart`

### Documentación relacionada

- [`docs/PROJECT_STATE.md`](docs/PROJECT_STATE.md): documento histórico con el detalle de la etapa de desarrollo, decisiones, riesgos y estado del proyecto en noviembre de 2026. **No es la fuente vigente**; puede contener rutas, conteos y configuraciones desactualizadas.

### Tecnologías y recursos

- [.NET](https://dotnet.microsoft.com/) y [ASP.NET Core Blazor](https://learn.microsoft.com/aspnet/core/blazor/)
- [Entity Framework Core](https://learn.microsoft.com/ef/core/) y [Pomelo.EntityFrameworkCore.MySql](https://github.com/PomeloFoundation/Pomelo.EntityFrameworkCore.MySql)
- [MySQL](https://www.mysql.com/)
- [Blazor-ApexCharts](https://github.com/apexcharts/Blazor-ApexCharts)
- [Bootstrap](https://getbootstrap.com/) y [Bootstrap Icons](https://icons.getbootstrap.com/)

### Licencia

El repositorio no incluye un archivo `LICENSE`. Se trata de un proyecto académico: consultar con el equipo responsable antes de reutilizarlo, redistribuirlo o usarlo comercialmente.

---

**Mecano** · Documentación técnica · Última actualización: 3 de diciembre de 2026.
