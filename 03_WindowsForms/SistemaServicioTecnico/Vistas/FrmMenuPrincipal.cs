using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using SistemaServicioTecnico.BLL;
using SistemaServicioTecnico.Entidades;
using SistemaServicioTecnico.Vistas.Catalogos;
using SistemaServicioTecnico.Vistas.Procesos;
using SistemaServicioTecnico.Vistas.Reportes;
using SistemaServicioTecnico.Vistas.Seguridad;

namespace SistemaServicioTecnico.Vistas
{
    public partial class FrmMenuPrincipal : Form
    {
        private readonly SeguridadBLL _seguridadBLL = new SeguridadBLL();
        private readonly UsuarioSesion _usuarioSesion;
        private DashboardInicio _dashboardInicio;
        private Form _formularioActivo = null;
        private Button _botonSeleccionado = null;
        private bool _confirmadoCierre = false;

        public bool CerroSesion { get; private set; }

        public FrmMenuPrincipal() : this(SesionActual.Actual)
        {
        }

        public FrmMenuPrincipal(UsuarioSesion usuarioSesion)
        {
            _usuarioSesion = usuarioSesion ?? SesionActual.Actual;
            if (_usuarioSesion == null || _usuarioSesion.IdUsuario <= 0 || string.IsNullOrWhiteSpace(_usuarioSesion.Rol))
            {
                throw new InvalidOperationException("No hay una sesión de usuario activa. Inicie sesión para continuar.");
            }

            AutorizacionBLL.ValidarSesionActiva();

            InitializeComponent();
            PrepararInterfaz();
            ConfigurarSesion();
            CrearMenuDesplegable();
            CargarResumenDashboard();
            SeleccionarBoton(btnDashboard);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_confirmadoCierre && e.CloseReason == CloseReason.UserClosing)
            {
                DialogResult respuesta = MessageBox.Show(
                    "¿Está seguro de que desea salir de la aplicación?",
                    "Confirmar Salida",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (respuesta != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }

                _seguridadBLL.CerrarSesion();
            }

            base.OnFormClosing(e);
        }

        private void CrearMenuDesplegable()
        {
            var menu = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                WrapContents = false,
                FlowDirection = FlowDirection.TopDown,
                BackColor = pnlSidebar.BackColor,
                Padding = new Padding(8)
            };
            pnlSidebar.Controls.Add(menu);
            AgregarGrupo(menu, "Taller", new[] { btnOrdenes, btnClientes, btnAjustes, btnHistorial }, true);
            AgregarGrupo(menu, "Catálogos e inventario", new[] { btnServicios, btnRefacciones, btnCatalogos }, false);
            AgregarGrupo(menu, "Operaciones", new[] { btnVentas, btnCompras, btnReportes }, false);
            AgregarGrupo(menu, "Administración", new[] { btnAuditoria, btnUsuarios }, false);
            pnlLogo.BringToFront();
            btnCerrarSesion.BringToFront();
            btnDashboard.BringToFront();
            menu.BringToFront();
        }

        private HashSet<Button> ObtenerBotonesPermitidos()
        {
            if (AutorizacionBLL.EsRol(AutorizacionBLL.RolAdministrador))
            {
                return new HashSet<Button>
                {
                    btnDashboard, btnOrdenes, btnClientes, btnAjustes, btnHistorial,
                    btnServicios, btnRefacciones, btnCatalogos,
                    btnVentas, btnCompras, btnReportes,
                    btnAuditoria, btnUsuarios
                };
            }

            if (AutorizacionBLL.EsRol(AutorizacionBLL.RolSupervisor))
            {
                return new HashSet<Button>
                {
                    btnDashboard, btnOrdenes, btnClientes, btnAjustes, btnHistorial,
                    btnServicios, btnRefacciones, btnCatalogos,
                    btnVentas, btnCompras, btnReportes
                };
            }

            if (AutorizacionBLL.EsRol(AutorizacionBLL.RolRecepcionista))
            {
                return new HashSet<Button>
                {
                    btnDashboard, btnOrdenes, btnClientes, btnAjustes, btnHistorial,
                    btnServicios, btnRefacciones,
                    btnVentas, btnReportes
                };
            }

            if (AutorizacionBLL.EsRol(AutorizacionBLL.RolTecnico))
            {
                return new HashSet<Button>
                {
                    btnDashboard, btnOrdenes, btnClientes, btnAjustes, btnHistorial,
                    btnServicios, btnRefacciones
                };
            }

            if (AutorizacionBLL.EsRol(AutorizacionBLL.RolAuditor))
            {
                return new HashSet<Button>
                {
                    btnDashboard, btnOrdenes, btnClientes, btnHistorial,
                    btnServicios, btnRefacciones,
                    btnVentas, btnCompras, btnReportes,
                    btnAuditoria
                };
            }

            return new HashSet<Button>();
        }

        private bool AccesoMenu(Button boton)
        {
            if (boton == null) return false;
            return ObtenerBotonesPermitidos().Contains(boton);
        }

