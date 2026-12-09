namespace SGNS.Dominio;

/// <summary>
/// guarda los productos y servicios del catálogo
/// </summary>
public class Articulo
{
    /// <summary>
    /// identificador del registro en la base de datos
    /// </summary>
    public int Id { get; set; }
    /// <summary>
    /// almacena codigo del registro
    /// </summary>
    public string Codigo { get; set; } = "";
    /// <summary>
    /// almacena nombre del registro
    /// </summary>
    public string Nombre { get; set; } = "";
    /// <summary>
    /// almacena ubicacion del registro
    /// </summary>
    public string Ubicacion { get; set; } = "";
    /// <summary>
    /// precio unitario con el impuesto incluido
    /// </summary>
    public decimal Precio { get; set; }
    /// <summary>
    /// cantidad disponible del artículo en el inventario
    /// </summary>
    public decimal Existencia { get; set; }
    /// <summary>
    /// indica si el artículo es un servicio sin existencias físicas
    /// </summary>
    public bool EsServicio { get; set; }
}
