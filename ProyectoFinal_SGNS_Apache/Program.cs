namespace ProyectoFinal_SGNS_Apache
{
    /// <summary>
    /// reúne los datos y operaciones de program
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// inicia la aplicación y abre la ventana principal
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length == 1 && args[0] == "--preparar-base")
            {
                try
                {
                    string carpeta = Servicios.RutasProyecto.ObtenerCarpeta();
                    SGNS.Dominio.ConfiguracionNegocio configuracion = new SGNS.Servicios.ConfiguracionServicio(Path.Combine(carpeta, "appsettings.json")).Cargar();
                    new SGNS.Datos.BaseDatos(configuracion.CadenaConexion, Path.Combine(carpeta, "Datos")).Inicializar();
                }
                catch (Exception)
                {
                    Environment.ExitCode = 1;
                }
                return;
            }
            ApplicationConfiguration.Initialize();
            Application.Run(new Form1());
        }
    }
}