        private void AgregarGrupo(FlowLayoutPanel menu, string titulo, Button[] botones, bool abierto)
        {
            var permitidos = Array.FindAll(botones, AccesoMenu);
            if (permitidos.Length == 0) return;
            var grupo = new FlowLayoutPanel
            {
                Width = 202,
                Height = permitidos.Length * 40,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Visible = abierto,
                Margin = new Padding(0)
            };
            var cabecera = new Button
            {
                Text = titulo + (abierto ? "   ▾" : "   ▸"),
                Width = 202,
                Height = 42,
                FlatStyle = FlatStyle.Flat,
                BackColor = pnlSidebar.BackColor,
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Margin = new Padding(0, 6, 0, 0)
            };
            cabecera.FlatAppearance.BorderSize = 0;
            cabecera.FlatAppearance.MouseOverBackColor = Color.FromArgb(37, 64, 82);
            bool expandido = abierto;
            cabecera.Click += (s, e) =>
            {
                expandido = !expandido;
                grupo.Visible = expandido;
                cabecera.Text = titulo + (expandido ? "   ▾" : "   ▸");
            };
            foreach (var boton in permitidos)
            {
                boton.Dock = DockStyle.None;
                boton.Size = new Size(202, 38);
                boton.Margin = new Padding(0, 0, 0, 2);
                boton.Padding = new Padding(26, 0, 0, 0);
                grupo.Controls.Add(boton);
            }
            menu.Controls.Add(cabecera);
            menu.Controls.Add(grupo);
        }

        private int ObtenerIdUsuarioActual()
        {
            return AutorizacionBLL.ValidarSesionActiva().IdUsuario;
        }

        private string ObtenerRolActual()
        {
            return AutorizacionBLL.ValidarSesionActiva().Rol;
        }

        private async void CargarResumenDashboard()
        {
            if (_dashboardInicio != null) await _dashboardInicio.ActualizarAsync();
        }

        private void PrepararInterfaz()
        {
            Text = "Servicio Técnico";
            MinimumSize = new Size(1100, 720);
            pnlSidebar.BackColor = Color.FromArgb(20, 38, 55);
            pnlSidebar.AutoScroll = true;
            lblLogo.Text = "Servicio Técnico";
            lblLogo.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            lblLogo.Location = new Point(18, 7);
            lblSubLogo.Location = new Point(20, 52);
            lblSubLogo.Text = "GESTIÓN DE SERVICIO TÉCNICO";
            lblSubLogo.Font = new Font("Segoe UI", 8F);
            foreach (Control control in pnlSidebar.Controls)
            {
                var boton = control as Button;
                if (boton == null) continue;
                boton.BackColor = pnlSidebar.BackColor;
                boton.FlatAppearance.MouseOverBackColor = Color.FromArgb(37, 64, 82);
                boton.FlatAppearance.MouseDownBackColor = Estilos.TemaVisual.Primario;
                boton.Font = new Font("Segoe UI", 10F);
                boton.Padding = new Padding(22, 0, 0, 0);
            }
            btnCerrarSesion.Text = "Cerrar sesión";
            lblTituloVista.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            lblTituloVista.Text = "Inicio / Resumen del taller";
            lblUsuarioSesion.AutoSize = false;
            lblUsuarioSesion.TextAlign = ContentAlignment.MiddleRight;
            lblUsuarioSesion.Width = 360;
            lblUsuarioSesion.Left = pnlHeader.ClientSize.Width - 380;
            pnlContenedor.BackColor = Estilos.TemaVisual.Fondo;
            pnlContenedor.Padding = new Padding(24);
            while (pnlDashboardHome.Controls.Count > 0) pnlDashboardHome.Controls[0].Dispose();
            _dashboardInicio = new DashboardInicio();
            pnlDashboardHome.Controls.Add(_dashboardInicio);
        }

        private void ConfigurarSesion()
        {
            lblUsuarioSesion.Text = string.Format("👤 {0} ({1})", _usuarioSesion.NombreEmpleado, _usuarioSesion.Rol);

            var permitidos = ObtenerBotonesPermitidos();
            Button[] todosBotones =
            {
                btnOrdenes, btnClientes, btnAjustes, btnHistorial,
                btnServicios, btnRefacciones, btnCatalogos,
                btnVentas, btnCompras, btnReportes,
                btnAuditoria, btnUsuarios
            };

            foreach (Button b in todosBotones)
            {
                b.Visible = permitidos.Contains(b);
            }
        }

        private void SeleccionarBoton(Button boton)
        {
            if (_botonSeleccionado != null)
            {
                _botonSeleccionado.BackColor = pnlSidebar.BackColor;
                _botonSeleccionado.ForeColor = Color.Gainsboro;
            }

            _botonSeleccionado = boton;
            if (_botonSeleccionado != null)
            {
                _botonSeleccionado.BackColor = Estilos.TemaVisual.Primario;
                _botonSeleccionado.ForeColor = Color.White;
            }
        }

