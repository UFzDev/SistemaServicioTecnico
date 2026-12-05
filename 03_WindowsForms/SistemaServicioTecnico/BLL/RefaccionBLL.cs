using System;
using System.Collections.Generic;
using System.Data;
using SistemaServicioTecnico.DAL;
using SistemaServicioTecnico.Entidades;

namespace SistemaServicioTecnico.BLL
{
    public class RefaccionBLL
    {
        private readonly RefaccionDAL _refaccionDAL = new RefaccionDAL();

        public DataTable ObtenerCategorias()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _refaccionDAL.ObtenerCategorias();
        }

        public DataTable ObtenerRefacciones()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _refaccionDAL.ObtenerRefacciones();
        }

        public List<RefaccionConStock> ObtenerRefaccionesLista()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _refaccionDAL.ObtenerRefaccionesLista();
        }

        public int GuardarRefaccion(Refaccion refaccion, int stockInicial = 0)
        {
            if (refaccion == null)
                throw new ArgumentNullException(nameof(refaccion));

            return GuardarRefaccion(
                refaccion.IdRefaccion,
                refaccion.IdCategoriaRefaccion,
                refaccion.SKU,
                refaccion.Nombre,
                refaccion.Descripcion,
                refaccion.CostoReferencia,
                refaccion.PrecioVenta,
                refaccion.StockMinimo,
                stockInicial,
                refaccion.Activo);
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
            bool activo)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor);

            ValidacionesBLL.ValidarIdNoNegativo(idRefaccion, nameof(idRefaccion));
            ValidacionesBLL.ValidarIdPositivo(idCategoria, "Debe seleccionar una categoría válida.");

            string skuLimpio = ValidacionesBLL.ValidarTextoObligatorio(sku, 60, "SKU");
            string nombreLimpio = ValidacionesBLL.ValidarTextoObligatorio(nombre, 160, "Nombre de la refacción");
            string descripcionLimpia = ValidacionesBLL.NormalizarTextoOpcional(descripcion, 500, "Descripción");

            if (costo < 0 || precioVenta < 0)
                throw new ArgumentException("Los precios y costos no pueden ser negativos.");

            if (stockMinimo < 0 || stockInicial < 0)
                throw new ArgumentException("El stock inicial y el stock mínimo no pueden ser negativos.");

            if (idRefaccion > 0 && !activo && _refaccionDAL.RefaccionTieneOrdenesActivas(idRefaccion))
                throw new InvalidOperationException("No se puede desactivar la refacción porque está asociada a órdenes de servicio activas.");

            return _refaccionDAL.GuardarRefaccion(
                idRefaccion,
                idCategoria,
                skuLimpio,
                nombreLimpio,
                descripcionLimpia,
                costo,
                precioVenta,
                stockMinimo,
                idRefaccion == 0 ? stockInicial : 0,
                activo,
                sesion.IdUsuario);
        }
    }
}
