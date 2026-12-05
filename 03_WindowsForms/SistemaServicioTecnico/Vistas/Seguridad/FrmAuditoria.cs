using System;
using System.Data;
using System.Windows.Forms;
using SistemaServicioTecnico.BLL;
using SistemaServicioTecnico.Vistas.Estilos;

namespace SistemaServicioTecnico.Vistas.Seguridad
{
    public partial class FrmAuditoria : Form
    {
        private readonly ReporteAuditoriaBLL _bll = new ReporteAuditoriaBLL();
        private DataTable _dtAuditoria;
        private bool _cargando = false;

        public FrmAuditoria()
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolAuditor);

            InitializeComponent();
            TemaVisual.Aplicar(this);
            UiHelpers.ConfigurarGridSoloLectura(dgvAuditoria);
            UiHelpers.AplicarMaxLengths(Tuple.Create(txtBuscar, 100));
        }

        private void FrmAuditoria_Load(object sender, EventArgs e)
        {
            if (!UiHelpers.ValidarAccesoFormulario(
                this,
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolAuditor))
            {
                return;
            }

            _cargando = true;
            try
            {
                cboTabla.Items.AddRange(new object[]
                {
                    "Todas",
                    "Refaccion",
                    "Usuario",
                    "Pago",
                    "Compra",
                    "VentaRefaccion",
                    "OrdenServicio",
                    "Rol",
                    "UsuarioRol",
                    "Configuracion",
                    "MovimientoInventario"
                });
                cboTabla.SelectedIndex = 0;

                cboOperacion.Items.AddRange(new object[] { "Todas", "INSERT", "UPDATE", "DELETE" });
                cboOperacion.SelectedIndex = 0;
            }
            finally
            {
                _cargando = false;
            }

            CargarAuditoria();
        }

        private void CargarAuditoria()
        {
            try
            {
                _dtAuditoria = _bll.ObtenerAuditoria();
                dgvAuditoria.DataSource = _dtAuditoria;
                if (dgvAuditoria.Columns["ID"] != null) dgvAuditoria.Columns["ID"].FillWeight = 30;
                if (dgvAuditoria.Columns["Registro"] != null) dgvAuditoria.Columns["Registro"].FillWeight = 40;
                if (dgvAuditoria.Columns["Operacion"] != null) dgvAuditoria.Columns["Operacion"].FillWeight = 50;
                UiHelpers.FormatearColumnasFecha(dgvAuditoria, "dd/MM/yyyy HH:mm", "Fecha");
                Filtros_Changed(null, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar auditoría: " + ex.Message, "Auditoría", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Filtros_Changed(object sender, EventArgs e)
        {
            if (_cargando || _dtAuditoria == null) return;

            string tabla = cboTabla.SelectedItem != null ? cboTabla.SelectedItem.ToString() : "Todas";
            string op = cboOperacion.SelectedItem != null ? cboOperacion.SelectedItem.ToString() : "Todas";
            string texto = UiHelpers.EscaparLikeRowFilter(txtBuscar.Text.Trim());

            string filtro = "";
            if (tabla != "Todas")
            {
                filtro = string.Format("Tabla = '{0}'", UiHelpers.EscaparIgualRowFilter(tabla));
            }
            if (op != "Todas")
            {
                if (!string.IsNullOrEmpty(filtro)) filtro += " AND ";
                filtro += string.Format("Operacion = '{0}'", UiHelpers.EscaparIgualRowFilter(op));
            }
            if (!string.IsNullOrEmpty(texto))
            {
                if (!string.IsNullOrEmpty(filtro)) filtro += " AND ";
                filtro += string.Format("(ValorAnterior LIKE '%{0}%' OR ValorNuevo LIKE '%{0}%' OR Usuario LIKE '%{0}%')", texto);
            }

            _dtAuditoria.DefaultView.RowFilter = filtro;
        }

        private void btnRefrescar_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnRefrescar, CargarAuditoria);
        }
    }
}
