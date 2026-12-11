# Sistema de Gestión de Servicio Técnico

Aplicación de escritorio para la administración integral de un taller de reparación y servicio técnico: permite registrar clientes y equipos, gestionar órdenes de servicio de principio a fin, asignar técnicos, controlar refacciones e inventario (Kardex), realizar ventas en mostrador, registrar compras a proveedores y consultar reportes operativos y financieros.

Desarrollado en **C# (.NET Framework 4.8, Windows Forms)** y **Microsoft SQL Server** bajo **arquitectura N-Capas**.

---

## Vistas del Sistema

### Inicio de Sesión
![Inicio de Sesión](04_Evidencias/capturas/winforms/01_login.png)

### Panel Principal (Dashboard)
![Dashboard](04_Evidencias/capturas/winforms/02_menu_dashboard_admin.png)

### Gestión de Órdenes de Servicio
![Órdenes de Servicio](04_Evidencias/capturas/winforms/03_ordenes_servicio.png)

### Reportes Analíticos
![Reportes Analíticos](04_Evidencias/capturas/winforms/12_reportes_analiticos.png)

### Diagrama Entidad-Relación (Base de Datos)
![Diagrama de Base de Datos](01_Documentacion/servicio%20tecnico%20db.png)

---

## Arquitectura N-Capas

El proyecto de escritorio (`03_WindowsForms/SistemaServicioTecnico/`) está organizado en cuatro capas con separación estricta de responsabilidades:

- **`Entidades/`**: Clases de dominio y sesión (`SesionActual`, `Refaccion`, `OperacionTallerEntidades`, etc.) sin dependencias de interfaz ni de acceso a datos.
- **`DAL/` (Acceso a Datos)**: Conexión centralizada mediante `ConexionBD` (`System.Data.SqlClient`), consultas y procedimientos almacenados 100% parametrizados, y propagación de `SESSION_CONTEXT` para trazabilidad en SQL Server.
- **`BLL/` (Lógica de Negocio)**: Validación de reglas de negocio, formatos, integridad de estados y autorización estricta por rol mediante `AutorizacionBLL`.
- **`Vistas/` (Presentación WinForms)**: Formularios organizados por módulo (`Seguridad`, `Catalogos`, `Procesos`, `Reportes`, `Estilos`) con tablas de solo lectura, filtros seguros y modales unificados.

---

## Base de Datos, Seguridad y Pruebas

- **Modelo Relacional (`ServicioTecnicoBD`)**: 30 tablas normalizadas con claves foráneas, restricciones `CHECK`, índices únicos filtrados y secuencias (`seq_Folio*`) para generación segura de folios.
- **Integridad y Transacciones**: Operaciones críticas (recepción rápida completa, cierre y entrega de orden, cancelación con reintegro de stock, ventas de mostrador y compras a proveedores) ejecutadas dentro de transacciones atómicas con bloqueos `UPDLOCK, HOLDLOCK`.
- **Automatización mediante Triggers**: Registro automático de historial de estados de órdenes, movimientos de Kardex en inventario y bitácora de auditoría (`Auditoria`) identificando al usuario activo de la sesión.
- **Seguridad y Control de Acceso**:
  - Contraseñas almacenadas con `SHA2_512` (1000 rondas UTF-16LE) y *salt* aleatorio único por usuario.
  - Permisos por principio de mínimo privilegio en SQL Server (`07_Seguridad.sql`) y validación por rol en `BLL` y `Vistas`.
- **Suite de Pruebas (`12_Pruebas.sql`)**: 34 pruebas automatizadas que validan esquema, restricciones, funciones, vistas, triggers, transacciones y permisos.

---

## Estructura del Repositorio

```text
SistemaServicioTecnico/
├── 01_Documentacion/
│   ├── Presentacion_SistemaServicioTecnico.pdf       # Diapositivas de presentación
│   ├── DocumentoTecnico_SistemaServicioTecnico.pdf   # Documentación técnica completa
│   ├── SistemaServicioTecnico_ManualUsuario.pdf      # Manual de usuario
│   └── servicio tecnico db.png                       # Diagrama Entidad-Relación (DER)
├── 02_SQL/
│   ├── 01_CrearBase.sql                              # Creación de ServicioTecnicoBD
│   ├── 02_CrearTablas.sql                            # Tablas, PKs, FKs, CHECKs y secuencias
│   ├── 03_VerificarEsquema.sql                       # Verificación estructural del modelo
│   ├── 04_DatosIniciales.sql                         # Datos semilla y usuarios iniciales
│   ├── 05_Consultas.sql                              # Consultas operativas y analíticas
│   ├── 06_Vistas.sql                                 # Vistas de taller, finanzas e inventario
│   ├── 07_Seguridad.sql                              # Roles y permisos SQL
│   ├── 08_StoredProcedures.sql                       # Procedimientos almacenados de negocio
│   ├── 09_Functions.sql                              # Funciones escalares y con valores de tabla
│   ├── 10_Triggers.sql                               # Triggers de auditoría, historial y stock
│   ├── 11_Transacciones.sql                          # Operaciones transaccionales atómicas
│   └── 12_Pruebas.sql                                # Suite automatizada de 34 pruebas SQL
├── 03_WindowsForms/
│   ├── SistemaServicioTecnico.slnx                   # Solución de Visual Studio / .NET CLI
│   └── SistemaServicioTecnico/                       # Código fuente C# WinForms
└── 04_Evidencias/                                    # Capturas de pantalla y video de demostración
```

