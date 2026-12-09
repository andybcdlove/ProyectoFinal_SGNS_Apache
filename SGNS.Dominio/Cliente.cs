namespace SGNS.Dominio;

/// <summary>
/// conserva los datos de contacto para pedidos que necesitan seguimiento
/// </summary>
public class Cliente
{
    /// <summary>
    /// identificador del registro en la base de datos
    /// </summary>
    public int Id { get; set; }
    /// <summary>
    /// almacena nombre del registro
    /// </summary>
    public string Nombre { get; set; } = "";
    /// <summary>
    /// almacena telefono del registro
    /// </summary>
    public string Telefono { get; set; } = "";
    /// <summary>
    /// almacena correo del registro
    /// </summary>
    public string Correo { get; set; } = "";
    /// <summary>
    /// indica si el cliente tiene derecho al descuento de membresía
    /// </summary>
    public bool Membresia { get; set; }
}

/// <summary>
/// identifica el material que se recibe sin registrar su contenido personal
/// </summary>
public class ElementoAtencion
{
    /// <summary>
    /// identificador del registro en la base de datos
    /// </summary>
    public int Id { get; set; }
    /// <summary>
    /// identificador del cliente relacionado con el registro
    /// </summary>
    public int ClienteId { get; set; }
    /// <summary>
    /// almacena nombre del registro
    /// </summary>
    public string Nombre { get; set; } = "";
    /// <summary>
    /// almacena observaciones del registro
    /// </summary>
    public string Observaciones { get; set; } = "";
}
