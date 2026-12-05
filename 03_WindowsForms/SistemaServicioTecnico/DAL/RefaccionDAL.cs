using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using SistemaServicioTecnico.Entidades;

namespace SistemaServicioTecnico.DAL
{
    public class RefaccionDAL
    {
        public DataTable ObtenerCategorias()
        {
            return ConexionBD.EjecutarConsultaTabla(
                "SELECT IdCategoriaRefaccion, Nombre FROM dbo.CategoriaRefaccion WHERE Activo = 1 ORDER BY IdCategoriaRefaccion;");
        }

        public DataTable ObtenerRefacciones()
        {
            const string sql = @"
                SELECT 
                    r.IdRefaccion, 
                    r.SKU, 
                    c.Nombre AS Categoria, 
                    r.IdCategoriaRefaccion, 
                    r.Nombre, 
                    r.CostoReferencia AS Costo, 
                    r.PrecioVenta, 
                    ISNULL(i.Existencia, 0) AS Existencia, 
                    r.StockMinimo, 
                    ISNULL(r.Descripcion, N'') AS Descripcion, 
                    r.Activo 
                FROM dbo.Refaccion r 
                INNER JOIN dbo.CategoriaRefaccion c ON r.IdCategoriaRefaccion = c.IdCategoriaRefaccion 
                LEFT JOIN dbo.Inventario i ON r.IdRefaccion = i.IdRefaccion 
                ORDER BY r.IdRefaccion;";

            return ConexionBD.EjecutarConsultaTabla(sql);
        }

