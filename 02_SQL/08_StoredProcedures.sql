USE ServicioTecnicoBD;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Autenticacion y seguridad

-- Obtiene el salt criptografico del usuario unicamente si usuario, empleado y al menos un rol estan activos.
CREATE OR ALTER PROCEDURE dbo.usp_ObtenerSaltUsuario
    @NombreUsuario NVARCHAR(80)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 
        u.IdUsuario,
        u.SaltContrasena,
        u.Activo
    FROM dbo.Usuario u
    INNER JOIN dbo.Empleado e ON u.IdEmpleado = e.IdEmpleado
    WHERE u.NombreUsuario = LTRIM(RTRIM(@NombreUsuario))
      AND u.Activo = 1
      AND e.Activo = 1
      AND u.SaltContrasena IS NOT NULL
      AND EXISTS (
          SELECT 1
          FROM dbo.UsuarioRol ur
          INNER JOIN dbo.Rol r ON ur.IdRol = r.IdRol
          WHERE ur.IdUsuario = u.IdUsuario
            AND r.Activo = 1
      );
END;
GO

-- Valida credenciales mediante hash SHA2_512 (1000 rondas con salt + UTF-16LE) o hash precalculado en cliente, verifica empleado y rol activos y actualiza UltimoAcceso.
CREATE OR ALTER PROCEDURE dbo.usp_ValidarLogin
    @NombreUsuario NVARCHAR(80),
    @Contrasena NVARCHAR(256) = NULL,
    @HashContrasena VARBINARY(256) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @Contrasena IS NULL AND @HashContrasena IS NULL
        RETURN;

    DECLARE @UsuarioLimpio NVARCHAR(80) = LTRIM(RTRIM(@NombreUsuario));
    DECLARE @IdUsuario INT;
    DECLARE @Salt VARBINARY(64);
    DECLARE @HashAlmacenado VARBINARY(256);

    SELECT 
        @IdUsuario = u.IdUsuario,
        @Salt = u.SaltContrasena,
        @HashAlmacenado = u.HashContrasena
    FROM dbo.Usuario u
    INNER JOIN dbo.Empleado e ON u.IdEmpleado = e.IdEmpleado
    WHERE u.NombreUsuario = @UsuarioLimpio
      AND u.Activo = 1
      AND e.Activo = 1
      AND EXISTS (
          SELECT 1
          FROM dbo.UsuarioRol ur
          INNER JOIN dbo.Rol r ON ur.IdRol = r.IdRol
          WHERE ur.IdUsuario = u.IdUsuario
            AND r.Activo = 1
      );

    IF @IdUsuario IS NULL OR @Salt IS NULL
        RETURN;

    DECLARE @HashComparar VARBINARY(256);

    IF @HashContrasena IS NOT NULL
    BEGIN
        SET @HashComparar = @HashContrasena;
    END
    ELSE
    BEGIN
        DECLARE @h VARBINARY(64) = HASHBYTES('SHA2_512', @Salt + CAST(@Contrasena AS VARBINARY(MAX)));
        DECLARE @Ronda INT = 1;
        WHILE @Ronda <= 999
        BEGIN
            SET @h = HASHBYTES('SHA2_512', @h + @Salt);
            SET @Ronda = @Ronda + 1;
        END
        SET @HashComparar = @h;
    END

    IF @HashComparar <> @HashAlmacenado
        RETURN;

    DECLARE @IdEmpleado INT, @NombreEmpleado NVARCHAR(275), @Puesto NVARCHAR(25), @IdRol INT, @Rol NVARCHAR(70);

    SELECT TOP 1
        @IdEmpleado = e.IdEmpleado,
        @NombreEmpleado = LTRIM(RTRIM(e.Nombre + N' ' + ISNULL(e.Apellidos, N''))),
        @Puesto = e.Puesto,
        @IdRol = r.IdRol,
        @Rol = r.Nombre
    FROM dbo.Usuario u
    INNER JOIN dbo.Empleado e ON u.IdEmpleado = e.IdEmpleado
    INNER JOIN dbo.UsuarioRol ur ON u.IdUsuario = ur.IdUsuario
    INNER JOIN dbo.Rol r ON ur.IdRol = r.IdRol
    WHERE u.IdUsuario = @IdUsuario
      AND u.Activo = 1
      AND e.Activo = 1
      AND r.Activo = 1
    ORDER BY ur.IdUsuarioRol;

    IF @IdRol IS NULL
        RETURN;

    UPDATE dbo.Usuario
    SET UltimoAcceso = SYSDATETIME()
    WHERE IdUsuario = @IdUsuario;

    SELECT 
        @IdUsuario AS IdUsuario,
        @UsuarioLimpio AS NombreUsuario,
        @IdEmpleado AS IdEmpleado,
        @NombreEmpleado AS NombreEmpleado,
        @Puesto AS Puesto,
        @IdRol AS IdRol,
        @Rol AS Rol;
END;
GO

-- Inserta o actualiza usuario/empleado/rol protegiendo al ultimo administrador activo y evitando auto-desactivacion.
CREATE OR ALTER PROCEDURE dbo.usp_UsuarioGuardar
    @IdUsuario INT = 0,
    @Nombre NVARCHAR(120),
    @Apellidos NVARCHAR(150),
    @Puesto NVARCHAR(25),
    @NombreUsuario NVARCHAR(80),
    @HashContrasena VARBINARY(256) = NULL,
    @SaltContrasena VARBINARY(64) = NULL,
    @RolNombre NVARCHAR(70),
    @Correo NVARCHAR(254) = NULL,
    @Activo BIT = 1,
    @IdUsuarioEjecutor INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @IdUsuario < 0
            THROW 50072, N'El identificador de usuario no puede ser negativo.', 1;

        SET @Nombre = NULLIF(LTRIM(RTRIM(@Nombre)), N'');
        SET @Apellidos = NULLIF(LTRIM(RTRIM(@Apellidos)), N'');
        SET @Puesto = NULLIF(LTRIM(RTRIM(@Puesto)), N'');
        SET @NombreUsuario = NULLIF(LTRIM(RTRIM(@NombreUsuario)), N'');
        SET @RolNombre = NULLIF(LTRIM(RTRIM(@RolNombre)), N'');
        SET @Correo = NULLIF(LTRIM(RTRIM(@Correo)), N'');

        IF @Nombre IS NULL OR @Apellidos IS NULL
            THROW 50073, N'El nombre y los apellidos del empleado son obligatorios.', 1;

        IF @NombreUsuario IS NULL OR LEN(@NombreUsuario) < 3
            THROW 50074, N'El nombre de usuario debe tener al menos 3 caracteres.', 1;

        IF @IdUsuarioEjecutor IS NOT NULL
            EXEC sys.sp_set_session_context @key = N'IdUsuario', @value = @IdUsuarioEjecutor;

        DECLARE @IdRol INT;
        SELECT @IdRol = IdRol
        FROM dbo.Rol
        WHERE Nombre = @RolNombre AND Activo = 1;

        IF @IdRol IS NULL
            THROW 50075, N'El rol seleccionado no existe o está inactivo.', 1;

        IF @IdUsuario = 0
        BEGIN
            IF @HashContrasena IS NULL OR @SaltContrasena IS NULL
                THROW 50076, N'La contraseña y su salt son obligatorios al crear un usuario.', 1;

            INSERT INTO dbo.Empleado (Nombre, Apellidos, Puesto, Correo, Activo)
            VALUES (@Nombre, @Apellidos, @Puesto, @Correo, @Activo);

            DECLARE @NuevoIdEmpleado INT = CAST(SCOPE_IDENTITY() AS INT);

            INSERT INTO dbo.Usuario (IdEmpleado, NombreUsuario, HashContrasena, SaltContrasena, FechaAlta, Activo)
            VALUES (@NuevoIdEmpleado, @NombreUsuario, @HashContrasena, @SaltContrasena, SYSDATETIME(), @Activo);

            DECLARE @NuevoIdUsuario INT = CAST(SCOPE_IDENTITY() AS INT);

            INSERT INTO dbo.UsuarioRol (IdUsuario, IdRol, FechaAsignacion)
            VALUES (@NuevoIdUsuario, @IdRol, SYSDATETIME());

            COMMIT TRANSACTION;
            SELECT @NuevoIdUsuario AS IdGenerado;
            RETURN;
        END

        DECLARE @IdEmpleado INT;
        SELECT @IdEmpleado = IdEmpleado
        FROM dbo.Usuario WITH (UPDLOCK, HOLDLOCK)
        WHERE IdUsuario = @IdUsuario;

        IF @IdEmpleado IS NULL
            THROW 50077, N'El usuario especificado no existe.', 1;

        IF @IdUsuarioEjecutor IS NOT NULL AND @IdUsuario = @IdUsuarioEjecutor AND @Activo = 0
            THROW 50071, N'No puede desactivar su propia cuenta de usuario.', 1;

        DECLARE @EsAdminActual BIT = 0;
        IF EXISTS (
            SELECT 1
            FROM dbo.Usuario u
            INNER JOIN dbo.Empleado e ON u.IdEmpleado = e.IdEmpleado
            INNER JOIN dbo.UsuarioRol ur ON u.IdUsuario = ur.IdUsuario
            INNER JOIN dbo.Rol r ON ur.IdRol = r.IdRol
            WHERE u.IdUsuario = @IdUsuario
              AND u.Activo = 1
              AND e.Activo = 1
              AND r.Activo = 1
              AND r.Nombre = N'Administrador'
        )
            SET @EsAdminActual = 1;

        IF @EsAdminActual = 1 AND (@Activo = 0 OR @RolNombre <> N'Administrador')
        BEGIN
            IF NOT EXISTS (
                SELECT 1
                FROM dbo.Usuario u2
                INNER JOIN dbo.Empleado e2 ON u2.IdEmpleado = e2.IdEmpleado
                INNER JOIN dbo.UsuarioRol ur2 ON u2.IdUsuario = ur2.IdUsuario
                INNER JOIN dbo.Rol r2 ON ur2.IdRol = r2.IdRol
                WHERE u2.IdUsuario <> @IdUsuario
                  AND u2.Activo = 1
                  AND e2.Activo = 1
                  AND r2.Activo = 1
                  AND r2.Nombre = N'Administrador'
            )
                THROW 50070, N'No se puede desactivar ni cambiar de rol al último administrador activo del sistema.', 1;
        END

        UPDATE dbo.Empleado
        SET Nombre = @Nombre,
            Apellidos = @Apellidos,
            Puesto = @Puesto,
            Correo = @Correo,
            Activo = @Activo
        WHERE IdEmpleado = @IdEmpleado;

        IF @HashContrasena IS NOT NULL AND @SaltContrasena IS NOT NULL
        BEGIN
            UPDATE dbo.Usuario
            SET NombreUsuario = @NombreUsuario,
                HashContrasena = @HashContrasena,
                SaltContrasena = @SaltContrasena,
                Activo = @Activo
            WHERE IdUsuario = @IdUsuario;
        END
        ELSE
        BEGIN
            UPDATE dbo.Usuario
            SET NombreUsuario = @NombreUsuario,
                Activo = @Activo
            WHERE IdUsuario = @IdUsuario;
        END

        DELETE FROM dbo.UsuarioRol WHERE IdUsuario = @IdUsuario;
        INSERT INTO dbo.UsuarioRol (IdUsuario, IdRol, FechaAsignacion)
        VALUES (@IdUsuario, @IdRol, SYSDATETIME());

        COMMIT TRANSACTION;
        SELECT CAST(@IdUsuario AS INT) AS IdGenerado;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- Consulta la bitacora de auditoria sin exponer la tabla Usuario directamente ni hashes/salts.
