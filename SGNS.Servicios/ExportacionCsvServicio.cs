using SGNS.Dominio;

namespace SGNS.Servicios;

/// <summary>
/// guarda los reportes en la carpeta de exportaciones de la aplicación
/// </summary>
public class ExportacionCsvServicio
{
    private readonly string _carpeta;

    /// <summary>
    /// prepara exportacion csv servicio con los datos necesarios
    /// </summary>
    public ExportacionCsvServicio(string carpeta)
    {
        _carpeta = carpeta;
    }

    /// <summary>
    /// crea un reporte nuevo sin reemplazar las exportaciones anteriores
    /// </summary>
    public int ExportarFinalizadas(IEnumerable<OrdenServicio> ordenes)
    {
        List<OrdenServicio> finalizadas = new List<OrdenServicio>();
        foreach (OrdenServicio orden in ordenes)
            if (orden.Estado == "Finalizada") finalizadas.Add(orden);
        if (finalizadas.Count == 0) throw new ArgumentException("CsvSinOrdenes");
        Directory.CreateDirectory(_carpeta);
        string nombre = "ordenes_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".csv";
        return CsvServicio.ExportarOrdenes(Path.Combine(_carpeta, nombre), finalizadas);
    }
}