        public void AbrirFormularioHijo(Form formHijo, string tituloVista)
        {
            if (_formularioActivo != null)
            {
                _formularioActivo.Close();
                _formularioActivo.Dispose();
                _formularioActivo = null;
            }

            lblTituloVista.Text = tituloVista;

            if (formHijo == null)
            {
                CargarResumenDashboard();
                pnlDashboardHome.Visible = true;
                return;
            }

            pnlDashboardHome.Visible = false;
            _formularioActivo = formHijo;
            formHijo.TopLevel = false;
            formHijo.FormBorderStyle = FormBorderStyle.None;
            formHijo.Dock = DockStyle.Fill;
            pnlContenedor.Controls.Add(formHijo);
            pnlContenedor.Tag = formHijo;
            formHijo.BringToFront();
            formHijo.Show();
        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            SeleccionarBoton(btnDashboard);
            AbrirFormularioHijo(null, "Inicio / Resumen del taller");
        }

        private void btnOrdenes_Click(object sender, EventArgs e)
        {
            if (!AccesoMenu(btnOrdenes)) return;
            SeleccionarBoton(btnOrdenes);
            AbrirFormularioHijo(new FrmOrdenServicio(ObtenerIdUsuarioActual(), ObtenerRolActual()), "Gestión de Órdenes de Servicio");
        }

        private void btnClientes_Click(object sender, EventArgs e)
        {
            if (!AccesoMenu(btnClientes)) return;
            SeleccionarBoton(btnClientes);
            AbrirFormularioHijo(new FrmClientes(ObtenerRolActual()), "Gestión de Clientes y Equipos");
        }

        private void btnServicios_Click(object sender, EventArgs e)
        {
            if (!AccesoMenu(btnServicios)) return;
            SeleccionarBoton(btnServicios);
            AbrirFormularioHijo(new FrmServicios(ObtenerRolActual()), "Catálogo de Servicios de Taller");
        }

        private void btnRefacciones_Click(object sender, EventArgs e)
        {
            if (!AccesoMenu(btnRefacciones)) return;
            SeleccionarBoton(btnRefacciones);
            AbrirFormularioHijo(new FrmRefacciones(ObtenerIdUsuarioActual(), ObtenerRolActual()), "Inventario y Refacciones");
        }

        private void btnVentas_Click(object sender, EventArgs e)
        {
            if (!AccesoMenu(btnVentas)) return;
            SeleccionarBoton(btnVentas);
            AbrirFormularioHijo(new FrmVentas(ObtenerIdUsuarioActual()), "Venta de Refacciones y Mostrador");
        }

        private void btnCompras_Click(object sender, EventArgs e)
        {
            if (!AccesoMenu(btnCompras)) return;
            SeleccionarBoton(btnCompras);
            AbrirFormularioHijo(new FrmCompras(ObtenerIdUsuarioActual()), "Compras y Proveedores");
        }

        private void btnCatalogos_Click(object sender, EventArgs e)
        {
            if (!AccesoMenu(btnCatalogos)) return;
            SeleccionarBoton(btnCatalogos);
            AbrirFormularioHijo(new FrmCatalogosBase(), "Catálogos Base");
        }

        private void btnAjustes_Click(object sender, EventArgs e)
        {
            if (!AccesoMenu(btnAjustes)) return;
            SeleccionarBoton(btnAjustes);
            AbrirFormularioHijo(new FrmAjustes(ObtenerIdUsuarioActual(), ObtenerRolActual()), "Operaciones de Taller y Ajustes");
        }

        private void btnHistorial_Click(object sender, EventArgs e)
        {
            if (!AccesoMenu(btnHistorial)) return;
            SeleccionarBoton(btnHistorial);
            AbrirFormularioHijo(new FrmHistorial(), "Historial y Búsquedas");
        }

        private void btnReportes_Click(object sender, EventArgs e)
        {
            if (!AccesoMenu(btnReportes)) return;
            SeleccionarBoton(btnReportes);
            AbrirFormularioHijo(new FrmReportes(), "Reportes Gerenciales");
        }

        private void btnAuditoria_Click(object sender, EventArgs e)
        {
            if (!AccesoMenu(btnAuditoria)) return;
            SeleccionarBoton(btnAuditoria);
            AbrirFormularioHijo(new FrmAuditoria(), "Bitácora de Auditoría");
        }

        private void btnUsuarios_Click(object sender, EventArgs e)
        {
            if (!AccesoMenu(btnUsuarios)) return;
            SeleccionarBoton(btnUsuarios);
            AbrirFormularioHijo(new FrmUsuarios(), "Seguridad, Roles y Usuarios");
        }

        private void btnCerrarSesion_Click(object sender, EventArgs e)
        {
            DialogResult respuesta = MessageBox.Show(
                "¿Está seguro de que desea cerrar la sesión actual?",
                "Confirmación",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (respuesta == DialogResult.Yes)
            {
                _seguridadBLL.CerrarSesion();
                CerroSesion = true;
                _confirmadoCierre = true;
                DialogResult = DialogResult.Retry;
                this.Close();
            }
        }
    }
}
