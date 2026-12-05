using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using SistemaServicioTecnico.BLL;
using SistemaServicioTecnico.Entidades;
using SistemaServicioTecnico.Vistas.Estilos;

namespace SistemaServicioTecnico.Vistas.Procesos
{
    public class FrmRecepcionRapida : Form
    {
        private readonly ClienteBLL _clienteBLL = new ClienteBLL();
        private readonly OrdenServicioBLL _ordenBLL = new OrdenServicioBLL();

        private TextBox txtNombre, txtApellidos, txtTelefono, txtCorreo;
        private ComboBox cboTipoEquipo, cboMarca, cboServicio, cboTecnico;
        private TextBox txtModelo, txtSerie, txtPresupuesto, txtFalla;
        private DateTimePicker dtpPrometida;
        private Button btnGuardar, btnCancelar;

        public FrmRecepcionRapida() : this(AutorizacionBLL.ValidarSesionActiva().IdUsuario)
        {
        }

        public FrmRecepcionRapida(int idUsuarioActual)
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista);

            ConstruirUI();
            TemaVisual.Aplicar(this);
            Load += FrmRecepcionRapida_Load;
        }

        private void ConstruirUI()
        {
            Text = "Recepción Rápida (Cliente + Equipo + Orden)";
            ClientSize = new Size(724, 540);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            var grpCli = new GroupBox { Text = "1. Datos del Cliente", Location = new Point(16, 12), Size = new Size(692, 100) };
            txtNombre = Campo(grpCli, "Nombre *", 14, 24, 155, 120);
            txtApellidos = Campo(grpCli, "Apellidos", 180, 24, 165, 150);
            txtTelefono = Campo(grpCli, "Teléfono", 356, 24, 145, 25);
            txtCorreo = Campo(grpCli, "Correo", 512, 24, 165, 254);

            var grpEq = new GroupBox { Text = "2. Datos del Equipo", Location = new Point(16, 120), Size = new Size(692, 100) };
            cboTipoEquipo = Combo(grpEq, "Tipo de Equipo *", 14, 24, 155);
            cboMarca = Combo(grpEq, "Marca *", 180, 24, 155);
            txtModelo = Campo(grpEq, "Modelo *", 346, 24, 175, 130);
            txtSerie = Campo(grpEq, "Núm. Serie", 532, 24, 145, 120);

            var grpOrd = new GroupBox { Text = "3. Orden de Servicio", Location = new Point(16, 228), Size = new Size(692, 244) };
            cboServicio = Combo(grpOrd, "Servicio Inicial", 14, 24, 260);
            txtPresupuesto = Campo(grpOrd, "Presupuesto ($)", 286, 24, 120, 18);
            txtPresupuesto.Text = "0.00";
            grpOrd.Controls.Add(new Label { Text = "Fecha Prometida", Location = new Point(418, 24), AutoSize = true });
            dtpPrometida = new DateTimePicker { Location = new Point(418, 44), Size = new Size(258, 25), Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(2) };
            grpOrd.Controls.Add(dtpPrometida);

            cboTecnico = Combo(grpOrd, "Técnico Responsable (Opcional)", 14, 78, 392);

            grpOrd.Controls.Add(new Label { Text = "Falla Reportada *", Location = new Point(14, 134), AutoSize = true });
            txtFalla = new TextBox { Location = new Point(14, 154), Size = new Size(662, 72), Multiline = true, MaxLength = 1000 };
            grpOrd.Controls.Add(txtFalla);

            btnGuardar = new Button { Name = "btnGuardarRecepcion", Text = "Registrar Recepción Completa", Location = new Point(386, 486), Size = new Size(210, 36) };
            btnCancelar = new Button { Name = "btnCancelarRecepcion", Text = "Cancelar", Location = new Point(606, 486), Size = new Size(102, 36) };
            btnGuardar.Click += BtnGuardar_Click;
            btnCancelar.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[] { grpCli, grpEq, grpOrd, btnGuardar, btnCancelar });
            AcceptButton = btnGuardar;
            CancelButton = btnCancelar;
        }

        private static TextBox Campo(Control padre, string etiqueta, int x, int y, int ancho, int maxLength)
        {
            padre.Controls.Add(new Label { Text = etiqueta, Location = new Point(x, y), AutoSize = true });
            var tb = new TextBox { Location = new Point(x, y + 20), Size = new Size(ancho, 25), MaxLength = maxLength };
            padre.Controls.Add(tb);
            return tb;
        }

        private static ComboBox Combo(Control padre, string etiqueta, int x, int y, int ancho)
        {
            padre.Controls.Add(new Label { Text = etiqueta, Location = new Point(x, y), AutoSize = true });
            var cb = new ComboBox { Location = new Point(x, y + 20), Size = new Size(ancho, 25), DropDownStyle = ComboBoxStyle.DropDownList };
            padre.Controls.Add(cb);
            return cb;
        }

        private void FrmRecepcionRapida_Load(object sender, EventArgs e)
        {
            if (!UiHelpers.ValidarAccesoFormulario(
                this,
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista))
            {
                return;
            }

            try
            {
                cboTipoEquipo.DataSource = _clienteBLL.ObtenerTiposEquipo();
                cboTipoEquipo.DisplayMember = "Nombre";
                cboTipoEquipo.ValueMember = "IdTipoEquipo";

                cboMarca.DataSource = _clienteBLL.ObtenerMarcas();
                cboMarca.DisplayMember = "Nombre";
                cboMarca.ValueMember = "IdMarca";

                DataTable dtTecnicos = _ordenBLL.ObtenerTecnicosActivos();
                DataRow sinTec = dtTecnicos.NewRow();
                sinTec["IdEmpleado"] = 0;
                sinTec["Tecnico"] = "(Sin asignar)";
                dtTecnicos.Rows.InsertAt(sinTec, 0);
                cboTecnico.DataSource = dtTecnicos;
                cboTecnico.DisplayMember = "Tecnico";
                cboTecnico.ValueMember = "IdEmpleado";
                cboTecnico.SelectedIndex = 0;

                cboServicio.SelectedIndexChanged += (s, ev) => ActualizarPresupuestoDesdeServicio();
                cboServicio.DataSource = _ordenBLL.ObtenerServiciosRapidos();
                cboServicio.DisplayMember = "Nombre";
                cboServicio.ValueMember = "IdServicio";
                ActualizarPresupuestoDesdeServicio();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar catálogos de recepción rápida: " + ex.Message, "Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ActualizarPresupuestoDesdeServicio()
        {
            var drv = cboServicio.SelectedItem as DataRowView;
            if (drv != null && drv.Row["PrecioBase"] != DBNull.Value)
            {
                txtPresupuesto.Text = UiHelpers.FormatearDecimalInvariante(Convert.ToDecimal(drv.Row["PrecioBase"]));
            }
        }

        private void BtnGuardar_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnGuardar, () =>
            {
                if (string.IsNullOrWhiteSpace(txtNombre.Text) || string.IsNullOrWhiteSpace(txtModelo.Text) || string.IsNullOrWhiteSpace(txtFalla.Text))
                {
                    MessageBox.Show("Nombre del cliente, modelo del equipo y falla reportada son obligatorios.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (cboTipoEquipo.SelectedValue == null || cboTipoEquipo.SelectedValue is DataRowView ||
                    cboMarca.SelectedValue == null || cboMarca.SelectedValue is DataRowView)
                {
                    MessageBox.Show("Debe seleccionar un tipo de equipo y una marca válidos.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                decimal presupuesto;
                if (!UiHelpers.IntentarParsearDecimal(txtPresupuesto.Text, out presupuesto) || presupuesto < 0)
                {
                    MessageBox.Show("Ingrese un presupuesto numérico válido mayor o igual a cero (use punto decimal).", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPresupuesto.Focus();
                    return;
                }

                try
                {
                    int idTipo = Convert.ToInt32(cboTipoEquipo.SelectedValue);
                    int idMarca = Convert.ToInt32(cboMarca.SelectedValue);
                    int? idServicio = (cboServicio.SelectedValue != null && !(cboServicio.SelectedValue is DataRowView) && Convert.ToInt32(cboServicio.SelectedValue) > 0)
                        ? (int?)Convert.ToInt32(cboServicio.SelectedValue)
                        : null;
                    int? idTecnico = (cboTecnico.SelectedValue != null && !(cboTecnico.SelectedValue is DataRowView) && Convert.ToInt32(cboTecnico.SelectedValue) > 0)
                        ? (int?)Convert.ToInt32(cboTecnico.SelectedValue)
                        : null;

                    var cliente = new Cliente
                    {
                        Nombre = txtNombre.Text,
                        Apellidos = txtApellidos.Text,
                        Telefono = txtTelefono.Text,
                        Correo = txtCorreo.Text,
                        Direccion = null,
                        Activo = true
                    };

                    var equipo = new Equipo
                    {
                        IdTipoEquipo = idTipo,
                        IdMarca = idMarca,
                        Modelo = txtModelo.Text,
                        NumeroSerie = txtSerie.Text,
                        Caracteristicas = null,
                        Activo = true
                    };

                    var orden = new OrdenServicio
                    {
                        FallaReportada = txtFalla.Text,
                        Observaciones = null,
                        Presupuesto = presupuesto,
                        FechaPrometida = dtpPrometida.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59)
                    };

                    ResultadoRecepcionRapida res = _ordenBLL.RegistrarRecepcionRapida(cliente, equipo, orden, idTecnico, idServicio);

                    MessageBox.Show(
                        "Recepción completa registrada con folio: " + res.FolioGenerado,
                        "Éxito",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    DialogResult = DialogResult.OK;
                    Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al registrar recepción: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }
    }
}
