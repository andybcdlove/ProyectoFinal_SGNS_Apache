using SGNS.Dominio;

namespace SGNS.Servicios;

/// <summary>
/// conserva el archivo dentro del proyecto y prepara la revisión del catálogo
/// </summary>
public class ImportacionCsvServicio
{
    private readonly ICatalogoCsvRepositorio _repositorio;
    private readonly string _carpeta;

    /// <summary>
    /// prepara importacion csv servicio con los datos necesarios
    /// </summary>
    public ImportacionCsvServicio(ICatalogoCsvRepositorio repositorio, string carpeta)
    {
        _repositorio = repositorio;
        _carpeta = carpeta;
    }

    /// <summary>
    /// copia el archivo elegido y revisa sus filas contra el catálogo actual
    /// </summary>
    public ResultadoCsv Previsualizar(string ruta)
    {
        Directory.CreateDirectory(_carpeta);
        string nombre = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + "_" + Path.GetFileName(ruta);
        string copia = Path.Combine(_carpeta, nombre);
        File.Copy(ruta, copia, false);
        return _repositorio.Revisar(CsvServicio.LeerCatalogo(copia));
    }

    /// <summary>
    /// envía las filas revisadas para guardarlas en una sola transacción
    /// </summary>
    public ResultadoImportacionCsv Aplicar(ResultadoCsv resultado)
    {
        if (resultado.Validos.Count == 0) throw new ArgumentException("CsvSinFilas");
        return _repositorio.Aplicar(resultado.Validos);
    }
}