        public List<RefaccionConStock> ObtenerRefaccionesLista()
        {
            var lista = new List<RefaccionConStock>();
            const string sql = @"
                SELECT 
                    r.IdRefaccion, 
                    r.IdCategoriaRefaccion,
                    c.Nombre AS Categoria,
                    r.SKU, 
                    r.Nombre, 
                    ISNULL(r.Descripcion, N'') AS Descripcion, 
                    r.CostoReferencia, 
                    r.PrecioVenta, 
                    r.StockMinimo, 
                    ISNULL(i.Existencia, 0) AS Existencia, 
                    r.Activo 
                FROM dbo.Refaccion r 
                INNER JOIN dbo.CategoriaRefaccion c ON r.IdCategoriaRefaccion = c.IdCategoriaRefaccion 
                LEFT JOIN dbo.Inventario i ON r.IdRefaccion = i.IdRefaccion 
                ORDER BY r.IdRefaccion;";

            using (SqlConnection con = ConexionBD.CrearConexion())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;
                con.Open();
                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        lista.Add(new RefaccionConStock
                        {
                            IdRefaccion = ConexionBD.ObtenerEntero(dr, "IdRefaccion", "ObtenerRefaccionesLista"),
                            IdCategoriaRefaccion = ConexionBD.ObtenerEntero(dr, "IdCategoriaRefaccion", "ObtenerRefaccionesLista"),
                            Categoria = ConexionBD.ObtenerCadena(dr, "Categoria", true, "ObtenerRefaccionesLista"),
                            SKU = ConexionBD.ObtenerCadena(dr, "SKU", true, "ObtenerRefaccionesLista"),
                            Nombre = ConexionBD.ObtenerCadena(dr, "Nombre", true, "ObtenerRefaccionesLista"),
                            Descripcion = ConexionBD.ObtenerCadena(dr, "Descripcion", false, "ObtenerRefaccionesLista"),
                            CostoReferencia = ConexionBD.ObtenerDecimal(dr, "CostoReferencia", "ObtenerRefaccionesLista"),
                            PrecioVenta = ConexionBD.ObtenerDecimal(dr, "PrecioVenta", "ObtenerRefaccionesLista"),
                            StockMinimo = ConexionBD.ObtenerEntero(dr, "StockMinimo", "ObtenerRefaccionesLista"),
                            Existencia = ConexionBD.ObtenerEntero(dr, "Existencia", "ObtenerRefaccionesLista"),
                            Activo = Convert.ToBoolean(dr["Activo"])
                        });
                    }
                }
            }

            return lista;
        }

        public decimal ObtenerPrecioVenta(int idRefaccion)
        {
            const string sql = "SELECT PrecioVenta FROM dbo.Refaccion WHERE IdRefaccion = @IdRefaccion;";
            using (SqlConnection con = ConexionBD.CrearConexion())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;
                ConexionBD.AgregarParametro(cmd, "@IdRefaccion", SqlDbType.Int, idRefaccion);
                con.Open();
                object res = cmd.ExecuteScalar();
                if (res == null || res == DBNull.Value)
                    throw new InvalidOperationException("No se encontró la refacción seleccionada.");
                return Convert.ToDecimal(res);
            }
        }

        public bool RefaccionTieneOrdenesActivas(int idRefaccion)
        {
            const string sql = @"
                SELECT CASE WHEN EXISTS (
                    SELECT 1 FROM dbo.OrdenRefaccion orf
                    INNER JOIN dbo.OrdenServicio o ON orf.IdOrdenServicio = o.IdOrdenServicio
                    INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
                    WHERE orf.IdRefaccion = @IdRefaccion AND eo.EsFinal = 0
                ) THEN 1 ELSE 0 END;";

            using (SqlConnection con = ConexionBD.CrearConexion())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;
                ConexionBD.AgregarParametro(cmd, "@IdRefaccion", SqlDbType.Int, idRefaccion);
                con.Open();
                return ConexionBD.ObtenerEnteroEscalar(cmd, "RefaccionTieneOrdenesActivas") == 1;
            }
        }

        public int GuardarRefaccion(Refaccion refaccion, int stockInicial, int idUsuario)
        {
            if (refaccion == null)
                throw new ArgumentNullException(nameof(refaccion));
            if (refaccion.IdRefaccion < 0)
                throw new ArgumentException("El IdRefaccion no puede ser negativo.", nameof(refaccion));
            if (refaccion.IdRefaccion == 0 && stockInicial < 0)
                throw new ArgumentException("El stock inicial no puede ser negativo.", nameof(stockInicial));

            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuario))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_RefaccionGuardar", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@IdRefaccion", SqlDbType.Int, refaccion.IdRefaccion);
                ConexionBD.AgregarParametro(cmd, "@IdCategoriaRefaccion", SqlDbType.Int, refaccion.IdCategoriaRefaccion);
                ConexionBD.AgregarParametro(cmd, "@SKU", SqlDbType.NVarChar, refaccion.SKU?.Trim(), 60);
                ConexionBD.AgregarParametro(cmd, "@Nombre", SqlDbType.NVarChar, refaccion.Nombre?.Trim(), 160);
                ConexionBD.AgregarParametro(cmd, "@Descripcion", SqlDbType.NVarChar, ConexionBD.ValorONull(refaccion.Descripcion), 500);
                ConexionBD.AgregarParametro(cmd, "@CostoReferencia", SqlDbType.Decimal, refaccion.CostoReferencia, precision: 12, scale: 2);
                ConexionBD.AgregarParametro(cmd, "@PrecioVenta", SqlDbType.Decimal, refaccion.PrecioVenta, precision: 12, scale: 2);
                ConexionBD.AgregarParametro(cmd, "@StockMinimo", SqlDbType.Int, refaccion.StockMinimo);
                ConexionBD.AgregarParametro(cmd, "@StockInicial", SqlDbType.Int, refaccion.IdRefaccion == 0 ? stockInicial : 0);
                ConexionBD.AgregarParametro(cmd, "@Activo", SqlDbType.Bit, refaccion.Activo);
                ConexionBD.AgregarParametro(cmd, "@IdUsuario", SqlDbType.Int, idUsuario);

                return ConexionBD.ObtenerEnteroEscalar(cmd, "usp_RefaccionGuardar");
            }
        }

        public int GuardarRefaccion(
            int idRefaccion,
            int idCategoria,
            string sku,
            string nombre,
            string descripcion,
            decimal costo,
            decimal precioVenta,
            int stockMinimo,
            int stockInicial,
            bool activo,
            int idUsuario)
        {
            var refaccion = new Refaccion
            {
                IdRefaccion = idRefaccion,
                IdCategoriaRefaccion = idCategoria,
                SKU = sku,
                Nombre = nombre,
                Descripcion = descripcion,
                CostoReferencia = costo,
                PrecioVenta = precioVenta,
                StockMinimo = stockMinimo,
                Activo = activo
            };

            return GuardarRefaccion(refaccion, stockInicial, idUsuario);
        }
    }
}
