using System.Globalization;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SGNS.Datos;
using SGNS.Dominio;
using SGNS.Servicios;

namespace SGNS.Pruebas;

/// <summary>
/// comprueba archivos completos y conserva las filas válidas cuando otras fallan
/// </summary>
[TestClass]
public class CsvPruebas
{
    private const string Encabezado = "Codigo,Nombre,Precio,Existencia,Ubicacion,EsServicio\n";
    private readonly List<string> _archivos = new List<string>();

    /// <summary>
    /// atiende la operación de borrar archivos de prueba
    /// </summary>
    [TestCleanup]
    public void BorrarArchivosDePrueba()
    {
        foreach (string archivo in _archivos)
            if (File.Exists(archivo)) File.Delete(archivo);
    }

    /// <summary>
    /// comprueba que lee articulos yservicios con sus lineas originales
    /// </summary>
    [TestMethod]
    public void LeeArticulosYServiciosConSusLineasOriginales()
    {
        string ruta = CrearArchivo(Encabezado + "\n LAP1 , Lápiz ,12.50,8, A1 ,false\nCOP1,Copia,1.50,0,,sí\n");
        ResultadoCsv resultado = CsvServicio.LeerCatalogo(ruta);
        Assert.AreEqual(2, resultado.Validos.Count);
        Assert.AreEqual(0, resultado.Errores.Count);
        Assert.AreEqual(3, resultado.Validos[0].Linea);
        Assert.AreEqual("LAP1", resultado.Validos[0].Codigo);
        Assert.AreEqual("Lápiz", resultado.Validos[0].Nombre);
        Assert.AreEqual(12.50m, resultado.Validos[0].Precio);
        Assert.AreEqual(8m, resultado.Validos[0].Existencia);
        Assert.IsTrue(resultado.Validos[1].EsServicio);
    }

    /// <summary>
    /// comprueba que acepta separadores comillas escapadas ysaltos dentro del nombre
    /// </summary>
    [TestMethod]
    public void AceptaSeparadoresComillasEscapadasYSaltosDentroDelNombre()
    {
        string ruta = CrearArchivo("Codigo;Nombre;Precio;Existencia;Ubicacion;EsServicio\nA1;\"Lápiz, \"\"rojo\"\"\nescolar\";12.50;4;\"A;1\";0\nC1;Copia;1.00;0;;1");
        ResultadoCsv resultado = CsvServicio.LeerCatalogo(ruta);
        Assert.AreEqual(0, resultado.Errores.Count);
        Assert.AreEqual(2, resultado.Validos.Count);
        Assert.AreEqual("Lápiz, \"rojo\" escolar", resultado.Validos[0].Nombre);
        Assert.AreEqual("A;1", resultado.Validos[0].Ubicacion);
        Assert.AreEqual(2, resultado.Validos[0].Linea);
        Assert.AreEqual(4, resultado.Validos[1].Linea);
    }

    /// <summary>
    /// comprueba que acepta una coma dentro de un campo entre comillas
    /// </summary>
    [TestMethod]
    public void AceptaUnaComaDentroDeUnCampoEntreComillas()
    {
        ResultadoCsv resultado = CsvServicio.LeerCatalogo(CrearArchivo(Encabezado + "C1,\"Cuaderno, grande\",55,10,Estante1,false"));
        Assert.AreEqual(1, resultado.Validos.Count);
        Assert.AreEqual("Cuaderno, grande", resultado.Validos[0].Nombre);
    }

    /// <summary>
    /// comprueba que rechaza ambas apariciones de un codigo sin distinguir mayusculas
    /// </summary>
    [TestMethod]
    public void RechazaAmbasAparicionesDeUnCodigoSinDistinguirMayusculas()
    {
        ResultadoCsv resultado = CsvServicio.LeerCatalogo(CrearArchivo(Encabezado + "A1,Lápiz,3,2,,0\na1,Lápiz nuevo,4,6,,0\nB1,Borrador,7,3,,0"));
        Assert.AreEqual(1, resultado.Validos.Count);
        Assert.AreEqual("B1", resultado.Validos[0].Codigo);
        Assert.AreEqual(2, resultado.Errores.Count);
        Assert.IsTrue(resultado.Errores.All(error => error.Clave == "CsvCodigoRepetido"));
        CollectionAssert.AreEqual(new[] { 2, 3 }, resultado.Errores.Select(error => error.Linea).ToArray());
    }