CREATE OR ALTER PROCEDURE dbo.usp_ObtenerAuditoria
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 
        a.IdAuditoria AS ID,
        COALESCE(u.NombreUsuario, N'Sistema') AS Usuario,
        a.TablaAfectada AS Tabla,
        a.IdRegistro AS Registro,
        a.Operacion,
        ISNULL(a.ValorAnterior, N'-') AS ValorAnterior,
        ISNULL(a.ValorNuevo, N'-') AS ValorNuevo,
        a.FechaEvento AS Fecha
    FROM dbo.Auditoria a
    LEFT JOIN dbo.Usuario u ON a.IdUsuario = u.IdUsuario
    ORDER BY a.IdAuditoria DESC;
END;
GO

-- 2. Procedimientos de catalogos

-- Inserta o actualiza un cliente validando nombre obligatorio, ID valido y normalizando cadenas vacias a NULL.
CREATE OR ALTER PROCEDURE dbo.usp_ClienteGuardar
    @IdCliente INT = 0,
    @Nombre NVARCHAR(120),
    @Apellidos NVARCHAR(150) = NULL,
    @Telefono NVARCHAR(25) = NULL,
    @Correo NVARCHAR(254) = NULL,
    @Direccion NVARCHAR(300) = NULL,
    @Activo BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    IF @IdCliente < 0
        THROW 50009, N'El identificador del cliente no puede ser negativo.', 1;

    SET @Nombre = LTRIM(RTRIM(@Nombre));
    SET @Apellidos = NULLIF(LTRIM(RTRIM(@Apellidos)), N'');
    SET @Telefono = NULLIF(LTRIM(RTRIM(@Telefono)), N'');
    SET @Correo = NULLIF(LTRIM(RTRIM(@Correo)), N'');
    SET @Direccion = NULLIF(LTRIM(RTRIM(@Direccion)), N'');

    IF @Nombre IS NULL OR LEN(@Nombre) = 0
        THROW 50001, N'El nombre del cliente es obligatorio.', 1;

    IF @IdCliente = 0
    BEGIN
        INSERT INTO dbo.Cliente (Nombre, Apellidos, Telefono, Correo, Direccion, Activo)
        VALUES (@Nombre, @Apellidos, @Telefono, @Correo, @Direccion, @Activo);

        SELECT CAST(SCOPE_IDENTITY() AS INT) AS IdGenerado;
    END
    ELSE
    BEGIN
        UPDATE dbo.Cliente
        SET Nombre = @Nombre,
            Apellidos = @Apellidos,
            Telefono = @Telefono,
            Correo = @Correo,
            Direccion = @Direccion,
            Activo = @Activo
        WHERE IdCliente = @IdCliente;

        IF @@ROWCOUNT = 0
            THROW 50009, N'No se encontró el cliente especificado.', 1;

        SELECT CAST(@IdCliente AS INT) AS IdGenerado;
    END
END;
GO

-- Inserta o actualiza una refaccion dentro de transaccion, creando inventario e insertando movimiento inicial en Kardex si StockInicial > 0.
CREATE OR ALTER PROCEDURE dbo.usp_RefaccionGuardar
    @IdRefaccion INT = 0,
    @IdCategoriaRefaccion INT,
    @SKU NVARCHAR(60),
    @Nombre NVARCHAR(160),
    @Descripcion NVARCHAR(500) = NULL,
    @CostoReferencia DECIMAL(12,2) = 0,
    @PrecioVenta DECIMAL(12,2) = 0,
    @StockMinimo INT = 0,
    @StockInicial INT = 0,
    @Activo BIT = 1,
    @IdUsuario INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @IdRefaccion < 0
            THROW 50009, N'El identificador de la refacción no puede ser negativo.', 1;

        SET @SKU = LTRIM(RTRIM(@SKU));
        SET @Nombre = LTRIM(RTRIM(@Nombre));
        SET @Descripcion = NULLIF(LTRIM(RTRIM(@Descripcion)), N'');

        IF @SKU IS NULL OR LEN(@SKU) = 0
            THROW 50002, N'El SKU es obligatorio.', 1;

        IF @Nombre IS NULL OR LEN(@Nombre) = 0
            THROW 50002, N'El nombre de la refacción es obligatorio.', 1;

        IF @PrecioVenta < 0 OR @CostoReferencia < 0
            THROW 50003, N'Los precios y costos no pueden ser negativos.', 1;

        IF @StockMinimo < 0
            THROW 50003, N'El stock mínimo no puede ser negativo.', 1;

        IF @IdRefaccion = 0 AND ISNULL(@StockInicial, 0) < 0
            THROW 50003, N'El stock inicial no puede ser negativo.', 1;

        IF @IdUsuario IS NOT NULL
            EXEC sys.sp_set_session_context @key = N'IdUsuario', @value = @IdUsuario;

        DECLARE @UsuarioEfectivo INT = COALESCE(@IdUsuario, TRY_CAST(SESSION_CONTEXT(N'IdUsuario') AS INT));

        IF @IdRefaccion = 0
        BEGIN
            INSERT INTO dbo.Refaccion (IdCategoriaRefaccion, SKU, Nombre, Descripcion, CostoReferencia, PrecioVenta, StockMinimo, Activo)
            VALUES (@IdCategoriaRefaccion, @SKU, @Nombre, @Descripcion, @CostoReferencia, @PrecioVenta, @StockMinimo, @Activo);

            DECLARE @NuevoId INT = CAST(SCOPE_IDENTITY() AS INT);
            DECLARE @StockFinal INT = ISNULL(@StockInicial, 0);

            INSERT INTO dbo.Inventario (IdRefaccion, Existencia, FechaActualizacion)
            VALUES (@NuevoId, @StockFinal, SYSDATETIME());

            IF @StockFinal > 0
            BEGIN
                INSERT INTO dbo.MovimientoInventario (
                    IdRefaccion, IdCompra, IdVentaRefaccion, IdOrdenServicio, IdUsuario,
                    TipoMovimiento, Cantidad, Motivo, FechaMovimiento
                )
                VALUES (
                    @NuevoId, NULL, NULL, NULL, @UsuarioEfectivo,
                    N'Entrada', @StockFinal, N'Inventario inicial al registrar refacción', SYSDATETIME()
                );
            END

            COMMIT TRANSACTION;
            SELECT @NuevoId AS IdGenerado;
            RETURN;
        END

        UPDATE dbo.Refaccion
        SET IdCategoriaRefaccion = @IdCategoriaRefaccion,
            SKU = @SKU,
            Nombre = @Nombre,
            Descripcion = @Descripcion,
            CostoReferencia = @CostoReferencia,
            PrecioVenta = @PrecioVenta,
            StockMinimo = @StockMinimo,
            Activo = @Activo
        WHERE IdRefaccion = @IdRefaccion;

        IF @@ROWCOUNT = 0
            THROW 50009, N'No se encontró la refacción especificada.', 1;

        COMMIT TRANSACTION;
        SELECT CAST(@IdRefaccion AS INT) AS IdGenerado;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- Inserta o actualiza un proveedor validando nombre comercial, normalizando opcionales y verificando @@ROWCOUNT.
