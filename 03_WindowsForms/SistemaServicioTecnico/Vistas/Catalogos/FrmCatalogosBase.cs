using System;
using System.Windows.Forms;
using SistemaServicioTecnico.BLL;
using SistemaServicioTecnico.Vistas.Estilos;

namespace SistemaServicioTecnico.Vistas.Catalogos
{
    public partial class FrmCatalogosBase : Form
    {
        public FrmCatalogosBase()
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor);

            InitializeComponent();
            TemaVisual.Aplicar(this);
        }

        private void FrmCatalogosBase_Load(object sender, EventArgs e)
        {
            if (!UiHelpers.ValidarAccesoFormulario(
                this,
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor))
            {
                return;
            }

            EmbeberFormulario(new FrmTipoEquipo(), tpTiposEquipo);
            EmbeberFormulario(new FrmMarca(), tpMarcas);
            EmbeberFormulario(new FrmCategoriaServicio(), tpCategoriasServicio);
        }

        private void EmbeberFormulario(Form hijo, TabPage destino)
        {
            hijo.TopLevel = false;
            hijo.FormBorderStyle = FormBorderStyle.None;
            hijo.Dock = DockStyle.Fill;
            destino.Controls.Add(hijo);
            hijo.Show();
        }
    }
}