---

## Requisitos Previos

- **Windows 10 u 11**
- **Microsoft SQL Server** instalado en el equipo local (instancia por defecto `.` con autenticación de Windows)
- **Visual Studio 2022** (con soporte para *Aplicaciones de escritorio .NET* y *.NET Framework 4.8*) o **SQL Server Management Studio / `sqlcmd`**

---

## Instalación y Ejecución

### Paso 1: Crear y poblar la base de datos
Abrir **PowerShell** en la carpeta raíz del proyecto y ejecutar el siguiente bloque para crear la base de datos `ServicioTecnicoBD`, cargar los datos iniciales y validar las 34 pruebas SQL:

```powershell
$scripts = Get-ChildItem "02_SQL\*.sql" | Sort-Object Name
foreach ($s in $scripts) {
    Write-Host "Ejecutando $($s.Name)..."
    sqlcmd -S . -E -C -f 65001 -b -i $s.FullName
    if ($LASTEXITCODE -ne 0) { throw "Error en $($s.Name)" }
}
```

> Al finalizar la ejecución, se mostrará el mensaje: `TODAS LAS PRUEBAS SQL PASARON EXITOSAMENTE (34/34).`

### Paso 2: Verificar la cadena de conexión
El programa ya viene configurado para conectarse a SQL Server en la instancia local por defecto (`.`). En caso de utilizar una instancia con nombre distinto (por ejemplo `.\SQLEXPRESS`), se debe actualizar `Data Source=.` por `Data Source=.\SQLEXPRESS` dentro del archivo `03_WindowsForms/SistemaServicioTecnico/App.config`.

### Paso 3: Compilar y ejecutar la aplicación
- **Opción A (Visual Studio):** Abrir `03_WindowsForms/SistemaServicioTecnico.slnx`, seleccionar `Release` o `Debug` y presionar **F5** (Iniciar).
- **Opción B (Desde consola):**

```powershell
dotnet build "03_WindowsForms/SistemaServicioTecnico.slnx" -c Release
.\03_WindowsForms\SistemaServicioTecnico\bin\Release\net48\SistemaServicioTecnico.exe
```

---

## Usuarios de Prueba

El sistema incluye usuarios precargados según el rol dentro del taller:

| Usuario | Contraseña | Rol | Permisos Principales |
| :--- | :--- | :--- | :--- |
| `admin` | `admin123` | **Administrador** | Acceso completo al sistema y gestión de usuarios |
| `cmendoza` | `Sup#2026!Mendoza` | **Supervisor** | Órdenes, clientes, almacén, compras, ventas, reportes y catálogos |
| `asanchez` | `Rec#2026!Sanchez` | **Recepcionista** | Recepción de equipos, órdenes, clientes, cobros y ventas en mostrador |
| `jmartinez` | `Tec#2026!Martinez` | **Técnico** | Revisión de órdenes asignadas, diagnóstico y registro de refacciones usadas |
| `rcruz` | `Aud#2026!Cruz` | **Auditor** | Consulta de solo lectura de reportes, historial y bitácora de auditoría |

---

## Módulos y Flujos Principales

- **Inicio (Dashboard):** Resumen visual en tiempo real con indicadores de órdenes activas, equipos en reparación, compromisos vencidos y equipos listos para entregar.
- **Órdenes de Servicio:** Recepción rápida atómica de cliente, equipo y falla; mediante **doble clic** sobre cualquier orden se accede a la ventana de **Piezas y Cierre** para asignar técnico, agregar servicios, consumir o devolver refacciones, registrar anticipos y liquidar al entregar.
- **Almacén y Kardex:** Consulta de existencias, alertas de stock mínimo y ajustes manuales de inventario con registro obligatorio de motivo.
- **Ventas de Mostrador y Compras a Proveedores:** Flujos transaccionales completos que actualizan existencias, movimientos de Kardex y pagos automáticamente.
- **Catálogos:** Administración de clientes, equipos, servicios, refacciones, marcas, tipos de equipo y categorías de servicio.
- **Reportes y Auditoría:** Reportes operativos y financieros por rango de fechas, junto con la bitácora automática de cambios generada por triggers en SQL Server.
