using System.Data;
using SistemaServicioTecnico.DAL;

namespace SistemaServicioTecnico.BLL
{
    public class DashboardBLL
    {
        private readonly DashboardDAL _dashboardDAL = new DashboardDAL();

        public DataSet ObtenerReporte()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _dashboardDAL.ObtenerReporte();
        }
    }
}