CREATE OR ALTER PROCEDURE dbo.usp_ProveedorGuardar
    @IdProveedor INT = 0,
    @Nombre NVARCHAR(180),
    @RFC NVARCHAR(13) = NULL,
    @Contacto NVARCHAR(120) = NULL,
    @Telefono NVARCHAR(25) = NULL,
    @Correo NVARCHAR(254) = NULL,
    @Direccion NVARCHAR(300) = NULL,
    @Activo BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    IF @IdProveedor < 0
        THROW 50009, N'El identificador del proveedor no puede ser negativo.', 1;

    SET @Nombre = LTRIM(RTRIM(@Nombre));
    SET @RFC = NULLIF(UPPER(LTRIM(RTRIM(@RFC))), N'');
    SET @Contacto = NULLIF(LTRIM(RTRIM(@Contacto)), N'');
    SET @Telefono = NULLIF(LTRIM(RTRIM(@Telefono)), N'');
    SET @Correo = NULLIF(LTRIM(RTRIM(@Correo)), N'');
    SET @Direccion = NULLIF(LTRIM(RTRIM(@Direccion)), N'');

    IF @Nombre IS NULL OR LEN(@Nombre) = 0
        THROW 50004, N'El nombre del proveedor es obligatorio.', 1;

    IF @IdProveedor = 0
    BEGIN
        INSERT INTO dbo.Proveedor (Nombre, RFC, Contacto, Telefono, Correo, Direccion, Activo)
        VALUES (@Nombre, @RFC, @Contacto, @Telefono, @Correo, @Direccion, @Activo);

        SELECT CAST(SCOPE_IDENTITY() AS INT) AS IdGenerado;
    END
    ELSE
    BEGIN
        UPDATE dbo.Proveedor
        SET Nombre = @Nombre,
            RFC = @RFC,
            Contacto = @Contacto,
            Telefono = @Telefono,
            Correo = @Correo,
            Direccion = @Direccion,
            Activo = @Activo
        WHERE IdProveedor = @IdProveedor;

        IF @@ROWCOUNT = 0
            THROW 50009, N'No se encontró el proveedor especificado.', 1;

        SELECT CAST(@IdProveedor AS INT) AS IdGenerado;
    END
END;
GO

-- Inserta o actualiza un servicio del catalogo de taller validando categoria, precio base y @@ROWCOUNT.
CREATE OR ALTER PROCEDURE dbo.usp_ServicioGuardar
    @IdServicio INT = 0,
    @IdCategoriaServicio INT,
    @Nombre NVARCHAR(160),
    @Descripcion NVARCHAR(400) = NULL,
    @PrecioBase DECIMAL(12,2) = 0,
    @Activo BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    IF @IdServicio < 0
        THROW 50009, N'El identificador del servicio no puede ser negativo.', 1;

    SET @Nombre = LTRIM(RTRIM(@Nombre));
    SET @Descripcion = NULLIF(LTRIM(RTRIM(@Descripcion)), N'');

    IF @Nombre IS NULL OR LEN(@Nombre) = 0
        THROW 50005, N'El nombre del servicio es obligatorio.', 1;

    IF @PrecioBase < 0
        THROW 50006, N'El precio base del servicio no puede ser negativo.', 1;

    IF @IdServicio = 0
    BEGIN
        INSERT INTO dbo.Servicio (IdCategoriaServicio, Nombre, Descripcion, PrecioBase, Activo)
        VALUES (@IdCategoriaServicio, @Nombre, @Descripcion, @PrecioBase, @Activo);

        SELECT CAST(SCOPE_IDENTITY() AS INT) AS IdGenerado;
    END
    ELSE
    BEGIN
        UPDATE dbo.Servicio
        SET IdCategoriaServicio = @IdCategoriaServicio,
            Nombre = @Nombre,
            Descripcion = @Descripcion,
            PrecioBase = @PrecioBase,
            Activo = @Activo
        WHERE IdServicio = @IdServicio;

        IF @@ROWCOUNT = 0
            THROW 50009, N'No se encontró el servicio especificado.', 1;

        SELECT CAST(@IdServicio AS INT) AS IdGenerado;
    END
END;
GO

-- Inserta o actualiza un equipo validando cambio de propietario si ya existen ordenes asociadas.
CREATE OR ALTER PROCEDURE dbo.usp_EquipoGuardar
    @IdEquipo INT = 0,
    @IdCliente INT,
    @IdTipoEquipo INT,
    @IdMarca INT,
    @Modelo NVARCHAR(130),
    @NumeroSerie NVARCHAR(120) = NULL,
    @Caracteristicas NVARCHAR(500) = NULL,
    @Activo BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    IF @IdEquipo < 0
        THROW 50009, N'El identificador del equipo no puede ser negativo.', 1;

    SET @Modelo = LTRIM(RTRIM(@Modelo));
    SET @NumeroSerie = NULLIF(LTRIM(RTRIM(@NumeroSerie)), N'');
    SET @Caracteristicas = NULLIF(LTRIM(RTRIM(@Caracteristicas)), N'');

    IF @Modelo IS NULL OR LEN(@Modelo) = 0
        THROW 50007, N'El modelo del equipo es obligatorio.', 1;

    IF @IdEquipo = 0
    BEGIN
        INSERT INTO dbo.Equipo (IdCliente, IdTipoEquipo, IdMarca, Modelo, NumeroSerie, Caracteristicas, Activo)
        VALUES (@IdCliente, @IdTipoEquipo, @IdMarca, @Modelo, @NumeroSerie, @Caracteristicas, @Activo);

        SELECT CAST(SCOPE_IDENTITY() AS INT) AS IdGenerado;
    END
    ELSE
    BEGIN
        DECLARE @IdClienteActual INT;
        SELECT @IdClienteActual = IdCliente FROM dbo.Equipo WHERE IdEquipo = @IdEquipo;

        IF @IdClienteActual IS NULL
            THROW 50009, N'No se encontró el equipo especificado.', 1;

        IF @IdClienteActual <> @IdCliente AND EXISTS (SELECT 1 FROM dbo.OrdenServicio WHERE IdEquipo = @IdEquipo)
            THROW 50008, N'No se puede cambiar el propietario de un equipo que ya tiene órdenes de servicio.', 1;

        UPDATE dbo.Equipo
        SET IdCliente = @IdCliente,
            IdTipoEquipo = @IdTipoEquipo,
            IdMarca = @IdMarca,
            Modelo = @Modelo,
            NumeroSerie = @NumeroSerie,
            Caracteristicas = @Caracteristicas,
            Activo = @Activo
        WHERE IdEquipo = @IdEquipo;

        SELECT CAST(@IdEquipo AS INT) AS IdGenerado;
    END
