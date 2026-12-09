using System.Globalization;
using System.Text.Json;
using SGNS.Dominio;

namespace SGNS.Servicios;

/// <summary>
/// lee, valida y guarda la configuración sin depender de los formularios
/// </summary>
public class ConfiguracionServicio
{
    private readonly string _ruta;

    /// <summary>
    /// recibe la ubicación completa del archivo de configuración
    /// </summary>
    public ConfiguracionServicio(string ruta)
    {
        _ruta = ruta;
    }

    /// <summary>
    /// lee el archivo un archivo dañado nunca se reemplaza silenciosamente
    /// </summary>
    public ConfiguracionNegocio Cargar()
    {
        using StreamReader lector = new StreamReader(_ruta);
        string contenido = lector.ReadToEnd();
        ConfiguracionNegocio? configuracion = JsonSerializer.Deserialize<ConfiguracionNegocio>(contenido);
        if (configuracion == null)
            throw new InvalidDataException("ConfiguracionInvalida");

        string error = Validar(configuracion);
        if (error != "")
            throw new InvalidDataException(error);
        return configuracion;
    }

    /// <summary>
    /// escribe primero un temporal conserva el original si falla la escritura
    /// </summary>
    public void Guardar(ConfiguracionNegocio configuracion)
    {
        string error = Validar(configuracion);
        if (error != "")
            throw new ArgumentException(error);

        JsonSerializerOptions opciones = new JsonSerializerOptions();
        opciones.WriteIndented = true;
        string contenido = JsonSerializer.Serialize(configuracion, opciones);
        string temporal = _ruta + ".tmp";
        try
        {
            using (StreamWriter escritor = new StreamWriter(temporal, false))
            {
                escritor.Write(contenido);
            }
            File.Move(temporal, _ruta, true);
        }
        finally
        {
            if (File.Exists(temporal))
                File.Delete(temporal);
        }
    }

    /// <summary>
    /// devuelve una clave de error traducible o una cadena vacía si los datos son válidos
    /// </summary>
    public string Validar(ConfiguracionNegocio configuracion)
    {
        if (string.IsNullOrWhiteSpace(configuracion.NombreNegocio) || configuracion.NombreNegocio.Length > 80)
            return "NombreInvalido";
        if (configuracion.TasaImpuesto < 0 || configuracion.TasaImpuesto > 1 ||
            configuracion.RecargoUrgente < 0 || configuracion.RecargoUrgente > 1 ||
            configuracion.DescuentoMembresia < 0 || configuracion.DescuentoMembresia > 1)
            return "PorcentajeInvalido";

        TimeOnly apertura;
        TimeOnly cierre;
        bool aperturaValida = TimeOnly.TryParseExact(configuracion.HoraApertura, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out apertura);
        bool cierreValido = TimeOnly.TryParseExact(configuracion.HoraCierre, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out cierre);
        if (!aperturaValida || !cierreValido || apertura >= cierre)
            return "HorarioInvalido";
        if (configuracion.Moneda != "MXN" && configuracion.Moneda != "USD")
            return "MonedaInvalida";
        if (configuracion.Idioma != "es" && configuracion.Idioma != "en")
            return "IdiomaInvalido";
        if (string.IsNullOrWhiteSpace(configuracion.CadenaConexion))
            return "ConexionInvalida";
        return "";
    }
}