    /// <summary>
    /// comprueba que un duplicado invalido no permite guardar la otra aparicion
    /// </summary>
    [TestMethod]
    public void UnDuplicadoInvalidoNoPermiteGuardarLaOtraAparicion()
    {
        ResultadoCsv resultado = CsvServicio.LeerCatalogo(CrearArchivo(Encabezado + "A1,Lápiz,mal,2,,0\na1,Lápiz,4,6,,0"));
        Assert.AreEqual(0, resultado.Validos.Count);
        Assert.AreEqual("PrecioInvalido", resultado.Errores[0].Clave);
        Assert.AreEqual("CsvCodigoRepetido", resultado.Errores[1].Clave);
    }

    /// <summary>
    /// comprueba que audita los valores incorrectos sin descartar las filas validas
    /// </summary>
    [TestMethod]
    public void AuditaLosValoresIncorrectosSinDescartarLasFilasValidas()
    {
        string datos = Encabezado +
            "A1,Lápiz,-1,5,,0\n" +
            "A2,Lápiz,2,-1,,0\n" +
            "A3,Lápiz,2,5,,talvez\n" +
            "A 4,Lápiz,2,5,,0\n" +
            "A5,Lápiz,2,5,\n" +
            "A6,Lápiz,2,5,,0\n";
        ResultadoCsv resultado = CsvServicio.LeerCatalogo(CrearArchivo(datos));
        Assert.AreEqual(1, resultado.Validos.Count);
        Assert.AreEqual("A6", resultado.Validos[0].Codigo);
        CollectionAssert.AreEqual(new[] { "PrecioInvalido", "ExistenciaInvalida", "CsvTipoInvalido", "CodigoInvalido", "CsvColumnasInvalidas" }, resultado.Errores.Select(error => error.Clave).ToArray());
        CollectionAssert.AreEqual(new[] { 2, 3, 4, 5, 6 }, resultado.Errores.Select(error => error.Linea).ToArray());
    }

    /// <summary>
    /// comprueba que una comilla sin cerrar no oculta la siguiente fila valida
    /// </summary>
    [TestMethod]
    public void UnaComillaSinCerrarNoOcultaLaSiguienteFilaValida()
    {
        ResultadoCsv resultado = CsvServicio.LeerCatalogo(CrearArchivo(Encabezado + "A1,\"nombre sin cerrar,3,2,,0\nB1,Borrador,5,3,,0"));
        Assert.AreEqual(1, resultado.Errores.Count);
        Assert.AreEqual("CsvFormatoInvalido", resultado.Errores[0].Clave);
        Assert.AreEqual(2, resultado.Errores[0].Linea);
        Assert.AreEqual(1, resultado.Validos.Count);
        Assert.AreEqual("B1", resultado.Validos[0].Codigo);
        Assert.AreEqual(3, resultado.Validos[0].Linea);
    }

    /// <summary>
    /// comprueba que una comilla sin cerrar permite recuperar una fila con nombre entre comillas
    /// </summary>
    [TestMethod]
    public void UnaComillaSinCerrarPermiteRecuperarUnaFilaConNombreEntreComillas()
    {
        ResultadoCsv resultado = CsvServicio.LeerCatalogo(CrearArchivo(Encabezado + "A1,\"nombre sin cerrar,3,2,,0\nB1,\"Borrador blanco\",5,3,,0"));
        Assert.AreEqual(1, resultado.Errores.Count);
        Assert.AreEqual("B1", resultado.Validos.Single().Codigo);
    }

    /// <summary>
    /// comprueba que rechaza texto despues de cerrar comillas ycontinua leyendo
    /// </summary>
    [TestMethod]
    public void RechazaTextoDespuesDeCerrarComillasYContinuaLeyendo()
    {
        ResultadoCsv resultado = CsvServicio.LeerCatalogo(CrearArchivo(Encabezado + "A1,\"Lápiz\"incorrecto,3,2,,0\nB1,Borrador,5,3,,0"));
        Assert.AreEqual("CsvFormatoInvalido", resultado.Errores.Single().Clave);
        Assert.AreEqual("B1", resultado.Validos.Single().Codigo);
    }

    /// <summary>
    /// comprueba que rechaza un archivo con bytes que no forman texto utf8
    /// </summary>
    [TestMethod]
    public void RechazaUnArchivoConBytesQueNoFormanTextoUtf8()
    {
        string ruta = CrearArchivo("");
        File.WriteAllBytes(ruta, new byte[] { 0x43, 0x6F, 0x64, 0xFF, 0xFE, 0x0A });
        ResultadoCsv resultado = CsvServicio.LeerCatalogo(ruta);
        Assert.AreEqual(0, resultado.Validos.Count);
        Assert.AreEqual("CsvCodificacionInvalida", resultado.Errores.Single().Clave);
    }

