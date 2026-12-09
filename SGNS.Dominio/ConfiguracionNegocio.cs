namespace SGNS.Dominio;

/// <summary>
/// datos del negocio que se conservan en el archivo de configuración
/// </summary>
public class ConfiguracionNegocio
{
    /// <summary>
    /// nombre que aparece en la ventana principal
    /// </summary>
    public string NombreNegocio { get; set; } = "Papelería Gallegos";

    /// <summary>
    /// impuesto como fracción cero punto dieciséis representa 16 por ciento
    /// </summary>
    public decimal TasaImpuesto { get; set; } = 0.16m;

    /// <summary>
    /// hora de inicio de atención, en formato de 24 horas
    /// </summary>
    public string HoraApertura { get; set; } = "09:00";

    /// <summary>
    /// hora de fin de atención del mismo día
    /// </summary>
    public string HoraCierre { get; set; } = "18:00";

    /// <summary>
    /// moneda usada para mostrar los importes no convierte precios
    /// </summary>
    public string Moneda { get; set; } = "MXN";

    /// <summary>
    /// idioma de la interfaz es o en
    /// </summary>
    public string Idioma { get; set; } = "es";

    /// <summary>
    /// recargo aplicado a un servicio urgente
    /// </summary>
    public decimal RecargoUrgente { get; set; } = 0.25m;

    /// <summary>
    /// descuento de un cliente con membresía
    /// </summary>
    public decimal DescuentoMembresia { get; set; } = 0.05m;

    /// <summary>
    /// cadena prevista para sql server localdb datadirectory será la carpeta datos
    /// </summary>
    public string CadenaConexion { get; set; } = @"Server=(localdb)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\SGNS_Apache.mdf;Integrated Security=True;Encrypt=True;TrustServerCertificate=True";
}
