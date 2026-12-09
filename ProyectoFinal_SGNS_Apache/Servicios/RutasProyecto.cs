namespace ProyectoFinal_SGNS_Apache.Servicios;

/// <summary>
/// localiza los archivos junto al proyecto o junto al ejecutable publicado
/// </summary>
internal static class RutasProyecto
{
    /// <summary>
    /// busca la carpeta del código al depurar en una instalación usa la del ejecutable
    /// </summary>
    public static string ObtenerCarpeta()
    {
        DirectoryInfo? carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta != null)
        {
            string proyecto = Path.Combine(carpeta.FullName, "ProyectoFinal_SGNS_Apache.csproj");
            if (File.Exists(proyecto)) return carpeta.FullName;
            carpeta = carpeta.Parent;
        }
        return AppContext.BaseDirectory;
    }
}
