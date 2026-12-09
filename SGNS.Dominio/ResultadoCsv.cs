namespace SGNS.Dominio;

/// <summary>
/// conserva la línea de origen para revisar cada artículo antes de guardarlo
/// </summary>
public class FilaCatalogoCsv : Articulo
{
    /// <summary>
    /// almacena linea del registro
    /// </summary>
    public int Linea { get; set; }
}

/// <summary>
/// identifica la fila rechazada y la clave que se traduce en la pantalla
/// </summary>
public class ErrorCsv
{
    /// <summary>
    /// almacena linea del registro
    /// </summary>
    public int Linea { get; set; }
    /// <summary>
    /// almacena codigo del registro
    /// </summary>
    public string Codigo { get; set; } = "";
    /// <summary>
    /// almacena clave del registro
    /// </summary>
    public string Clave { get; set; } = "";
}

/// <summary>
/// separa los registros que pueden importarse de los que necesitan corrección
/// </summary>
public class ResultadoCsv
{
    /// <summary>
    /// filas que cumplen las reglas de importación
    /// </summary>
    public List<FilaCatalogoCsv> Validos { get; set; } = new List<FilaCatalogoCsv>();
    /// <summary>
    /// filas rechazadas con el motivo y su número de línea
    /// </summary>
    public List<ErrorCsv> Errores { get; set; } = new List<ErrorCsv>();
}

/// <summary>
/// cuenta los cambios confirmados en la misma transacción
/// </summary>
public class ResultadoImportacionCsv
{
    /// <summary>
    /// almacena insertados del registro
    /// </summary>
    public int Insertados { get; set; }
    /// <summary>
    /// almacena actualizados del registro
    /// </summary>
    public int Actualizados { get; set; }
}

/// <summary>
/// permite revisar y guardar el catálogo sin depender de la pantalla
/// </summary>
public interface ICatalogoCsvRepositorio
{
    /// <summary>
    /// revisa los datos de la operación
    /// </summary>
    ResultadoCsv Revisar(ResultadoCsv resultado);
    /// <summary>
    /// aplica los datos de la operación
    /// </summary>
    ResultadoImportacionCsv Aplicar(IReadOnlyCollection<FilaCatalogoCsv> filas);
}