END;
GO

-- Inserta o actualiza registros en catalogos base (TipoEquipo, Marca, CategoriaServicio, CategoriaRefaccion).
CREATE OR ALTER PROCEDURE dbo.usp_CatalogoBaseGuardar
    @TipoCatalogo NVARCHAR(40),
    @Id INT = 0,
    @Nombre NVARCHAR(100),
    @Descripcion NVARCHAR(250) = NULL,
    @Activo BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    IF @Id < 0
        THROW 50009, N'El identificador del catálogo no puede ser negativo.', 1;

    SET @TipoCatalogo = LTRIM(RTRIM(@TipoCatalogo));
    SET @Nombre = LTRIM(RTRIM(@Nombre));
    SET @Descripcion = NULLIF(LTRIM(RTRIM(@Descripcion)), N'');

    IF @Nombre IS NULL OR LEN(@Nombre) = 0
        THROW 50009, N'El nombre del elemento de catálogo es obligatorio.', 1;

    IF @TipoCatalogo = N'TipoEquipo'
    BEGIN
        IF @Id = 0
        BEGIN
            INSERT INTO dbo.TipoEquipo (Nombre, Descripcion, Activo) VALUES (@Nombre, @Descripcion, @Activo);
            SELECT CAST(SCOPE_IDENTITY() AS INT) AS IdGenerado;
        END
        ELSE
        BEGIN
            UPDATE dbo.TipoEquipo SET Nombre = @Nombre, Descripcion = @Descripcion, Activo = @Activo WHERE IdTipoEquipo = @Id;
            IF @@ROWCOUNT = 0 THROW 50009, N'No se encontró el tipo de equipo especificado.', 1;
            SELECT CAST(@Id AS INT) AS IdGenerado;
        END
    END
    ELSE IF @TipoCatalogo = N'Marca'
    BEGIN
        IF @Id = 0
        BEGIN
            INSERT INTO dbo.Marca (Nombre, Activo) VALUES (@Nombre, @Activo);
            SELECT CAST(SCOPE_IDENTITY() AS INT) AS IdGenerado;
        END
        ELSE
        BEGIN
            UPDATE dbo.Marca SET Nombre = @Nombre, Activo = @Activo WHERE IdMarca = @Id;
            IF @@ROWCOUNT = 0 THROW 50009, N'No se encontró la marca especificada.', 1;
            SELECT CAST(@Id AS INT) AS IdGenerado;
        END
    END
    ELSE IF @TipoCatalogo = N'CategoriaServicio'
    BEGIN
        IF @Id = 0
        BEGIN
            INSERT INTO dbo.CategoriaServicio (Nombre, Activo) VALUES (@Nombre, @Activo);
            SELECT CAST(SCOPE_IDENTITY() AS INT) AS IdGenerado;
        END
        ELSE
        BEGIN
            UPDATE dbo.CategoriaServicio SET Nombre = @Nombre, Activo = @Activo WHERE IdCategoriaServicio = @Id;
            IF @@ROWCOUNT = 0 THROW 50009, N'No se encontró la categoría de servicio especificada.', 1;
            SELECT CAST(@Id AS INT) AS IdGenerado;
        END
    END
    ELSE IF @TipoCatalogo = N'CategoriaRefaccion'
    BEGIN
        IF @Id = 0
        BEGIN
            INSERT INTO dbo.CategoriaRefaccion (Nombre, Activo) VALUES (@Nombre, @Activo);
            SELECT CAST(SCOPE_IDENTITY() AS INT) AS IdGenerado;
        END
        ELSE
        BEGIN
            UPDATE dbo.CategoriaRefaccion SET Nombre = @Nombre, Activo = @Activo WHERE IdCategoriaRefaccion = @Id;
            IF @@ROWCOUNT = 0 THROW 50009, N'No se encontró la categoría de refacción especificada.', 1;
            SELECT CAST(@Id AS INT) AS IdGenerado;
        END
    END
    ELSE
        THROW 50009, N'Tipo de catálogo no reconocido.', 1;
END;
GO

-- 3. Procedimientos transaccionales de procesos

-- Registra una nueva orden de servicio validando activos, fecha prometida y trazabilidad en historial.
CREATE OR ALTER PROCEDURE dbo.usp_RegistrarOrdenServicio
    @Folio NVARCHAR(40),
    @IdCliente INT,
    @IdEquipo INT,
    @IdUsuarioRecepcion INT,
    @FallaReportada NVARCHAR(1000),
    @Observaciones NVARCHAR(1000) = NULL,
    @Presupuesto DECIMAL(12,2) = NULL,
    @FechaPrometida DATETIME2(0) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM dbo.Cliente WHERE IdCliente = @IdCliente AND Activo = 1)
            THROW 50010, N'El cliente especificado no existe o está inactivo.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Equipo WHERE IdEquipo = @IdEquipo AND IdCliente = @IdCliente AND Activo = 1)
            THROW 50010, N'El equipo seleccionado no pertenece al cliente o está inactivo.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WHERE IdUsuario = @IdUsuarioRecepcion AND Activo = 1)
            THROW 50010, N'El usuario de recepción no es válido o está inactivo.', 1;

        DECLARE @Ahora DATETIME2(0) = SYSDATETIME();
        IF @FechaPrometida IS NOT NULL AND @FechaPrometida < @Ahora
            THROW 50011, N'La fecha prometida no puede ser anterior a la fecha y hora actual del servidor.', 1;

        EXEC sys.sp_set_session_context @key = N'IdUsuario', @value = @IdUsuarioRecepcion;

        DECLARE @IdEstadoInicial INT = (SELECT TOP 1 IdEstadoOrden FROM dbo.EstadoOrden WHERE Nombre = N'Recibida' AND Activo = 1);

        INSERT INTO dbo.OrdenServicio (
            Folio, IdCliente, IdEquipo, IdEstadoOrden, IdUsuarioRecepcion, 
            FechaRecepcion, FechaPrometida, FallaReportada, Observaciones, Presupuesto
        )
        VALUES (
            @Folio, @IdCliente, @IdEquipo, @IdEstadoInicial, @IdUsuarioRecepcion, 
            @Ahora, @FechaPrometida, LTRIM(RTRIM(@FallaReportada)), NULLIF(LTRIM(RTRIM(@Observaciones)), N''), @Presupuesto
        );

        DECLARE @IdOrdenGenerada INT = CAST(SCOPE_IDENTITY() AS INT);

        INSERT INTO dbo.HistorialEstadoOrden (IdOrdenServicio, IdEstadoAnterior, IdEstadoNuevo, IdUsuario, FechaCambio, Motivo)
        VALUES (@IdOrdenGenerada, NULL, @IdEstadoInicial, @IdUsuarioRecepcion, @Ahora, N'Recepción de equipo en taller');

        COMMIT TRANSACTION;

        SELECT @IdOrdenGenerada AS IdOrdenServicio, @Folio AS Folio;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- Actualiza datos clinicos/presupuesto/estado intermedio de una orden en transaccion unica con bloqueo y control de historial.
