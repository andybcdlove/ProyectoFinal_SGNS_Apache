using System.Globalization;
using System.Text;
using SGNS.Dominio;

namespace SGNS.Servicios;

/// <summary>
/// lee el catálogo y prepara archivos que pueden abrirse en una hoja de cálculo
/// </summary>
public static class CsvServicio
{
    private static readonly string[] Columnas = { "Codigo", "Nombre", "Precio", "Existencia", "Ubicacion", "EsServicio" };

    /// <summary>
    /// lee catalogo
    /// </summary>
    public static ResultadoCsv LeerCatalogo(string ruta)
    {
        ResultadoCsv resultado = new ResultadoCsv();
        string[] lineas;
        try
        {
            lineas = File.ReadAllLines(ruta, new UTF8Encoding(false, true));
        }
        catch (DecoderFallbackException)
        {
            AgregarError(resultado, 0, "", "CsvCodificacionInvalida");
            return resultado;
        }
        catch (IOException)
        {
            AgregarError(resultado, 0, "", "CsvNoLegible");
            return resultado;
        }
        catch (UnauthorizedAccessException)
        {
            AgregarError(resultado, 0, "", "CsvNoLegible");
            return resultado;
        }

        if (lineas.Length == 0 || lineas.All(string.IsNullOrWhiteSpace))
        {
            AgregarError(resultado, 1, "", "CsvVacio");
            return resultado;
        }

        int encabezado = 0;
        while (string.IsNullOrWhiteSpace(lineas[encabezado])) encabezado++;
        char separador = ',';
        if (!EsEncabezado(lineas[encabezado], separador))
        {
            separador = ';';
            if (!EsEncabezado(lineas[encabezado], separador))
            {
                AgregarError(resultado, encabezado + 1, "", "CsvEncabezadoInvalido");
                return resultado;
            }
        }

        Dictionary<string, List<int>> codigos = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
        for (int posicion = encabezado + 1; posicion < lineas.Length; posicion++)
        {
            if (string.IsNullOrWhiteSpace(lineas[posicion])) continue;
            int inicio = posicion;
            string texto = lineas[posicion];
            int estado = Separar(texto, separador, out List<string> campos);
            while (estado == 1 && posicion + 1 < lineas.Length)
            {
                posicion++;
                texto += "\n" + lineas[posicion];
                estado = Separar(texto, separador, out campos);
            }
            if (estado != 0)
            {
                AgregarError(resultado, inicio + 1, "", "CsvFormatoInvalido");
                // una comilla sin cerrar no impide revisar las líneas que siguen
                posicion = inicio;
                continue;
            }
            if (campos.Count != Columnas.Length)
            {
                AgregarError(resultado, inicio + 1, "", "CsvColumnasInvalidas");
                continue;
            }

            FilaCatalogoCsv fila = new FilaCatalogoCsv();
            fila.Linea = inicio + 1;
            fila.Codigo = LimpiarTexto(campos[0]);
            fila.Nombre = LimpiarTexto(campos[1]);
            fila.Ubicacion = LimpiarTexto(campos[4]);
            if (fila.Codigo != "")
            {
                if (!codigos.ContainsKey(fila.Codigo)) codigos.Add(fila.Codigo, new List<int>());
                codigos[fila.Codigo].Add(fila.Linea);
            }

            string error = "";
            if (!LeerNumero(campos[2], out decimal precio)) error = "PrecioInvalido";
            else if (!LeerNumero(campos[3], out decimal existencia)) error = "ExistenciaInvalida";
            else if (!LeerTipo(campos[5], out bool esServicio)) error = "CsvTipoInvalido";
            else
            {
                fila.Precio = precio;
                fila.Existencia = existencia;
                fila.EsServicio = esServicio;
                error = PapeleriaServicio.ValidarArticulo(fila);
                if (error == "" && fila.EsServicio && fila.Existencia != 0) error = "CsvExistenciaServicio";
            }
            if (error == "") resultado.Validos.Add(fila);
            else AgregarError(resultado, fila.Linea, fila.Codigo, error);
        }

        // se rechazan todas las apariciones de un código repetido
        HashSet<string> repetidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        HashSet<int> lineasConError = new HashSet<int>(resultado.Errores.Select(error => error.Linea));
        foreach (KeyValuePair<string, List<int>> codigo in codigos)
        {
            if (codigo.Value.Count < 2) continue;
            repetidos.Add(codigo.Key);
            foreach (int linea in codigo.Value)
                if (lineasConError.Add(linea)) AgregarError(resultado, linea, codigo.Key, "CsvCodigoRepetido");
        }
        resultado.Validos.RemoveAll(fila => repetidos.Contains(fila.Codigo));
        resultado.Errores = resultado.Errores.OrderBy(error => error.Linea).ToList();
        if (resultado.Validos.Count == 0 && resultado.Errores.Count == 0)
            AgregarError(resultado, encabezado + 1, "", "CsvSinFilas");
        return resultado;
    }