    /// <summary>
    /// comprueba que rechaza un encabezado distinto al formato del catalogo
    /// </summary>
    [TestMethod]
    public void RechazaUnEncabezadoDistintoAlFormatoDelCatalogo()
    {
        ResultadoCsv resultado = CsvServicio.LeerCatalogo(CrearArchivo("Nombre,Codigo,Precio,Existencia,Ubicacion,EsServicio\nLápiz,A1,5,2,,0"));
        Assert.AreEqual(0, resultado.Validos.Count);
        Assert.AreEqual("CsvEncabezadoInvalido", resultado.Errores.Single().Clave);
    }

    /// <summary>
    /// comprueba que informa cuando el archivo esta vacio osolo tiene encabezado
    /// </summary>
    [TestMethod]
    public void InformaCuandoElArchivoEstaVacioOSoloTieneEncabezado()
    {
        Assert.AreEqual("CsvVacio", CsvServicio.LeerCatalogo(CrearArchivo("\n\n")).Errores.Single().Clave);
        Assert.AreEqual("CsvSinFilas", CsvServicio.LeerCatalogo(CrearArchivo(Encabezado)).Errores.Single().Clave);
    }

    /// <summary>
    /// comprueba que los numeros usan punto decimal aunque cambie la cultura
    /// </summary>
    [TestMethod]
    public void LosNumerosUsanPuntoDecimalAunqueCambieLaCultura()
    {
        CultureInfo anterior = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            ResultadoCsv resultado = CsvServicio.LeerCatalogo(CrearArchivo(Encabezado + "A1,Lápiz,12.50,2.50,,0\nA2,Lápiz,\"12,50\",1,,0\nA3,Lápiz,\"1,000.00\",1,,0\nA4,Lápiz,1e2,1,,0"));
            Assert.AreEqual(12.50m, resultado.Validos.Single().Precio);
            Assert.AreEqual(2.50m, resultado.Validos.Single().Existencia);
            Assert.AreEqual(3, resultado.Errores.Count);
            Assert.IsTrue(resultado.Errores.All(error => error.Clave == "PrecioInvalido"));
        }
        finally
        {
            CultureInfo.CurrentCulture = anterior;
        }
    }

    /// <summary>
    /// comprueba que rechaza cantidades fuera de limite ysobrantes de decimales
    /// </summary>
    [TestMethod]
    public void RechazaCantidadesFueraDeLimiteYSobrantesDeDecimales()
    {
        ResultadoCsv resultado = CsvServicio.LeerCatalogo(CrearArchivo(Encabezado + "A1,Lápiz,1.001,2,,0\nA2,Lápiz,2,9999999,,0\nA3,Lápiz,9999999,1,,0\nA4,Lápiz,2,1.001,,0"));
        Assert.AreEqual(0, resultado.Validos.Count);
        Assert.AreEqual(4, resultado.Errores.Count);
    }

    /// <summary>
    /// comprueba que los servicios no pueden importarse con stock
    /// </summary>
    [TestMethod]
    public void LosServiciosNoPuedenImportarseConStock()
    {
        ResultadoCsv resultado = CsvServicio.LeerCatalogo(CrearArchivo(Encabezado + "COP1,Copia,1.50,4,,true"));
        Assert.AreEqual(0, resultado.Validos.Count);
        Assert.AreEqual("CsvExistenciaServicio", resultado.Errores.Single().Clave);
    }

    /// <summary>
    /// comprueba que limpia los caracteres de control en los textos
    /// </summary>
    [TestMethod]
    public void LimpiaLosCaracteresDeControlEnLosTextos()
    {
        ResultadoCsv resultado = CsvServicio.LeerCatalogo(CrearArchivo(Encabezado + "A1,Lápiz\0rojo,3,2,A\t1,0\nA\0B,Lápiz,3,2,,0"));
        Assert.AreEqual("Lápiz rojo", resultado.Validos.Single().Nombre);
        Assert.AreEqual("A 1", resultado.Validos.Single().Ubicacion);
        Assert.AreEqual("CodigoInvalido", resultado.Errores.Single().Clave);
    }

    /// <summary>
    /// comprueba que informa un archivo inexistente sin exponer su ruta
    /// </summary>
    [TestMethod]
    public void InformaUnArchivoInexistenteSinExponerSuRuta()
    {
        string ruta = Path.Combine(AppContext.BaseDirectory, "csv_inexistente_" + Guid.NewGuid().ToString("N") + ".csv");
        ResultadoCsv resultado = CsvServicio.LeerCatalogo(ruta);
        Assert.AreEqual("CsvNoLegible", resultado.Errores.Single().Clave);
        Assert.AreEqual("", resultado.Errores[0].Codigo);
    }

    /// <summary>
    /// comprueba que exporta solo ordenes finalizadas yprotege los textos de formulas
    /// </summary>
    [TestMethod]
    public void ExportaSoloOrdenesFinalizadasYProtegeLosTextosDeFormulas()
    {
        string ruta = CrearArchivo("");
        List<OrdenServicio> ordenes = new List<OrdenServicio>
        {
            new OrdenServicio { Id = 1, Estado = "Pendiente", Total = 8 },
            new OrdenServicio { Id = 2, Estado = "Cancelada", Total = 8 },
            new OrdenServicio { Id = 3, Estado = "Finalizada", Inicio = new DateTime(2026, 1, 2, 10, 0, 0), Fin = new DateTime(2026, 1, 2, 11, 0, 0), Cliente = "\t=SUM(1,2)", Elemento = "+texto", Empleado = "@persona", Tipo = "-tipo", Subtotal = 10, Impuesto = 1.60m, Total = 11.60m },
            new OrdenServicio { Id = 4, Estado = "Finalizada", Cliente = "María, \"López\"", Empleado = "Ana\nLuz", Total = 5.50m }
        };
        int exportadas = CsvServicio.ExportarOrdenes(ruta, ordenes);
        string[] lineas = File.ReadAllLines(ruta);
        Assert.AreEqual(2, exportadas);
        Assert.AreEqual(3, lineas.Length);
        StringAssert.Contains(lineas[1], "\"'=SUM(1,2)\"");
        StringAssert.Contains(lineas[1], "\"'+texto\"");
        StringAssert.Contains(lineas[1], "\"'@persona\"");
        StringAssert.Contains(lineas[1], "\"'-tipo\"");
        StringAssert.Contains(lineas[1], "2026-01-02 10:00:00");
        StringAssert.Contains(lineas[1], ",10.00,0.00,1.60,11.60");
        StringAssert.Contains(lineas[2], "\"María, \"\"López\"\"\"");
        StringAssert.Contains(lineas[2], "\"Ana Luz\"");
        CollectionAssert.AreEqual(new byte[] { 0xEF, 0xBB, 0xBF }, File.ReadAllBytes(ruta).Take(3).ToArray());
    }

    /// <summary>
    /// comprueba que el repositorio rechaza duplicados antes de abrir la conexion
    /// </summary>
    [TestMethod]
    public void ElRepositorioRechazaDuplicadosAntesDeAbrirLaConexion()
    {
        CatalogoCsvRepositorio repositorio = new CatalogoCsvRepositorio("no se utiliza");
        List<FilaCatalogoCsv> filas = new List<FilaCatalogoCsv>
        {
            new FilaCatalogoCsv { Codigo = "A1", Nombre = "Lápiz", Precio = 5 },
            new FilaCatalogoCsv { Codigo = "a1", Nombre = "Lápiz", Precio = 6 }
        };
        ArgumentException error = Assert.ThrowsException<ArgumentException>(() => repositorio.Aplicar(filas));
        Assert.AreEqual("CsvCodigoRepetido", error.Message);
    }

    /// <summary>
    /// comprueba que el repositorio no abre la conexion si no hay filas validas
    /// </summary>
    [TestMethod]
    public void ElRepositorioNoAbreLaConexionSiNoHayFilasValidas()
    {
        CatalogoCsvRepositorio repositorio = new CatalogoCsvRepositorio("no se utiliza");
        ResultadoCsv resultado = new ResultadoCsv();
        Assert.AreSame(resultado, repositorio.Revisar(resultado));
        ArgumentException error = Assert.ThrowsException<ArgumentException>(() => repositorio.Aplicar(resultado.Validos));
        Assert.AreEqual("CsvSinFilas", error.Message);
    }

    /// <summary>
    /// crea archivo
    /// </summary>
    private string CrearArchivo(string texto)
    {
        string ruta = Path.Combine(AppContext.BaseDirectory, "csv_prueba_" + Guid.NewGuid().ToString("N") + ".csv");
        _archivos.Add(ruta);
        File.WriteAllText(ruta, texto, new UTF8Encoding(true));
        return ruta;
    }
}