CREATE OR ALTER PROCEDURE dbo.usp_OrdenServicioActualizar
    @IdOrdenServicio INT,
    @IdNuevoEstado INT,
    @IdUsuario INT,
    @FallaReportada NVARCHAR(1000),
    @DiagnosticoGeneral NVARCHAR(1000) = NULL,
    @Presupuesto DECIMAL(12,2) = NULL,
    @FechaPrometida DATETIME2(0) = NULL,
    @Motivo NVARCHAR(400) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WHERE IdUsuario = @IdUsuario AND Activo = 1)
            THROW 50036, N'El usuario ejecutor no existe o está inactivo.', 1;

        SET @FallaReportada = NULLIF(LTRIM(RTRIM(@FallaReportada)), N'');
        SET @DiagnosticoGeneral = NULLIF(LTRIM(RTRIM(@DiagnosticoGeneral)), N'');
        SET @Motivo = NULLIF(LTRIM(RTRIM(@Motivo)), N'');

        IF @FallaReportada IS NULL
            THROW 50037, N'La falla reportada es obligatoria.', 1;

        IF @Presupuesto IS NOT NULL AND @Presupuesto < 0
            THROW 50038, N'El presupuesto no puede ser negativo.', 1;

        DECLARE @IdEstadoActual INT, @EsFinalActual BIT, @FechaRecepcion DATETIME2(0);

        SELECT 
            @IdEstadoActual = o.IdEstadoOrden,
            @EsFinalActual = eo.EsFinal,
            @FechaRecepcion = o.FechaRecepcion
        FROM dbo.OrdenServicio o WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
        WHERE o.IdOrdenServicio = @IdOrdenServicio;

        IF @IdEstadoActual IS NULL
            THROW 50030, N'La orden de servicio especificada no existe.', 1;

        IF @EsFinalActual = 1
            THROW 50032, N'No se puede modificar ni reabrir una orden en estado final (Entregada o Cancelada).', 1;

        DECLARE @EsFinalDestino BIT, @EstadoDestinoActivo BIT;
        SELECT 
            @EsFinalDestino = EsFinal,
            @EstadoDestinoActivo = Activo
        FROM dbo.EstadoOrden
        WHERE IdEstadoOrden = @IdNuevoEstado;

        IF @EstadoDestinoActivo IS NULL OR @EstadoDestinoActivo = 0
            THROW 50035, N'El estado de destino no existe o se encuentra inactivo.', 1;

        IF @EsFinalDestino = 1 OR @IdNuevoEstado IN (8, 9)
            THROW 50033, N'No se permite pasar a estados finales (Entregada o Cancelada) desde edición; utilice el módulo de cierre o cancelación.', 1;

        IF @FechaPrometida IS NOT NULL AND @FechaPrometida < @FechaRecepcion
            THROW 50034, N'La fecha prometida no puede ser anterior a la fecha de recepción de la orden.', 1;

        EXEC sys.sp_set_session_context @key = N'IdUsuario', @value = @IdUsuario;

        IF @IdNuevoEstado <> @IdEstadoActual
        BEGIN
            EXEC sys.sp_set_session_context @key = N'SkipHistorialTrigger', @value = 1;

            INSERT INTO dbo.HistorialEstadoOrden (IdOrdenServicio, IdEstadoAnterior, IdEstadoNuevo, IdUsuario, FechaCambio, Motivo)
            VALUES (@IdOrdenServicio, @IdEstadoActual, @IdNuevoEstado, @IdUsuario, SYSDATETIME(), ISNULL(@Motivo, N'Actualización de orden en taller'));

            UPDATE dbo.OrdenServicio
            SET IdEstadoOrden = @IdNuevoEstado,
                FallaReportada = @FallaReportada,
                DiagnosticoGeneral = @DiagnosticoGeneral,
                Presupuesto = @Presupuesto,
                FechaPrometida = @FechaPrometida
            WHERE IdOrdenServicio = @IdOrdenServicio;

            EXEC sys.sp_set_session_context @key = N'SkipHistorialTrigger', @value = 0;
        END
        ELSE
        BEGIN
            UPDATE dbo.OrdenServicio
            SET FallaReportada = @FallaReportada,
                DiagnosticoGeneral = @DiagnosticoGeneral,
                Presupuesto = @Presupuesto,
                FechaPrometida = @FechaPrometida
            WHERE IdOrdenServicio = @IdOrdenServicio;
        END

        COMMIT TRANSACTION;
        SELECT @IdOrdenServicio AS IdOrdenServicio, @IdNuevoEstado AS NuevoEstado;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        EXEC sys.sp_set_session_context @key = N'SkipHistorialTrigger', @value = 0;
        THROW;
    END CATCH
END;
GO

-- Aplica un cobro o anticipo validando estado del padre, saldo pendiente sin sobrepago y catalogos activos.
CREATE OR ALTER PROCEDURE dbo.usp_RegistrarPago
    @IdOrdenServicio INT = NULL,
    @IdVentaRefaccion INT = NULL,
    @IdMetodoPago INT,
    @IdUsuario INT,
    @Importe DECIMAL(12,2),
    @Referencia NVARCHAR(120) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF (@IdOrdenServicio IS NULL AND @IdVentaRefaccion IS NULL) OR (@IdOrdenServicio IS NOT NULL AND @IdVentaRefaccion IS NOT NULL)
            THROW 50020, N'El pago debe pertenecer a una Orden de Servicio o a una Venta, no a ambas ni a ninguna.', 1;

        IF @Importe IS NULL OR @Importe <= 0
            THROW 50021, N'El importe a pagar debe ser mayor a cero.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.MetodoPago WHERE IdMetodoPago = @IdMetodoPago AND Activo = 1)
            THROW 50027, N'El método de pago especificado no existe o está inactivo.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WHERE IdUsuario = @IdUsuario AND Activo = 1)
            THROW 50028, N'El usuario que registra el pago no existe o está inactivo.', 1;

        EXEC sys.sp_set_session_context @key = N'IdUsuario', @value = @IdUsuario;

        IF @IdOrdenServicio IS NOT NULL
        BEGIN
            DECLARE @EsFinalOrden BIT;
            SELECT @EsFinalOrden = eo.EsFinal
            FROM dbo.OrdenServicio o WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
            WHERE o.IdOrdenServicio = @IdOrdenServicio;

            IF @EsFinalOrden IS NULL
                THROW 50022, N'La orden de servicio especificada no existe.', 1;

            IF @EsFinalOrden = 1
                THROW 50022, N'No se pueden registrar pagos sobre una orden entregada o cancelada.', 1;

            DECLARE @SaldoOrden DECIMAL(12,2) = dbo.fn_SaldoPendienteOrden(@IdOrdenServicio);

            IF @SaldoOrden <= 0
                THROW 50023, N'La orden no tiene saldo pendiente calculado; agregue al menos un servicio o refacción antes de registrar un anticipo.', 1;

            IF @Importe > @SaldoOrden
                THROW 50024, N'El importe excede el saldo pendiente de la orden.', 1;
        END

        IF @IdVentaRefaccion IS NOT NULL
        BEGIN
            DECLARE @EstadoVenta NVARCHAR(20);
            SELECT @EstadoVenta = Estado
            FROM dbo.VentaRefaccion WITH (UPDLOCK, HOLDLOCK)
            WHERE IdVentaRefaccion = @IdVentaRefaccion;

            IF @EstadoVenta IS NULL
                THROW 50025, N'La venta especificada no existe.', 1;

            IF @EstadoVenta <> N'Confirmada'
                THROW 50025, N'Solo se pueden registrar pagos sobre ventas en estado Confirmada.', 1;

            DECLARE @TotalVenta DECIMAL(12,2) = ISNULL((SELECT SUM(Cantidad * PrecioUnitario) FROM dbo.DetalleVenta WHERE IdVentaRefaccion = @IdVentaRefaccion), 0);
            DECLARE @PagadoVenta DECIMAL(12,2) = ISNULL((SELECT SUM(Importe) FROM dbo.Pago WHERE IdVentaRefaccion = @IdVentaRefaccion AND Estado = N'Aplicado'), 0);
            DECLARE @SaldoVenta DECIMAL(12,2) = @TotalVenta - @PagadoVenta;

            IF @SaldoVenta <= 0
                THROW 50026, N'La venta ya se encuentra liquidada en su totalidad.', 1;

            IF @Importe > @SaldoVenta
                THROW 50026, N'El importe excede el saldo pendiente de la venta.', 1;
        END

        INSERT INTO dbo.Pago (IdOrdenServicio, IdVentaRefaccion, IdMetodoPago, IdUsuario, Importe, FechaPago, Referencia, Estado)
        VALUES (@IdOrdenServicio, @IdVentaRefaccion, @IdMetodoPago, @IdUsuario, @Importe, SYSDATETIME(), NULLIF(LTRIM(RTRIM(@Referencia)), N''), N'Aplicado');

        DECLARE @IdPagoGenerado INT = CAST(SCOPE_IDENTITY() AS INT);

        COMMIT TRANSACTION;

        SELECT @IdPagoGenerado AS IdPago;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- 4. Procedimientos administrativos, taller y de ajuste

