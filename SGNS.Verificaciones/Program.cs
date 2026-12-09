using SGNS.Dominio;
using SGNS.Servicios;

namespace SGNS.Verificaciones;

/// <summary>
/// comprobaciones ejecutables de la primera etapa, sin paquetes adicionales
/// </summary>
internal static class Program
{
    private static int _comprobaciones;
    private static int _eventos;

    /// <summary>
    /// ejecuta casos de configuración e idioma usando un archivo de prueba aislado
    /// </summary>
    private static int Main()
    {
        string ruta = Path.Combine(AppContext.BaseDirectory, "configuracion.prueba.json");
        ConfiguracionServicio servicio = new ConfiguracionServicio(ruta);
        try
        {
            ConfiguracionNegocio datos = new ConfiguracionNegocio();
            Comprobar(servicio.Validar(datos) == "", "Configuración inicial válida");
            datos.NombreNegocio = "   ";
            Comprobar(servicio.Validar(datos) == "NombreInvalido", "Nombre vacío rechazado");
            datos.NombreNegocio = "Papelería de prueba";
            datos.TasaImpuesto = 1.01m;
            Comprobar(servicio.Validar(datos) == "PorcentajeInvalido", "Impuesto mayor a 100 rechazado");
            datos.TasaImpuesto = 0.16m;
            datos.HoraCierre = "08:00";
            Comprobar(servicio.Validar(datos) == "HorarioInvalido", "Cierre anterior a apertura rechazado");
            datos.HoraCierre = "09:00";
            Comprobar(servicio.Validar(datos) == "HorarioInvalido", "Horario de duración cero rechazado");
            datos.HoraCierre = "25:00";
            Comprobar(servicio.Validar(datos) == "HorarioInvalido", "Hora inexistente rechazada");
            datos.HoraCierre = "18:00";
            datos.Idioma = "fr";
            Comprobar(servicio.Validar(datos) == "IdiomaInvalido", "Idioma no soportado rechazado");
            datos.Idioma = "en";
            datos.Moneda = "EUR";
            Comprobar(servicio.Validar(datos) == "MonedaInvalida", "Moneda no soportada rechazada");
            datos.Moneda = "MXN";
            servicio.Guardar(datos);
            ConfiguracionNegocio leidos = servicio.Cargar();
            Comprobar(leidos.NombreNegocio == datos.NombreNegocio && leidos.TasaImpuesto == 0.16m && leidos.Idioma == "en", "JSON conserva acentos, decimales e idioma");
            string original = File.ReadAllText(ruta);
            datos.DescuentoMembresia = -0.01m;
            bool rechazo = false;
            try { servicio.Guardar(datos); }
            catch (ArgumentException) { rechazo = true; }
            Comprobar(rechazo && original == File.ReadAllText(ruta), "Guardado inválido conserva el archivo original");
            File.WriteAllText(ruta, "{contenido roto");
            rechazo = false;
            try { servicio.Cargar(); }
            catch (System.Text.Json.JsonException) { rechazo = true; }
            Comprobar(rechazo && File.ReadAllText(ruta) == "{contenido roto", "JSON corrupto se detecta sin sobrescribirlo");
            File.WriteAllText(ruta, "null");
            rechazo = false;
            try { servicio.Cargar(); }
            catch (InvalidDataException) { rechazo = true; }
            Comprobar(rechazo, "JSON null rechazado");
            IdiomaServicio idiomas = new IdiomaServicio();
            idiomas.IdiomaCambiado += ContarEvento;
            idiomas.Cambiar("en");
            Comprobar(idiomas.Obtener("Guardar") == "Save changes" && _eventos == 1, "Traducción y evento de idioma");
            idiomas.Cambiar("en");
            Comprobar(_eventos == 1, "Mismo idioma no duplica el evento");
            idiomas.Cambiar("es");
            Comprobar(idiomas.Obtener("Guardar") == "Guardar cambios" && _eventos == 2, "Regreso al español");
            Console.WriteLine("Correctas: " + _comprobaciones + ". Fallidas: 0.");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine("FALLÓ: " + error.Message);
            return 1;
        }
        finally
        {
            if (File.Exists(ruta)) File.Delete(ruta);
        }
    }

    /// <summary>
    /// registra el número de cambios de idioma recibidos
    /// </summary>
    private static void ContarEvento(object? sender, EventArgs e) { _eventos++; }

    /// <summary>
    /// detiene la ejecución si el resultado no coincide con lo esperado
    /// </summary>
    private static void Comprobar(bool resultado, string nombre)
    {
        if (!resultado) throw new InvalidOperationException(nombre);
        _comprobaciones++;
        Console.WriteLine("OK: " + nombre);
    }
}
