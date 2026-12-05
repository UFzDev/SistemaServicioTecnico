using System;
using System.Data;
using System.Windows.Forms;
using SistemaServicioTecnico.BLL;
using SistemaServicioTecnico.Vistas.Estilos;

namespace SistemaServicioTecnico.Vistas.Reportes
{
    public partial class FrmReportes : Form
    {
        private readonly ReporteAuditoriaBLL _bll = new ReporteAuditoriaBLL();
        private readonly VentaBLL _ventaBLL = new VentaBLL();
        private readonly OrdenServicioBLL _ordenBLL = new OrdenServicioBLL();

        public FrmReportes()
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolAuditor);

            InitializeComponent();
            TemaVisual.Aplicar(this);
            UiHelpers.ConfigurarGridSoloLectura(dgvReporte);
        }

        private void FrmReportes_Load(object sender, EventArgs e)
        {
            if (!UiHelpers.ValidarAccesoFormulario(
                this,
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolAuditor))
            {
                return;
            }

            try
            {
                cboReporte.Items.AddRange(new object[] {
                    "1. Ingresos Mensuales (Taller vs Mostrador)",
                    "2. Ingresos Detallados por Período",
                    "3. Top Servicios Más Solicitados",
                    "4. Rendimiento de Técnicos",
                    "5. Semáforo de Stock e Inventario",
                    "6. Expediente Histórico de Clientes",
                    "7. Órdenes y Saldos por Período"
                });

                DataTable dtMetodos = _ventaBLL.ObtenerMetodosPago();
                DataRow todosMetodos = dtMetodos.NewRow();
                todosMetodos["IdMetodoPago"] = 0;
                todosMetodos["Nombre"] = "Todos los Métodos";
                dtMetodos.Rows.InsertAt(todosMetodos, 0);
                cboMetodoFiltro.DataSource = dtMetodos;
                cboMetodoFiltro.DisplayMember = "Nombre";
                cboMetodoFiltro.ValueMember = "IdMetodoPago";
                cboMetodoFiltro.SelectedIndex = 0;

                DataTable dtEstados = _ordenBLL.ObtenerEstadosOrden(soloNoFinales: false);
                DataRow todosEstados = dtEstados.NewRow();
                todosEstados["IdEstadoOrden"] = 0;
                todosEstados["Nombre"] = "Todos los Estados";
                todosEstados["EsFinal"] = false;
                dtEstados.Rows.InsertAt(todosEstados, 0);
                cboEstadoFiltro.DataSource = dtEstados;
                cboEstadoFiltro.DisplayMember = "Nombre";
                cboEstadoFiltro.ValueMember = "IdEstadoOrden";
                cboEstadoFiltro.SelectedIndex = 0;

                dtpFechaInicio.Value = new DateTime(DateTime.Now.Year, 1, 1);
                dtpFechaFin.Value = DateTime.Now;
                cboReporte.SelectedIndex = 0;
                Generar();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al inicializar reportes: " + ex.Message, "Reportes", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void cboReporte_SelectedIndexChanged(object sender, EventArgs e)
        {
            bool usaFechas = (cboReporte.SelectedIndex == 1 || cboReporte.SelectedIndex == 6);
            dtpFechaInicio.Enabled = usaFechas;
            dtpFechaFin.Enabled = usaFechas;
            cboMetodoFiltro.Enabled = (cboReporte.SelectedIndex == 1);
            cboEstadoFiltro.Enabled = (cboReporte.SelectedIndex == 6);
        }

        private void btnGenerar_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnGenerar, Generar);
        }

        private void Generar()
        {
            try
            {
                DataTable dt;
                switch (cboReporte.SelectedIndex)
                {
                    case 0:
                        dt = _bll.ObtenerReporteIngresosMensuales();
                        break;
                    case 1:
                        int? idMetodo = (cboMetodoFiltro.SelectedValue != null && !(cboMetodoFiltro.SelectedValue is DataRowView) && Convert.ToInt32(cboMetodoFiltro.SelectedValue) > 0)
                            ? (int?)Convert.ToInt32(cboMetodoFiltro.SelectedValue)
                            : null;
                        dt = _bll.ObtenerReporteIngresosPeriodo(dtpFechaInicio.Value, dtpFechaFin.Value, idMetodo);
                        break;
                    case 2:
                        dt = _bll.ObtenerTopServicios();
                        break;
                    case 3:
                        dt = _bll.ObtenerRendimientoTecnicos();
                        break;
                    case 4:
                        dt = _bll.ObtenerStockAlerta();
                        break;
                    case 5:
                        dt = _bll.ObtenerExpedienteClientes();
                        break;
                    default:
                        int? idEstado = (cboEstadoFiltro.SelectedValue != null && !(cboEstadoFiltro.SelectedValue is DataRowView) && Convert.ToInt32(cboEstadoFiltro.SelectedValue) > 0)
                            ? (int?)Convert.ToInt32(cboEstadoFiltro.SelectedValue)
                            : null;
                        dt = _bll.ObtenerReporteOrdenesPeriodo(dtpFechaInicio.Value, dtpFechaFin.Value, idEstado);
                        break;
                }

                dgvReporte.DataSource = dt;
                FormatearMonedas(dt);
                UiHelpers.FormatearColumnasFecha(dgvReporte, "dd/MM/yyyy", "FechaPago", "FechaRecepcion", "FechaPrometida", "FechaEntrega", "Recepcion", "Entrega", "UltimaVisita");
                lblResumen.Text = string.Format("Registros encontrados: {0}", dt.Rows.Count);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al generar reporte: " + ex.Message, "Reportes", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FormatearMonedas(DataTable dt)
        {
            string[] colsMoneda = {
                "IngresosServiciosTaller", "IngresosVentasMostrador", "IngresoTotal",
                "Importe", "PrecioBase", "TotalRecaudado", "MontoTotalPresupuestado",
                "CostoReferencia", "PrecioVenta", "ValorInventario", "TotalPagadoHistorico",
                "CostoTotal", "SaldoPendiente", "TotalCalculado", "TotalPagado"
            };

            foreach (string col in colsMoneda)
            {
                if (dt.Columns.Contains(col) && dgvReporte.Columns[col] != null)
                {
                    dgvReporte.Columns[col].DefaultCellStyle.Format = "C2";
                }
            }
        }
    }
}
