namespace SGNS.Dominio;

/// <summary>
/// conserva el precio aplicado aunque después cambie el catálogo
/// </summary>
public class DetalleVenta
{
    /// <summary>
    /// identificador del artículo o servicio del catálogo
    /// </summary>
    public int ArticuloId { get; set; }
    /// <summary>
    /// almacena codigo del registro
    /// </summary>
    public string Codigo { get; set; } = "";
    /// <summary>
    /// almacena nombre del registro
    /// </summary>
    public string Nombre { get; set; } = "";
    /// <summary>
    /// cantidad de unidades de la partida
    /// </summary>
    public decimal Cantidad { get; set; }
    /// <summary>
    /// precio unitario con el impuesto incluido
    /// </summary>
    public decimal Precio { get; set; }
    /// <summary>
    /// importe de la partida según la cantidad y el precio unitario
    /// </summary>
    public decimal Importe { get { return Math.Round(Cantidad * Precio, 2, MidpointRounding.AwayFromZero); } }
}

/// <summary>
/// agrupa los artículos vendidos y el empleado que atendió
/// </summary>
public class NotaVenta
{
    /// <summary>
    /// identificador del registro en la base de datos
    /// </summary>
    public int Id { get; set; }
    /// <summary>
    /// número del registro con cinco dígitos para mostrarlo en pantalla
    /// </summary>
    public string Folio { get { return Id.ToString("D5"); } }
    /// <summary>
    /// almacena fecha del registro
    /// </summary>
    public DateTime Fecha { get; set; }
    /// <summary>
    /// identificador del empleado que atiende la operación
    /// </summary>
    public int EmpleadoId { get; set; }
    /// <summary>
    /// almacena empleado del registro
    /// </summary>
    public string Empleado { get; set; } = "";
    /// <summary>
    /// almacena estatus del registro
    /// </summary>
    public string Estatus { get; set; } = "Cobrado";
    /// <summary>
    /// moneda usada para identificar los importes
    /// </summary>
    public string Moneda { get; set; } = "MXN";
    /// <summary>
    /// proporción de impuesto aplicada a los importes
    /// </summary>
    public decimal TasaImpuesto { get; set; }
    /// <summary>
    /// importe antes del impuesto
    /// </summary>
    public decimal Subtotal { get; set; }
    /// <summary>
    /// parte del importe correspondiente al impuesto
    /// </summary>
    public decimal Impuesto { get; set; }
    /// <summary>
    /// importe final de la operación
    /// </summary>
    public decimal Total { get; set; }
    /// <summary>
    /// partidas de artículos y servicios de la operación
    /// </summary>
    public List<DetalleVenta> Detalles { get; set; } = new List<DetalleVenta>();
}
