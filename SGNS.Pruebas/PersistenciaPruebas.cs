using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SGNS.Datos;
using SGNS.Dominio;
using SGNS.Servicios;

namespace SGNS.Pruebas;

/// <summary>
/// estas pruebas usan una base separada dentro del proyecto de pruebas
/// </summary>
[TestClass]
[DoNotParallelize]
public class PersistenciaPruebas
{
    private static string _cadena = "";
    private PapeleriaServicio _servicio = null!;
    private int _empleadoId;

    /// <summary>
    /// prepara base
    /// </summary>
    [ClassInitialize]
    public static void PrepararBase(TestContext contexto)
    {
        DirectoryInfo? carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta != null && !File.Exists(Path.Combine(carpeta.FullName, "SGNS.Pruebas.csproj"))) carpeta = carpeta.Parent;
        Assert.IsNotNull(carpeta);
        BaseDatos datos = new BaseDatos(new ConfiguracionNegocio().CadenaConexion, Path.Combine(carpeta.FullName, "DatosPruebas"));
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
        _servicio = new PapeleriaServicio(new PapeleriaRepositorio(_cadena));
        _empleadoId = _servicio.GuardarEmpleado(new Empleado { Nombre="Empleado de prueba", Puesto="Mostrador" });
    }

    /// <summary>
    /// atiende la operación de producto
    /// </summary>
    private Articulo Producto(string codigo = "A1", decimal stock = 10, bool servicio = false)
    {
        Articulo articulo = new Articulo { Codigo=codigo, Nombre="Artículo de prueba", Precio=5, Existencia=stock, EsServicio=servicio };
        articulo.Id = _servicio.GuardarArticulo(articulo);
        return articulo;
    }

    /// <summary>
    /// atiende la operación de venta
    /// </summary>
    private NotaVenta Venta(Articulo articulo, decimal cantidad = 2)
    {
        NotaVenta nota = new NotaVenta { EmpleadoId=_empleadoId, TasaImpuesto=0.16m };
        nota.Detalles.Add(new DetalleVenta { ArticuloId=articulo.Id, Cantidad=cantidad, Precio=articulo.Precio });
        return nota;
    }

    /// <summary>
    /// comprueba que guarda actualiza yda de baja un articulo
    /// </summary>
    [TestMethod]
    public void GuardaActualizaYDaDeBajaUnArticulo()
    {
        Articulo articulo = Producto();
        Assert.AreEqual(1, _servicio.BuscarArticulos("").Count);
        articulo.Nombre = "Lápiz O'Brien";
        articulo.Precio = 7;
        _servicio.GuardarArticulo(articulo);
        PapeleriaServicio nuevaConexion = new PapeleriaServicio(new PapeleriaRepositorio(_cadena));
        Assert.AreEqual("Lápiz O'Brien", nuevaConexion.BuscarArticulos("O'Brien")[0].Nombre);
        Assert.AreEqual(0, nuevaConexion.BuscarArticulos("' OR 1=1 --").Count);
        _servicio.BajaArticulo(articulo.Id);
        Assert.AreEqual(0, nuevaConexion.BuscarArticulos("").Count);
    }

    /// <summary>
    /// comprueba que venta descuenta productos pero no servicios
    /// </summary>
    [TestMethod]
    public void VentaDescuentaProductosPeroNoServicios()
    {
        Articulo articulo = Producto();
        Articulo copia = Producto("COPIA", 0, true);
        NotaVenta nota = Venta(articulo);
        nota.Detalles.Add(new DetalleVenta { ArticuloId=copia.Id, Cantidad=50, Precio=copia.Precio });
        int id = _servicio.GuardarVenta(nota);
        Assert.AreEqual(8m, _servicio.BuscarArticulos("A1")[0].Existencia);
        Assert.AreEqual(0m, _servicio.BuscarArticulos("COPIA")[0].Existencia);
        Assert.AreEqual(2, _servicio.BuscarDetalles(id).Count);
    }

    /// <summary>
    /// comprueba que venta sin stock revierte todos los cambios
    /// </summary>
    [TestMethod]
    public void VentaSinStockRevierteTodosLosCambios()
    {
        Articulo primero = Producto("A1");
        Articulo segundo = Producto("A2", 1);
        NotaVenta nota = Venta(primero);
        nota.Detalles.Add(new DetalleVenta { ArticuloId=segundo.Id, Cantidad=2, Precio=5 });
        Assert.ThrowsException<InvalidOperationException>(() => _servicio.GuardarVenta(nota));
        Assert.AreEqual(10m, _servicio.BuscarArticulos("A1")[0].Existencia);
        Assert.AreEqual(0, _servicio.BuscarNotas().Count);
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlCommand comando = new SqlCommand("SELECT COUNT(*) FROM dbo.DetallesVenta", conexion);
        Assert.AreEqual(0, Convert.ToInt32(comando.ExecuteScalar()));
    }

    /// <summary>
    /// comprueba que cobrar pendiente no descuenta dos veces
    /// </summary>
    [TestMethod]
    public void CobrarPendienteNoDescuentaDosVeces()
    {
        Articulo articulo = Producto();
        NotaVenta nota = Venta(articulo);
        nota.Estatus = "Pendiente";
        int id = _servicio.GuardarVenta(nota);
        _servicio.CambiarEstatus(id, "Cobrado");
        Assert.AreEqual(8m, _servicio.BuscarArticulos("A1")[0].Existencia);
        Assert.AreEqual("Cobrado", _servicio.BuscarNotas()[0].Estatus);
    }

    /// <summary>
    /// comprueba que cancelacion devuelve el stock solo una vez
    /// </summary>
    [TestMethod]
    public void CancelacionDevuelveElStockSoloUnaVez()
    {
        Articulo articulo = Producto();
        int id = _servicio.GuardarVenta(Venta(articulo));
        _servicio.CambiarEstatus(id, "Cancelado");
        Assert.ThrowsException<InvalidOperationException>(() => _servicio.CambiarEstatus(id, "Cancelado"));
        Assert.AreEqual(10m, _servicio.BuscarArticulos("A1")[0].Existencia);
    }

    /// <summary>
    /// comprueba que rechaza el precio viejo sin guardar la nota
    /// </summary>
    [TestMethod]
    public void RechazaElPrecioViejoSinGuardarLaNota()
    {
        Articulo articulo = Producto();
        NotaVenta nota = Venta(articulo);
        articulo.Precio = 8;
        _servicio.GuardarArticulo(articulo);
        Assert.ThrowsException<InvalidOperationException>(() => _servicio.GuardarVenta(nota));
        Assert.AreEqual(0, _servicio.BuscarNotas().Count);
        Assert.AreEqual(10m, _servicio.BuscarArticulos("A1")[0].Existencia);
    }

    /// <summary>
    /// comprueba que ajustes no permiten existencias negativas
    /// </summary>
    [TestMethod]
    public void AjustesNoPermitenExistenciasNegativas()
    {
        Articulo articulo = Producto();
        _servicio.AjustarExistencia(articulo.Id, 5, "entrada");
        Assert.ThrowsException<InvalidOperationException>(() => _servicio.AjustarExistencia(articulo.Id, -20, "salida"));
        Assert.AreEqual(15m, _servicio.BuscarArticulos("A1")[0].Existencia);
    }

    /// <summary>
    /// comprueba que empleado inactivo no puede registrar ventas
    /// </summary>
    [TestMethod]
    public void EmpleadoInactivoNoPuedeRegistrarVentas()
    {
        Articulo articulo = Producto();
        _servicio.BajaEmpleado(_empleadoId);
        Assert.ThrowsException<InvalidOperationException>(() => _servicio.GuardarVenta(Venta(articulo)));
        Assert.AreEqual(0, _servicio.BuscarNotas().Count);
    }
}