    /// <summary>
    /// solo las órdenes finalizadas forman parte del reporte
    /// </summary>
    public static int ExportarOrdenes(string ruta, IEnumerable<OrdenServicio> ordenes)
    {
        using StreamWriter escritor = new StreamWriter(ruta, false, new UTF8Encoding(true));
        escritor.WriteLine("Folio,Inicio,Fin,Cliente,Elemento,Empleado,Tipo,Estado,Moneda,Subtotal,Descuento,Impuesto,Total");
        int cantidad = 0;
        foreach (OrdenServicio orden in ordenes)
        {
            if (orden.Estado != "Finalizada") continue;
            string[] campos =
            {
                PrepararTexto(orden.Folio),
                PrepararTexto(orden.Inicio.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)),
                PrepararTexto(orden.Fin.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)),
                PrepararTexto(orden.Cliente), PrepararTexto(orden.Elemento), PrepararTexto(orden.Empleado),
                PrepararTexto(orden.Tipo), PrepararTexto(orden.Estado), PrepararTexto(orden.Moneda),
                orden.Subtotal.ToString("0.00", CultureInfo.InvariantCulture),
                orden.Descuento.ToString("0.00", CultureInfo.InvariantCulture),
                orden.Impuesto.ToString("0.00", CultureInfo.InvariantCulture),
                orden.Total.ToString("0.00", CultureInfo.InvariantCulture)
            };
            escritor.WriteLine(string.Join(",", campos));
            cantidad++;
        }
        return cantidad;
    }

    /// <summary>
    /// atiende la operación de es encabezado
    /// </summary>
    private static bool EsEncabezado(string texto, char separador)
    {
        if (Separar(texto.TrimStart('\uFEFF'), separador, out List<string> campos) != 0 || campos.Count != Columnas.Length) return false;
        for (int i = 0; i < Columnas.Length; i++)
            if (!string.Equals(campos[i].Trim(), Columnas[i], StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }

    /// <summary>
    /// distingue las comillas escapadas y permite saltos de línea dentro de un campo
    /// </summary>
    private static int Separar(string texto, char separador, out List<string> campos)
    {
        campos = new List<string>();
        StringBuilder campo = new StringBuilder();
        bool entreComillas = false;
        bool comillasCerradas = false;
        for (int i = 0; i < texto.Length; i++)
        {
            char caracter = texto[i];
            if (entreComillas)
            {
                if (caracter != '"') campo.Append(caracter);
                else if (i + 1 < texto.Length && texto[i + 1] == '"')
                {
                    campo.Append('"');
                    i++;
                }
                else
                {
                    entreComillas = false;
                    comillasCerradas = true;
                }
            }
            else if (caracter == separador)
            {
                campos.Add(campo.ToString());
                campo.Clear();
                comillasCerradas = false;
            }
            else if (comillasCerradas)
            {
                if (caracter != ' ' && caracter != '\t') return 2;
            }
            else if (caracter == '"')
            {
                if (campo.Length > 0) return 2;
                entreComillas = true;
            }
            else
            {
                if (caracter == '\r' || caracter == '\n') return 2;
                campo.Append(caracter);
            }
        }
        if (entreComillas) return 1;
        campos.Add(campo.ToString());
        return 0;
    }

    /// <summary>
    /// lee numero
    /// </summary>
    private static bool LeerNumero(string texto, out decimal numero)
    {
        return decimal.TryParse(texto.Trim(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out numero);
    }

    /// <summary>
    /// lee tipo
    /// </summary>
    private static bool LeerTipo(string texto, out bool esServicio)
    {
        string valor = texto.Trim().ToLowerInvariant();
        esServicio = valor == "1" || valor == "true" || valor == "si" || valor == "sí" || valor == "verdadero";
        return esServicio || valor == "0" || valor == "false" || valor == "no" || valor == "falso";
    }

    /// <summary>
    /// limpia texto
    /// </summary>
    private static string LimpiarTexto(string texto)
    {
        StringBuilder limpio = new StringBuilder();
        foreach (char caracter in texto)
        {
            if (char.IsControl(caracter))
            {
                if (limpio.Length > 0 && limpio[limpio.Length - 1] != ' ') limpio.Append(' ');
            }
            else limpio.Append(caracter);
        }
        return limpio.ToString().Trim();
    }

    /// <summary>
    /// el apóstrofo evita que una hoja de cálculo ejecute el texto como fórmula
    /// </summary>
    private static string PrepararTexto(string texto)
    {
        string limpio = LimpiarTexto(texto);
        if (limpio.Length > 0 && "=+-@".Contains(limpio[0])) limpio = "'" + limpio;
        return "\"" + limpio.Replace("\"", "\"\"") + "\"";
    }

    /// <summary>
    /// agrega error
    /// </summary>
    private static void AgregarError(ResultadoCsv resultado, int linea, string codigo, string clave)
    {
        resultado.Errores.Add(new ErrorCsv { Linea = linea, Codigo = codigo, Clave = clave });
    }
}
