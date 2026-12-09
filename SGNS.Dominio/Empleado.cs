namespace SGNS.Dominio;

/// <summary>
/// identifica a la persona que registra la venta
/// </summary>
public class Empleado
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
    /// almacena puesto del registro
    /// </summary>
    public string Puesto { get; set; } = "";
}
