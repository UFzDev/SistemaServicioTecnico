using System;

namespace SistemaServicioTecnico.Entidades
{
    public class Empleado
    {
        public int IdEmpleado { get; set; }
        public string Nombre { get; set; }
        public string Apellidos { get; set; }
        public string Puesto { get; set; }
        public string Telefono { get; set; }
        public string Correo { get; set; }
        public DateTime FechaIngreso { get; set; }
        public bool Activo { get; set; }
    }

    public class Rol
    {
        public int IdRol { get; set; }
        public string Nombre { get; set; }
        public string Descripcion { get; set; }
        public bool Activo { get; set; }
    }

    public class Usuario
    {
        public int IdUsuario { get; set; }
        public int IdEmpleado { get; set; }
        public string NombreUsuario { get; set; }
        public byte[] HashContrasena { get; set; }
        public byte[] SaltContrasena { get; set; }
        public DateTime FechaAlta { get; set; }
        public DateTime? UltimoAcceso { get; set; }
        public bool Activo { get; set; }
    }

    public class UsuarioRol
    {
        public int IdUsuarioRol { get; set; }
        public int IdUsuario { get; set; }
        public int IdRol { get; set; }
        public DateTime FechaAsignacion { get; set; }
    }

    public class OrdenTecnico
    {
        public int IdOrdenTecnico { get; set; }
        public int IdOrdenServicio { get; set; }
        public int IdEmpleado { get; set; }
        public DateTime FechaAsignacion { get; set; }
        public DateTime? FechaFin { get; set; }
        public bool EsResponsable { get; set; }
    }

    public class DetalleOrdenServicio
    {
        public int IdDetalleOrdenServicio { get; set; }
        public int IdOrdenServicio { get; set; }
        public int IdServicio { get; set; }
        public string DescripcionTrabajo { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public string EstadoActividad { get; set; }
        public bool Obligatoria { get; set; }
        public DateTime? FechaFinalizacion { get; set; }
    }

    public class OrdenRefaccion
    {
        public int IdOrdenRefaccion { get; set; }
        public int IdOrdenServicio { get; set; }
        public int IdRefaccion { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public DateTime FechaConsumo { get; set; }
    }

    public class Pago
    {
        public int IdPago { get; set; }
        public int? IdOrdenServicio { get; set; }
        public int? IdVentaRefaccion { get; set; }
        public int IdMetodoPago { get; set; }
        public int? IdUsuario { get; set; }
        public decimal Importe { get; set; }
        public DateTime FechaPago { get; set; }
        public string Referencia { get; set; }
        public string Estado { get; set; }
    }

    public class VentaRefaccion
    {
        public int IdVentaRefaccion { get; set; }
        public string Folio { get; set; }
        public int IdCliente { get; set; }
        public int? IdUsuario { get; set; }
        public DateTime FechaVenta { get; set; }
        public string Estado { get; set; }
        public string Observaciones { get; set; }
    }

    public class DetalleVenta
    {
        public int IdDetalleVenta { get; set; }
        public int IdVentaRefaccion { get; set; }
        public int IdRefaccion { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
    }

    public class Compra
    {
        public int IdCompra { get; set; }
        public string Folio { get; set; }
        public int IdProveedor { get; set; }
        public int? IdUsuario { get; set; }
        public DateTime FechaCompra { get; set; }
        public string Estado { get; set; }
        public string Observaciones { get; set; }
    }

    public class DetalleCompra
    {
        public int IdDetalleCompra { get; set; }
        public int IdCompra { get; set; }
        public int IdRefaccion { get; set; }
        public int Cantidad { get; set; }
        public decimal CostoUnitario { get; set; }
    }

    public class InventarioRefaccion
    {
        public int IdInventario { get; set; }
        public int IdRefaccion { get; set; }
        public int Existencia { get; set; }
        public DateTime FechaActualizacion { get; set; }
    }

    public class MovimientoInventario
    {
        public long IdMovimientoInventario { get; set; }
        public int IdRefaccion { get; set; }
        public int? IdCompra { get; set; }
        public int? IdVentaRefaccion { get; set; }
        public int? IdOrdenServicio { get; set; }
        public int? IdUsuario { get; set; }
        public string TipoMovimiento { get; set; }
        public int Cantidad { get; set; }
        public string Motivo { get; set; }
        public DateTime FechaMovimiento { get; set; }
    }

    public class RefaccionConStock
    {
        public int IdRefaccion { get; set; }
        public int IdCategoriaRefaccion { get; set; }
        public string Categoria { get; set; }
        public string SKU { get; set; }
        public string Nombre { get; set; }
        public string Descripcion { get; set; }
        public decimal CostoReferencia { get; set; }
        public decimal PrecioVenta { get; set; }
        public int StockMinimo { get; set; }
        public int Existencia { get; set; }
        public bool Activo { get; set; }
    }

    public class ResultadoOperacionFolio
    {
        public int IdGenerado { get; set; }
        public string FolioGenerado { get; set; }
    }

    public class ResultadoRecepcionRapida
    {
        public int IdCliente { get; set; }
        public int IdEquipo { get; set; }
        public int IdOrdenServicio { get; set; }
        public string FolioGenerado { get; set; }
    }
}
