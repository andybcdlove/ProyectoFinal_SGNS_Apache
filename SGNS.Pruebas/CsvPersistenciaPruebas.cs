using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SGNS.Datos;
using SGNS.Dominio;
using SGNS.Servicios;

namespace SGNS.Pruebas;

/// <summary>
/// usa una base separada para comprobar la importación sin modificar el catálogo del negocio
/// </summary>
[TestClass]
[DoNotParallelize]
public class CsvPersistenciaPruebas
{
    private static string _cadena = "";
    private static string _carpeta = "";
    private CatalogoCsvRepositorio _importador = null!;
    private PapeleriaServicio _catalogo = null!;

    /// <summary>
    /// prepara base
    /// </summary>
    [ClassInitialize]
    public static void PrepararBase(TestContext contexto)
    {
        DirectoryInfo? carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta != null && !File.Exists(Path.Combine(carpeta.FullName, "SGNS.Pruebas.csproj"))) carpeta = carpeta.Parent;
        Assert.IsNotNull(carpeta);
        _carpeta = Path.Combine(carpeta.FullName, "DatosCsvPruebas");
        BaseDatos datos = new BaseDatos(new ConfiguracionNegocio().CadenaConexion, _carpeta);
        datos.Inicializar();
        _cadena = datos.CadenaConexion;
    }

    /// <summary>
    /// prepara caso
    /// </summary>
    [TestInitialize]
    public void PrepararCaso()
    {
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlCommand limpiar = new SqlCommand("DELETE FROM dbo.DetallesOrden; DELETE FROM dbo.Ordenes; DELETE FROM dbo.Elementos; DELETE FROM dbo.Clientes; DELETE FROM dbo.MovimientosStock; DELETE FROM dbo.DetallesVenta; DELETE FROM dbo.NotasVenta; DELETE FROM dbo.Articulos; DELETE FROM dbo.Empleados", conexion);
        limpiar.ExecuteNonQuery();
        _catalogo = new PapeleriaServicio(new PapeleriaRepositorio(_cadena));
        _importador = new CatalogoCsvRepositorio(_cadena);
    }

    /// <summary>
    /// atiende la operación de fila
    /// </summary>
    private static FilaCatalogoCsv Fila(string codigo, int linea = 2)
    {
        return new FilaCatalogoCsv { Linea=linea, Codigo=codigo, Nombre="Cartulina", Precio=12.50m, Existencia=20, Ubicacion="A1" };
    }

    /// <summary>
    /// comprueba que importa productos yservicios con datos parametrizados
    /// </summary>
    [TestMethod]
    public void ImportaProductosYServiciosConDatosParametrizados()
    {
        FilaCatalogoCsv producto = Fila("CARTULINA");
        producto.Nombre = "Cartulina O'Brien";
        FilaCatalogoCsv servicio = Fila("COPIA", 3);
        servicio.Nombre = "Copia blanco y negro";
        servicio.Precio = 1.50m;
        servicio.Existencia = 0;
        servicio.EsServicio = true;

        ResultadoImportacionCsv resultado = _importador.Aplicar(new[] { producto, servicio });

        Assert.AreEqual(2, resultado.Insertados);
        Assert.AreEqual(0, resultado.Actualizados);
        Assert.AreEqual(2, _catalogo.BuscarArticulos("").Count);
        Assert.AreEqual("Cartulina O'Brien", _catalogo.BuscarArticulos("CARTULINA")[0].Nombre);
        Assert.AreEqual(20m, _catalogo.BuscarArticulos("CARTULINA")[0].Existencia);
        Assert.IsTrue(_catalogo.BuscarArticulos("COPIA")[0].EsServicio);
    }

    /// <summary>
    /// comprueba que actualizar catalogo conserva el stock actual
    /// </summary>
    [TestMethod]
    public void ActualizarCatalogoConservaElStockActual()
    {
        int id = _catalogo.GuardarArticulo(new Articulo { Codigo="LAPIZ", Nombre="Lápiz", Precio=5, Existencia=10 });
        _catalogo.AjustarExistencia(id, -3, "salida de prueba");
        FilaCatalogoCsv fila = Fila("LAPIZ");
        fila.Nombre = "Lápiz de grafito";
        fila.Precio = 6;
        fila.Existencia = 900;
        fila.Ubicacion = "B2";

        ResultadoImportacionCsv resultado = _importador.Aplicar(new[] { fila });
        Articulo guardado = _catalogo.BuscarArticulos("LAPIZ")[0];

        Assert.AreEqual(0, resultado.Insertados);
        Assert.AreEqual(1, resultado.Actualizados);
        Assert.AreEqual(id, guardado.Id);
        Assert.AreEqual(7m, guardado.Existencia);
        Assert.AreEqual(6m, guardado.Precio);
        Assert.AreEqual("Lápiz de grafito", guardado.Nombre);
        Assert.AreEqual("B2", guardado.Ubicacion);
    }

    /// <summary>
    /// comprueba que revision excluye bajas ycambios de tipo con su linea
    /// </summary>
    [TestMethod]
    public void RevisionExcluyeBajasYCambiosDeTipoConSuLinea()
    {
        int baja = _catalogo.GuardarArticulo(new Articulo { Codigo="BAJA", Nombre="Artículo retirado", Precio=3 });
        _catalogo.BajaArticulo(baja);
        _catalogo.GuardarArticulo(new Articulo { Codigo="COPIA", Nombre="Copia", Precio=1.50m, EsServicio=true });
        ResultadoCsv lectura = new ResultadoCsv();
        lectura.Validos.Add(Fila("BAJA", 2));
        lectura.Validos.Add(Fila("COPIA", 3));
        lectura.Validos.Add(Fila("NUEVO", 4));

        ResultadoCsv revision = _importador.Revisar(lectura);

        Assert.AreEqual(1, revision.Validos.Count);
        Assert.AreEqual("NUEVO", revision.Validos[0].Codigo);
        Assert.AreEqual(2, revision.Errores.Count);
        Assert.IsTrue(revision.Errores.Any(error => error.Linea == 2 && error.Clave == "CsvArticuloInactivo"));
        Assert.IsTrue(revision.Errores.Any(error => error.Linea == 3 && error.Clave == "CsvTipoDistinto"));
        Assert.AreEqual(1, _catalogo.BuscarArticulos("").Count);
    }

    /// <summary>
    /// una baja posterior a la revisión debe deshacer también las filas anteriores del lote
    /// </summary>
    [TestMethod]
    public void ConflictoAlGuardarRevierteTodoElLote()
    {
        _catalogo.GuardarArticulo(new Articulo { Codigo="EXISTENTE", Nombre="Nombre original", Precio=5, Existencia=8 });
        int baja = _catalogo.GuardarArticulo(new Articulo { Codigo="RETIRADO", Nombre="Retirado", Precio=3 });
        ResultadoCsv lectura = new ResultadoCsv();
        lectura.Validos.Add(Fila("EXISTENTE", 2));
        lectura.Validos.Add(Fila("NUEVO", 3));
        lectura.Validos.Add(Fila("RETIRADO", 4));
        ResultadoCsv revision = _importador.Revisar(lectura);
        Assert.AreEqual(3, revision.Validos.Count);
        _catalogo.BajaArticulo(baja);

        InvalidOperationException error = Assert.ThrowsException<InvalidOperationException>(() => _importador.Aplicar(revision.Validos));

        Assert.AreEqual("CsvArticuloInactivo", error.Message);
        Assert.AreEqual(0, _catalogo.BuscarArticulos("NUEVO").Count);
        Articulo existente = _catalogo.BuscarArticulos("EXISTENTE")[0];
        Assert.AreEqual("Nombre original", existente.Nombre);
        Assert.AreEqual(5m, existente.Precio);
        Assert.AreEqual(8m, existente.Existencia);
    }

    /// <summary>
    /// comprueba que solo importa las filas validas del archivo
    /// </summary>
    [TestMethod]
    public void SoloImportaLasFilasValidasDelArchivo()
    {
        string ruta = Path.Combine(_carpeta, "catalogo_prueba.csv");
        File.WriteAllText(ruta, "Codigo,Nombre,Precio,Existencia,Ubicacion,EsServicio\nVAL001,Cuaderno,25.50,8,A1,false\nMAL001,Tijeras,incorrecto,4,A2,false\nVAL002,Copia,1.50,0,Mostrador,true\n");
        ResultadoCsv lectura = CsvServicio.LeerCatalogo(ruta);
        ResultadoCsv revision = _importador.Revisar(lectura);

        ResultadoImportacionCsv resultado = _importador.Aplicar(revision.Validos);

        Assert.AreEqual(2, resultado.Insertados);
        Assert.AreEqual(1, revision.Errores.Count);
        Assert.AreEqual(3, revision.Errores[0].Linea);
        Assert.AreEqual(0, _catalogo.BuscarArticulos("MAL001").Count);
        Assert.AreEqual(2, _catalogo.BuscarArticulos("").Count);
    }

    /// <summary>
    /// comprueba que rechaza codigos repetidos aunque cambien las mayusculas
    /// </summary>
    [TestMethod]
    public void RechazaCodigosRepetidosAunqueCambienLasMayusculas()
    {
        FilaCatalogoCsv primera = Fila("LAPIZ", 2);
        FilaCatalogoCsv repetida = Fila("lapiz", 3);

        ArgumentException error = Assert.ThrowsException<ArgumentException>(() => _importador.Aplicar(new[] { primera, repetida }));

        Assert.AreEqual("CsvCodigoRepetido", error.Message);
        Assert.AreEqual(0, _catalogo.BuscarArticulos("").Count);
    }
}
