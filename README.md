# Sistema de Gestión de Servicio Técnico

Aplicación de escritorio para administrar un taller de reparación y servicio técnico: permite registrar clientes y equipos, llevar el control de órdenes de servicio de principio a fin, asignar técnicos, controlar refacciones e inventario, realizar ventas en mostrador, registrar compras a proveedores y consultar reportes.

Desarrollado en **C# (.NET Framework 4.8, Windows Forms)** y **Microsoft SQL Server**.

---

## ¿Qué incluye este repositorio?

- **`01_Documentacion/`**
  - `Presentacion_SistemaServicioTecnico.pdf` — Diapositivas de presentación del proyecto.
  - `DocumentoTecnico_SistemaServicioTecnico.pdf` — Documentación técnica del sistema.
  - `SistemaServicioTecnico_ManualUsuario.pdf` — Manual de usuario paso a paso.
  - `servicio tecnico db.png` — Diagrama de la base de datos.
- **`02_SQL/`** — 12 scripts numerados (`01_CrearBase.sql` al `12_Pruebas.sql`) para crear la base de datos, cargar los datos de ejemplo y verificar que todo funcione.
- **`03_WindowsForms/`** — Código fuente del programa y solución de Visual Studio (`SistemaServicioTecnico.slnx`).
- **`04_Evidencias/`** — Capturas de pantalla y video de demostración.

---

## Requisitos para ejecutarlo

- **Windows 10 u 11**
- **Microsoft SQL Server** instalado en la misma computadora (instancia local `.` con inicio de sesión de Windows)
- **Visual Studio 2022** (con soporte para *Aplicaciones de escritorio .NET* y *.NET Framework 4.8*) o **SQL Server Management Studio / `sqlcmd`**

---

## Cómo instalar y ejecutar paso a paso

### Paso 1: Crear la base de datos
Abre **PowerShell** en la carpeta principal del proyecto y ejecuta el siguiente bloque para crear la base de datos `ServicioTecnicoBD` y cargar los datos de prueba:

```powershell
$scripts = Get-ChildItem "02_SQL\*.sql" | Sort-Object Name
foreach ($s in $scripts) {
    Write-Host "Ejecutando $($s.Name)..."
    sqlcmd -S . -E -C -f 65001 -b -i $s.FullName
    if ($LASTEXITCODE -ne 0) { throw "Error en $($s.Name)" }
}
```

> Al terminar, verás el mensaje: `TODAS LAS PRUEBAS SQL PASARON EXITOSAMENTE (34/34).`

### Paso 2: Revisar la conexión (solo si tu SQL Server tiene otro nombre)
El programa ya viene configurado para conectarse a tu SQL Server local (`.`). Si tu instancia se llama distinto (por ejemplo `.\SQLEXPRESS`), abre el archivo `03_WindowsForms/SistemaServicioTecnico/App.config` y cambia `Data Source=.` por `Data Source=.\SQLEXPRESS`.

### Paso 3: Abrir y ejecutar el programa
- **Opción A (Visual Studio):** Abre `03_WindowsForms/SistemaServicioTecnico.slnx` y presiona **F5** (Iniciar).
- **Opción B (Desde consola):**

```powershell
dotnet build "03_WindowsForms/SistemaServicioTecnico.slnx" -c Release
.\03_WindowsForms\SistemaServicioTecnico\bin\Release\net48\SistemaServicioTecnico.exe
```

---

## Usuarios de prueba para iniciar sesión

El sistema incluye usuarios de ejemplo según su puesto dentro del taller:

| Usuario | Contraseña | Puesto / Rol | ¿Qué puede hacer? |
| :--- | :--- | :--- | :--- |
| `admin` | `admin123` | **Administrador** | Acceso completo a todo el sistema y gestión de usuarios |
| `cmendoza` | `Sup#2026!Mendoza` | **Supervisor** | Órdenes, clientes, almacén, compras, ventas, reportes y catálogos |
| `asanchez` | `Rec#2026!Sanchez` | **Recepcionista** | Recibir equipos, crear órdenes, atender clientes, cobrar y vender en mostrador |
| `jmartinez` | `Tec#2026!Martinez` | **Técnico** | Revisar órdenes asignadas, diagnosticar y registrar refacciones usadas |
| `rcruz` | `Aud#2026!Cruz` | **Auditor** | Solo consulta de reportes, historial y bitácora de auditoría |

---

## Funcionalidades principales

- **Inicio:** Resumen visual con contadores de órdenes activas, equipos en reparación, compromisos vencidos y equipos listos para entregar.
- **Órdenes de Servicio:** Registro rápido de equipo y falla; con **doble clic** en cualquier orden puedes asignar técnico, agregar servicios, descontar refacciones, registrar anticipos y cobrar al entregar.
- **Almacén y Kardex:** Consulta de existencias y ajustes manuales de inventario con motivo registrado.
- **Ventas y Compras:** Venta directa de refacciones en mostrador y registro de compras a proveedores que actualizan el inventario automáticamente.
- **Catálogos:** Administración de clientes, equipos, servicios, refacciones, marcas y categorías.
- **Reportes y Auditoría:** Reportes por fechas y registro automático de cambios realizados en el sistema.