-- Cambia el estado de una orden entre estados no finales prohibiendo reapertura de finales o salto a Entregada/Cancelada.
CREATE OR ALTER PROCEDURE dbo.usp_CambiarEstadoOrden
    @IdOrdenServicio INT,
    @IdNuevoEstado INT,
    @IdUsuario INT,
    @Motivo NVARCHAR(400) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WHERE IdUsuario = @IdUsuario AND Activo = 1)
            THROW 50036, N'El usuario especificado no existe o está inactivo.', 1;

        DECLARE @IdEstadoActual INT, @EsFinalActual BIT;

        SELECT 
            @IdEstadoActual = o.IdEstadoOrden,
            @EsFinalActual = eo.EsFinal
        FROM dbo.OrdenServicio o WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
        WHERE o.IdOrdenServicio = @IdOrdenServicio;

        IF @IdEstadoActual IS NULL
            THROW 50030, N'La orden de servicio especificada no existe.', 1;

        IF @EsFinalActual = 1
            THROW 50032, N'No se puede reabrir ni cambiar el estado de una orden en estado final.', 1;

        DECLARE @EsFinalDestino BIT, @EstadoDestinoActivo BIT;
        SELECT 
            @EsFinalDestino = EsFinal,
            @EstadoDestinoActivo = Activo
        FROM dbo.EstadoOrden
        WHERE IdEstadoOrden = @IdNuevoEstado;

        IF @EstadoDestinoActivo IS NULL OR @EstadoDestinoActivo = 0
            THROW 50035, N'El estado de destino no existe o se encuentra inactivo.', 1;

        IF @EsFinalDestino = 1 OR @IdNuevoEstado IN (8, 9)
            THROW 50033, N'Las transiciones hacia Entregada o Cancelada deben ejecutarse mediante sus procedimientos transaccionales de cierre o cancelación.', 1;

        IF @IdEstadoActual = @IdNuevoEstado
            THROW 50031, N'La orden ya se encuentra en el estado indicado.', 1;

        EXEC sys.sp_set_session_context @key = N'IdUsuario', @value = @IdUsuario;
        EXEC sys.sp_set_session_context @key = N'SkipHistorialTrigger', @value = 1;

        INSERT INTO dbo.HistorialEstadoOrden (IdOrdenServicio, IdEstadoAnterior, IdEstadoNuevo, IdUsuario, FechaCambio, Motivo)
        VALUES (@IdOrdenServicio, @IdEstadoActual, @IdNuevoEstado, @IdUsuario, SYSDATETIME(), NULLIF(LTRIM(RTRIM(@Motivo)), N''));

        UPDATE dbo.OrdenServicio
        SET IdEstadoOrden = @IdNuevoEstado
        WHERE IdOrdenServicio = @IdOrdenServicio;

        EXEC sys.sp_set_session_context @key = N'SkipHistorialTrigger', @value = 0;

        COMMIT TRANSACTION;

        SELECT @IdOrdenServicio AS IdOrdenServicio, @IdNuevoEstado AS NuevoEstado;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        EXEC sys.sp_set_session_context @key = N'SkipHistorialTrigger', @value = 0;
        THROW;
    END CATCH
END;
GO

-- Asigna o reasigna tecnico a una orden activa respetando unicidad de responsable activo.
CREATE OR ALTER PROCEDURE dbo.usp_OrdenTecnicoAsignar
    @IdOrdenServicio INT,
    @IdEmpleadoTecnico INT,
    @EsResponsable BIT = 1,
    @IdUsuario INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WHERE IdUsuario = @IdUsuario AND Activo = 1)
            THROW 50036, N'El usuario ejecutor no existe o está inactivo.', 1;

        DECLARE @EsFinal BIT;
        SELECT @EsFinal = eo.EsFinal
        FROM dbo.OrdenServicio o WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
        WHERE o.IdOrdenServicio = @IdOrdenServicio;

        IF @EsFinal IS NULL
            THROW 50030, N'La orden de servicio especificada no existe.', 1;

        IF @EsFinal = 1
            THROW 50032, N'No se puede asignar técnico a una orden en estado final.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Empleado WHERE IdEmpleado = @IdEmpleadoTecnico AND Activo = 1 AND Puesto = N'Tecnico')
            THROW 50039, N'El empleado seleccionado no existe, está inactivo o no tiene puesto Técnico.', 1;

        EXEC sys.sp_set_session_context @key = N'IdUsuario', @value = @IdUsuario;

        IF @EsResponsable = 1
        BEGIN
            UPDATE dbo.OrdenTecnico
            SET FechaFin = SYSDATETIME()
            WHERE IdOrdenServicio = @IdOrdenServicio
              AND FechaFin IS NULL
              AND EsResponsable = 1
              AND IdEmpleado <> @IdEmpleadoTecnico;
        END

        IF EXISTS (SELECT 1 FROM dbo.OrdenTecnico WHERE IdOrdenServicio = @IdOrdenServicio AND IdEmpleado = @IdEmpleadoTecnico AND FechaFin IS NULL)
        BEGIN
            UPDATE dbo.OrdenTecnico
            SET EsResponsable = @EsResponsable
            WHERE IdOrdenServicio = @IdOrdenServicio
              AND IdEmpleado = @IdEmpleadoTecnico
              AND FechaFin IS NULL;
        END
        ELSE
        BEGIN
            INSERT INTO dbo.OrdenTecnico (IdOrdenServicio, IdEmpleado, FechaAsignacion, FechaFin, EsResponsable)
            VALUES (@IdOrdenServicio, @IdEmpleadoTecnico, SYSDATETIME(), NULL, @EsResponsable);
        END

        COMMIT TRANSACTION;
        SELECT @IdOrdenServicio AS IdOrdenServicio, @IdEmpleadoTecnico AS IdEmpleadoTecnico, @EsResponsable AS EsResponsable;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- Agrega un servicio adicional a una orden activa usando PrecioBase cuando @PrecioUnitario es NULL.
CREATE OR ALTER PROCEDURE dbo.usp_DetalleOrdenServicioAgregar
    @IdOrdenServicio INT,
    @IdServicio INT,
    @DescripcionTrabajo NVARCHAR(600) = NULL,
    @Cantidad INT = 1,
    @PrecioUnitario DECIMAL(12,2) = NULL,
    @Obligatoria BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @Cantidad IS NULL OR @Cantidad <= 0
            THROW 50080, N'La cantidad del servicio debe ser mayor a cero.', 1;

        DECLARE @EsFinal BIT;
        SELECT @EsFinal = eo.EsFinal
        FROM dbo.OrdenServicio o WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
        WHERE o.IdOrdenServicio = @IdOrdenServicio;

        IF @EsFinal IS NULL
            THROW 50030, N'La orden de servicio especificada no existe.', 1;

        IF @EsFinal = 1
            THROW 50032, N'No se pueden agregar servicios a una orden en estado final.', 1;

        DECLARE @NombreServicio NVARCHAR(160), @PrecioBase DECIMAL(12,2);
        SELECT @NombreServicio = Nombre, @PrecioBase = PrecioBase
        FROM dbo.Servicio
        WHERE IdServicio = @IdServicio AND Activo = 1;

        IF @NombreServicio IS NULL
            THROW 50081, N'El servicio seleccionado no existe o está inactivo.', 1;

        DECLARE @PrecioFinal DECIMAL(12,2) = COALESCE(@PrecioUnitario, @PrecioBase);
        IF @PrecioFinal < 0
            THROW 50082, N'El precio unitario del servicio no puede ser negativo.', 1;

        DECLARE @DescFinal NVARCHAR(600) = COALESCE(NULLIF(LTRIM(RTRIM(@DescripcionTrabajo)), N''), @NombreServicio);

        INSERT INTO dbo.DetalleOrdenServicio (
            IdOrdenServicio, IdServicio, DescripcionTrabajo, Cantidad, PrecioUnitario, EstadoActividad, Obligatoria
        )
        VALUES (
            @IdOrdenServicio, @IdServicio, @DescFinal, @Cantidad, @PrecioFinal, N'Pendiente', @Obligatoria
        );

        DECLARE @IdDetalle INT = CAST(SCOPE_IDENTITY() AS INT);

        COMMIT TRANSACTION;
        SELECT @IdDetalle AS IdDetalleOrdenServicio;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- Actualiza el estado de actividad de un servicio dentro de una orden no final.
