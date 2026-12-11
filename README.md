# Sistema de Gestión de Servicio Técnico

Aplicación de escritorio para la administración integral de un taller de reparación y servicio técnico: permite registrar clientes y equipos, gestionar órdenes de servicio de principio a fin, asignar técnicos, controlar refacciones e inventario, realizar ventas en mostrador, registrar compras a proveedores y consultar reportes.

Desarrollado en **C# (.NET Framework 4.8, Windows Forms)** y **Microsoft SQL Server**.

---

## Vistas del Sistema

| Panel Principal (Dashboard) | Gestión de Órdenes de Servicio |
| :---: | :---: |
| ![Dashboard](04_Evidencias/capturas/winforms/02_menu_dashboard_admin.png) | ![Órdenes de Servicio](04_Evidencias/capturas/winforms/03_ordenes_servicio.png) |

| Reportes Analíticos | Diagrama de Base de Datos |
| :---: | :---: |
| ![Reportes](04_Evidencias/capturas/winforms/12_reportes_analiticos.png) | ![Diagrama BD](01_Documentacion/servicio%20tecnico%20db.png) |

---

## Contenido del Repositorio

- **`01_Documentacion/`**
  - `Presentacion_SistemaServicioTecnico.pdf` — Diapositivas de presentación del proyecto.
  - `DocumentoTecnico_SistemaServicioTecnico.pdf` — Documentación técnica del sistema.
  - `SistemaServicioTecnico_ManualUsuario.pdf` — Manual de usuario.
  - `servicio tecnico db.png` — Diagrama de la base de datos.
- **`02_SQL/`** — 12 scripts numerados (`01_CrearBase.sql` al `12_Pruebas.sql`) para crear la base de datos, cargar los datos iniciales y ejecutar la suite de pruebas.
- **`03_WindowsForms/`** — Código fuente de la aplicación y solución de Visual Studio (`SistemaServicioTecnico.slnx`).
- **`04_Evidencias/`** — Capturas de pantalla y video de demostración.

---

## Requisitos Previos

- **Windows 10 u 11**
- **Microsoft SQL Server** instalado en el equipo local (instancia por defecto `.` con autenticación de Windows)
- **Visual Studio 2022** (con soporte para *Aplicaciones de escritorio .NET* y *.NET Framework 4.8*) o **SQL Server Management Studio / `sqlcmd`**

---

## Instalación y Ejecución

### Paso 1: Crear la base de datos
Abrir **PowerShell** en la carpeta raíz del proyecto y ejecutar el siguiente bloque para crear la base de datos `ServicioTecnicoBD` y cargar los datos de prueba:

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

### Paso 3: Compilar y ejecutar el programa
- **Opción A (Visual Studio):** Abrir `03_WindowsForms/SistemaServicioTecnico.slnx` y presionar **F5** (Iniciar).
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

## Funcionalidades Principales

- **Inicio:** Resumen visual con indicadores de órdenes activas, equipos en reparación, compromisos vencidos y equipos listos para entregar.
- **Órdenes de Servicio:** Registro rápido de equipo y falla; mediante **doble clic** sobre cualquier orden se accede a la gestión de técnicos, servicios, refacciones, anticipos y cobro final.
- **Almacén y Kardex:** Consulta de existencias y ajustes manuales de inventario con trazabilidad.
- **Ventas y Compras:** Venta directa de refacciones en mostrador y registro de compras a proveedores con actualización automática de inventario.
- **Catálogos:** Administración de clientes, equipos, servicios, refacciones, marcas y categorías.
- **Reportes y Auditoría:** Reportes por rango de fechas y bitácora automática de cambios generada por triggers en SQL Server.
