namespace SGNS.Dominio;

/// <summary>
/// agrega el tipo de artículo al detalle usado para calcular una orden
/// </summary>
public class DetalleOrden : DetalleVenta
{
    /// <summary>
    /// indica si el artículo es un servicio sin existencias físicas
    /// </summary>
    public bool EsServicio { get; set; }
}

/// <summary>
/// reúne la atención programada y conserva los importes aplicados
/// </summary>
public class OrdenServicio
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
    /// identificador del cliente relacionado con el registro
    /// </summary>
    public int ClienteId { get; set; }
    /// <summary>
    /// identificador del material recibido para la atención
    /// </summary>
    public int ElementoId { get; set; }
    /// <summary>
    /// identificador del empleado que atiende la operación
    /// </summary>
    public int EmpleadoId { get; set; }
    /// <summary>
    /// almacena cliente del registro
    /// </summary>
    public string Cliente { get; set; } = "";
    /// <summary>
    /// almacena elemento del registro
    /// </summary>
    public string Elemento { get; set; } = "";
    /// <summary>
    /// almacena empleado del registro
    /// </summary>
    public string Empleado { get; set; } = "";
    /// <summary>
    /// fecha y hora de inicio de la atención
    /// </summary>
    public DateTime Inicio { get; set; }
    /// <summary>
    /// fecha y hora de término de la atención
    /// </summary>
    public DateTime Fin { get; set; }
    /// <summary>
    /// almacena diagnostico del registro
    /// </summary>
    public string Diagnostico { get; set; } = "";
    /// <summary>
    /// almacena tipo del registro
    /// </summary>
    public string Tipo { get; set; } = "Estandar";
    /// <summary>
    /// almacena estado del registro
    /// </summary>
    public string Estado { get; set; } = "Pendiente";
    /// <summary>
    /// moneda usada para identificar los importes
    /// </summary>
    public string Moneda { get; set; } = "MXN";
    /// <summary>
    /// proporción de impuesto aplicada a los importes
    /// </summary>
    public decimal TasaImpuesto { get; set; }
    /// <summary>
    /// almacena descuento del registro
    /// </summary>
    public decimal Descuento { get; set; }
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
    public List<DetalleOrden> Detalles { get; set; } = new List<DetalleOrden>();
}

/// <summary>
/// representa un intervalo ocupado en la agenda
/// </summary>
public record IntervaloAgenda(int Id, int EmpleadoId, DateTime Inicio, DateTime Fin);