CREATE OR ALTER PROCEDURE dbo.usp_DetalleOrdenServicioActualizarEstado
    @IdDetalleOrdenServicio INT,
    @EstadoActividad NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        SET @EstadoActividad = LTRIM(RTRIM(@EstadoActividad));
        IF @EstadoActividad NOT IN (N'Pendiente', N'EnProceso', N'Completada', N'Cancelada')
            THROW 50083, N'El estado de actividad especificado no es válido.', 1;

        DECLARE @EsFinal BIT;
        SELECT @EsFinal = eo.EsFinal
        FROM dbo.DetalleOrdenServicio dos WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN dbo.OrdenServicio o ON dos.IdOrdenServicio = o.IdOrdenServicio
        INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
        WHERE dos.IdDetalleOrdenServicio = @IdDetalleOrdenServicio;

        IF @EsFinal IS NULL
            THROW 50084, N'El detalle de servicio especificado no existe.', 1;

        IF @EsFinal = 1
            THROW 50032, N'No se puede modificar el estado de actividades en una orden en estado final.', 1;

        UPDATE dbo.DetalleOrdenServicio
        SET EstadoActividad = @EstadoActividad,
            FechaFinalizacion = CASE WHEN @EstadoActividad = N'Completada' THEN SYSDATETIME() ELSE NULL END
        WHERE IdDetalleOrdenServicio = @IdDetalleOrdenServicio;

        COMMIT TRANSACTION;
        SELECT @IdDetalleOrdenServicio AS IdDetalleOrdenServicio, @EstadoActividad AS EstadoActividad;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- Realiza un ajuste manual de inventario con bloqueo UPDLOCK, HOLDLOCK y validacion de registros activos.
CREATE OR ALTER PROCEDURE dbo.usp_AjustarInventario
    @IdRefaccion INT,
    @CantidadAjuste INT,
    @IdUsuario INT,
    @Motivo NVARCHAR(300)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @CantidadAjuste = 0
            THROW 50040, N'La cantidad de ajuste no puede ser cero.', 1;

        SET @Motivo = NULLIF(LTRIM(RTRIM(@Motivo)), N'');
        IF @Motivo IS NULL
            THROW 50041, N'Debe especificar el motivo del ajuste de inventario.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Refaccion WHERE IdRefaccion = @IdRefaccion AND Activo = 1)
            THROW 50044, N'La refacción no existe o está inactiva.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WHERE IdUsuario = @IdUsuario AND Activo = 1)
            THROW 50045, N'El usuario ejecutor no existe o está inactivo.', 1;

        EXEC sys.sp_set_session_context @key = N'IdUsuario', @value = @IdUsuario;

        DECLARE @ExistenciaActual INT;
        SELECT @ExistenciaActual = Existencia
        FROM dbo.Inventario WITH (UPDLOCK, HOLDLOCK)
        WHERE IdRefaccion = @IdRefaccion;

        IF @ExistenciaActual IS NULL
            THROW 50042, N'La refacción no tiene registro en inventario.', 1;

        IF (@ExistenciaActual + @CantidadAjuste) < 0
            THROW 50043, N'El ajuste dejaría la existencia en número negativo.', 1;

        UPDATE dbo.Inventario
        SET Existencia = Existencia + @CantidadAjuste,
            FechaActualizacion = SYSDATETIME()
        WHERE IdRefaccion = @IdRefaccion;

        INSERT INTO dbo.MovimientoInventario (
            IdRefaccion, IdCompra, IdVentaRefaccion, IdOrdenServicio, IdUsuario, 
            TipoMovimiento, Cantidad, Motivo, FechaMovimiento
        )
        VALUES (
            @IdRefaccion, NULL, NULL, NULL, @IdUsuario, 
            N'Ajuste', @CantidadAjuste, @Motivo, SYSDATETIME()
        );

        COMMIT TRANSACTION;

        SELECT @IdRefaccion AS IdRefaccion, (@ExistenciaActual + @CantidadAjuste) AS NuevaExistencia;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- 5. Procedimientos analiticos y de reportes

-- Reporte de ingresos con rango de fecha inclusivo hasta 23:59:59 del ultimo dia (protegido contra 9999-12-31).
CREATE OR ALTER PROCEDURE dbo.usp_ReporteIngresosPeriodo
    @FechaInicio DATETIME2(0) = '2020-01-01',
    @FechaFin DATETIME2(0) = '2099-12-31',
    @IdMetodoPago INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @InicioDia DATETIME2(0) = CAST(CAST(@FechaInicio AS DATE) AS DATETIME2(0));
    DECLARE @FinFecha DATE = CAST(@FechaFin AS DATE);
    DECLARE @FinLimite DATETIME2(0) = CASE 
        WHEN @FinFecha = '9999-12-31' THEN CAST('9999-12-31 23:59:59' AS DATETIME2(0))
        ELSE CAST(DATEADD(DAY, 1, @FinFecha) AS DATETIME2(0))
    END;

    SELECT 
        p.IdPago,
        p.FechaPago,
        mp.Nombre AS MetodoPago,
        p.Importe,
        p.Referencia,
        CASE 
            WHEN p.IdOrdenServicio IS NOT NULL THEN N'Orden de Servicio: ' + o.Folio
            ELSE N'Venta Mostrador: ' + v.Folio
        END AS Concepto,
        u.NombreUsuario AS CobradoPor
    FROM dbo.Pago p
    INNER JOIN dbo.MetodoPago mp ON p.IdMetodoPago = mp.IdMetodoPago
    LEFT JOIN dbo.Usuario u ON p.IdUsuario = u.IdUsuario
    LEFT JOIN dbo.OrdenServicio o ON p.IdOrdenServicio = o.IdOrdenServicio
    LEFT JOIN dbo.VentaRefaccion v ON p.IdVentaRefaccion = v.IdVentaRefaccion
    WHERE p.Estado = N'Aplicado'
      AND p.FechaPago >= @InicioDia
      AND (
          (@FinFecha = '9999-12-31' AND p.FechaPago <= @FinLimite)
          OR (@FinFecha <> '9999-12-31' AND p.FechaPago < @FinLimite)
      )
      AND (@IdMetodoPago IS NULL OR p.IdMetodoPago = @IdMetodoPago)
    ORDER BY p.FechaPago DESC;
END;
GO

-- Reporte de ordenes por rango inclusivo de fechas con calculo en una sola pasada (sin doble evaluacion de UDFs).
CREATE OR ALTER PROCEDURE dbo.usp_ReporteOrdenesPeriodo
    @FechaInicio DATETIME2(0) = '2020-01-01',
    @FechaFin DATETIME2(0) = '2099-12-31',
    @IdEstadoOrden INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @InicioDia DATETIME2(0) = CAST(CAST(@FechaInicio AS DATE) AS DATETIME2(0));
    DECLARE @FinFecha DATE = CAST(@FechaFin AS DATE);
    DECLARE @FinLimite DATETIME2(0) = CASE 
        WHEN @FinFecha = '9999-12-31' THEN CAST('9999-12-31 23:59:59' AS DATETIME2(0))
        ELSE CAST(DATEADD(DAY, 1, @FinFecha) AS DATETIME2(0))
    END;

    SELECT
        o.IdOrdenServicio,
        o.Folio,
        LTRIM(RTRIM(c.Nombre + N' ' + ISNULL(c.Apellidos, N''))) AS Cliente,
        m.Nombre + N' ' + eq.Modelo AS Dispositivo,
        eo.Nombre AS Estado,
        o.FechaRecepcion,
        o.FechaPrometida,
        CASE 
            WHEN o.IdEstadoOrden = 9 OR eo.Nombre = N'Cancelada' THEN CAST(0.00 AS DECIMAL(12,2))
            ELSE (ISNULL(srv.TotalServicios, CAST(0.00 AS DECIMAL(12,2))) + ISNULL(ref.TotalRefacciones, CAST(0.00 AS DECIMAL(12,2))))
        END AS CostoTotal,
        CASE 
            WHEN o.IdEstadoOrden = 9 OR eo.Nombre = N'Cancelada' THEN CAST(0.00 AS DECIMAL(12,2))
            ELSE (
                (ISNULL(srv.TotalServicios, CAST(0.00 AS DECIMAL(12,2))) + ISNULL(ref.TotalRefacciones, CAST(0.00 AS DECIMAL(12,2))))
                - ISNULL(pg.TotalPagado, CAST(0.00 AS DECIMAL(12,2)))
            )
        END AS SaldoPendiente
    FROM dbo.OrdenServicio o
    INNER JOIN dbo.Cliente c ON o.IdCliente = c.IdCliente
    INNER JOIN dbo.Equipo eq ON o.IdEquipo = eq.IdEquipo
    INNER JOIN dbo.Marca m ON eq.IdMarca = m.IdMarca
    INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
    OUTER APPLY (
        SELECT SUM(dos.Cantidad * dos.PrecioUnitario) AS TotalServicios
        FROM dbo.DetalleOrdenServicio dos
        WHERE dos.IdOrdenServicio = o.IdOrdenServicio
          AND dos.EstadoActividad <> N'Cancelada'
    ) srv
    OUTER APPLY (
        SELECT SUM(orf.Cantidad * orf.PrecioUnitario) AS TotalRefacciones
        FROM dbo.OrdenRefaccion orf
        WHERE orf.IdOrdenServicio = o.IdOrdenServicio
    ) ref
    OUTER APPLY (
        SELECT SUM(p.Importe) AS TotalPagado
        FROM dbo.Pago p
        WHERE p.IdOrdenServicio = o.IdOrdenServicio
          AND p.Estado = N'Aplicado'
    ) pg
    WHERE o.FechaRecepcion >= @InicioDia
      AND (
          (@FinFecha = '9999-12-31' AND o.FechaRecepcion <= @FinLimite)
          OR (@FinFecha <> '9999-12-31' AND o.FechaRecepcion < @FinLimite)
      )
      AND (@IdEstadoOrden IS NULL OR o.IdEstadoOrden = @IdEstadoOrden)
    ORDER BY o.FechaRecepcion DESC, o.IdOrdenServicio DESC;
END;
GO

-- Permisos de procedimientos cuando los roles de 07_Seguridad.sql ya existen
IF DATABASE_PRINCIPAL_ID('Rol_Consulta') IS NOT NULL
BEGIN
    GRANT EXECUTE ON dbo.usp_ValidarLogin TO Rol_Consulta;
    GRANT EXECUTE ON dbo.usp_ObtenerSaltUsuario TO Rol_Consulta;
    DENY EXECUTE ON dbo.usp_UsuarioGuardar TO Rol_Consulta;
    DENY EXECUTE ON dbo.usp_ObtenerAuditoria TO Rol_Consulta;
END
GO

IF DATABASE_PRINCIPAL_ID('Rol_Auditor') IS NOT NULL
BEGIN
    GRANT EXECUTE ON dbo.usp_ValidarLogin TO Rol_Auditor;
    GRANT EXECUTE ON dbo.usp_ObtenerSaltUsuario TO Rol_Auditor;
    GRANT EXECUTE ON dbo.usp_ObtenerAuditoria TO Rol_Auditor;
    GRANT EXECUTE ON dbo.usp_ReporteIngresosPeriodo TO Rol_Auditor;
    GRANT EXECUTE ON dbo.usp_ReporteOrdenesPeriodo TO Rol_Auditor;
    DENY EXECUTE ON dbo.usp_UsuarioGuardar TO Rol_Auditor;
END
GO

IF DATABASE_PRINCIPAL_ID('Rol_Tecnico') IS NOT NULL
BEGIN
    GRANT EXECUTE ON dbo.usp_ValidarLogin TO Rol_Tecnico;
    GRANT EXECUTE ON dbo.usp_ObtenerSaltUsuario TO Rol_Tecnico;
    GRANT EXECUTE ON dbo.usp_OrdenServicioActualizar TO Rol_Tecnico;
    GRANT EXECUTE ON dbo.usp_CambiarEstadoOrden TO Rol_Tecnico;
    GRANT EXECUTE ON dbo.usp_DetalleOrdenServicioAgregar TO Rol_Tecnico;
    GRANT EXECUTE ON dbo.usp_DetalleOrdenServicioActualizarEstado TO Rol_Tecnico;

    DENY EXECUTE ON dbo.usp_RegistrarPago TO Rol_Tecnico;
    DENY EXECUTE ON dbo.usp_AjustarInventario TO Rol_Tecnico;
    DENY EXECUTE ON dbo.usp_UsuarioGuardar TO Rol_Tecnico;
    DENY EXECUTE ON dbo.usp_ObtenerAuditoria TO Rol_Tecnico;
    DENY EXECUTE ON dbo.usp_ReporteIngresosPeriodo TO Rol_Tecnico;
    DENY EXECUTE ON dbo.usp_ReporteOrdenesPeriodo TO Rol_Tecnico;
    DENY EXECUTE ON dbo.usp_ClienteGuardar TO Rol_Tecnico;
    DENY EXECUTE ON dbo.usp_EquipoGuardar TO Rol_Tecnico;
    DENY EXECUTE ON dbo.usp_ServicioGuardar TO Rol_Tecnico;
    DENY EXECUTE ON dbo.usp_RefaccionGuardar TO Rol_Tecnico;
    DENY EXECUTE ON dbo.usp_ProveedorGuardar TO Rol_Tecnico;
    DENY EXECUTE ON dbo.usp_CatalogoBaseGuardar TO Rol_Tecnico;
END
GO

IF DATABASE_PRINCIPAL_ID('Rol_Operador') IS NOT NULL
BEGIN
    GRANT EXECUTE ON dbo.usp_ValidarLogin TO Rol_Operador;
    GRANT EXECUTE ON dbo.usp_ObtenerSaltUsuario TO Rol_Operador;
    GRANT EXECUTE ON dbo.usp_ClienteGuardar TO Rol_Operador;
    GRANT EXECUTE ON dbo.usp_EquipoGuardar TO Rol_Operador;
    GRANT EXECUTE ON dbo.usp_RegistrarOrdenServicio TO Rol_Operador;
    GRANT EXECUTE ON dbo.usp_OrdenServicioActualizar TO Rol_Operador;
    GRANT EXECUTE ON dbo.usp_CambiarEstadoOrden TO Rol_Operador;
    GRANT EXECUTE ON dbo.usp_OrdenTecnicoAsignar TO Rol_Operador;
    GRANT EXECUTE ON dbo.usp_DetalleOrdenServicioAgregar TO Rol_Operador;
    GRANT EXECUTE ON dbo.usp_DetalleOrdenServicioActualizarEstado TO Rol_Operador;
    GRANT EXECUTE ON dbo.usp_RegistrarPago TO Rol_Operador;
    GRANT EXECUTE ON dbo.usp_ReporteIngresosPeriodo TO Rol_Operador;
    GRANT EXECUTE ON dbo.usp_ReporteOrdenesPeriodo TO Rol_Operador;
    DENY EXECUTE ON dbo.usp_UsuarioGuardar TO Rol_Operador;
    DENY EXECUTE ON dbo.usp_ObtenerAuditoria TO Rol_Operador;
END
GO

IF DATABASE_PRINCIPAL_ID('Rol_Recepcionista') IS NOT NULL
BEGIN
    GRANT EXECUTE ON dbo.usp_ValidarLogin TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.usp_ObtenerSaltUsuario TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.usp_ClienteGuardar TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.usp_EquipoGuardar TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.usp_RegistrarOrdenServicio TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.usp_OrdenServicioActualizar TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.usp_CambiarEstadoOrden TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.usp_OrdenTecnicoAsignar TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.usp_DetalleOrdenServicioAgregar TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.usp_DetalleOrdenServicioActualizarEstado TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.usp_RegistrarPago TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.usp_ReporteIngresosPeriodo TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.usp_ReporteOrdenesPeriodo TO Rol_Recepcionista;
    DENY EXECUTE ON dbo.usp_UsuarioGuardar TO Rol_Recepcionista;
    DENY EXECUTE ON dbo.usp_ObtenerAuditoria TO Rol_Recepcionista;
END
GO

IF DATABASE_PRINCIPAL_ID('Rol_Supervisor') IS NOT NULL
BEGIN
    GRANT EXECUTE ON dbo.usp_ValidarLogin TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_ObtenerSaltUsuario TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_ClienteGuardar TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_EquipoGuardar TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_RegistrarOrdenServicio TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_OrdenServicioActualizar TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_CambiarEstadoOrden TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_OrdenTecnicoAsignar TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_DetalleOrdenServicioAgregar TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_DetalleOrdenServicioActualizarEstado TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_RegistrarPago TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_ReporteIngresosPeriodo TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_ReporteOrdenesPeriodo TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_ServicioGuardar TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_RefaccionGuardar TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_ProveedorGuardar TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_AjustarInventario TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_CatalogoBaseGuardar TO Rol_Supervisor;
    DENY EXECUTE ON dbo.usp_UsuarioGuardar TO Rol_Supervisor;
    DENY EXECUTE ON dbo.usp_ObtenerAuditoria TO Rol_Supervisor;
END
GO
