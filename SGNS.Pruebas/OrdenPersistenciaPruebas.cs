using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SGNS.Datos;
using SGNS.Dominio;
using SGNS.Servicios;

namespace SGNS.Pruebas;

/// <summary>
/// usa otra base para probar las reservas sin tocar la agenda de la aplicación
/// </summary>
[TestClass]
[DoNotParallelize]
public class OrdenPersistenciaPruebas
{
    private static string _cadena = "";
    private OrdenServicioGestion _servicio = null!;
    private PapeleriaServicio _catalogo = null!;
    private int _cliente;
    private int _elemento;
    private int _empleado;
    private int _articulo;

    /// <summary>
    /// prepara base
    /// </summary>
    [ClassInitialize]
    public static void PrepararBase(TestContext contexto)
    {
        DirectoryInfo? carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta != null && !File.Exists(Path.Combine(carpeta.FullName, "SGNS.Pruebas.csproj"))) carpeta = carpeta.Parent;
        Assert.IsNotNull(carpeta);
        BaseDatos datos = new BaseDatos(new ConfiguracionNegocio().CadenaConexion, Path.Combine(carpeta.FullName, "DatosAgendaPruebas"));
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
        PapeleriaRepositorio repositorio = new PapeleriaRepositorio(_cadena);
        _catalogo = new PapeleriaServicio(repositorio);
        _servicio = new OrdenServicioGestion(new OrdenRepositorio(_cadena), repositorio, new ConfiguracionNegocio());
        _empleado = _catalogo.GuardarEmpleado(new Empleado { Nombre="Prueba", Puesto="Mostrador" });
        _articulo = _catalogo.GuardarArticulo(new Articulo { Codigo="PRUEBA", Nombre="Cartulina", Precio=10, Existencia=100 });
        _cliente = _servicio.GuardarCliente(new Cliente { Nombre="Contacto de prueba", Telefono="4491234567" });
        _elemento = _servicio.GuardarElemento(new ElementoAtencion { ClienteId=_cliente, Nombre="Material de prueba" });
    }

    /// <summary>
    /// atiende la operación de orden
    /// </summary>
    private OrdenServicio Orden(int hora = 9)
    {
        OrdenServicio orden = new OrdenServicio { ClienteId=_cliente, ElementoId=_elemento, EmpleadoId=_empleado, Inicio=new DateTime(2030,1,15,hora,0,0), Fin=new DateTime(2030,1,15,hora+1,0,0), Diagnostico="Revisión de material" };
        orden.Detalles.Add(new DetalleOrden { ArticuloId=_articulo, Precio=10, Cantidad=2 });
        return orden;
    }

    /// <summary>
    /// comprueba que contactos ymateriales se pueden editar ydar de baja
    /// </summary>
    [TestMethod]
    public void ContactosYMaterialesSePuedenEditarYDarDeBaja()
    {
        _servicio.GuardarCliente(new Cliente { Id=_cliente, Nombre="Cambio O'Brien", Telefono="4491234567", Membresia=true });
        Assert.AreEqual(1, _servicio.BuscarClientes("O'Brien").Count);
        _servicio.GuardarElemento(new ElementoAtencion { Id=_elemento, ClienteId=_cliente, Nombre="Material actualizado" });
        Assert.AreEqual("Material actualizado", _servicio.BuscarElementos(_cliente)[0].Nombre);
        _servicio.BajaCliente(_cliente);
        Assert.AreEqual(0, _servicio.BuscarClientes("").Count);
        Assert.AreEqual(0, _servicio.BuscarElementos(_cliente).Count);
    }

    /// <summary>
    /// comprueba que guarda orden yreserva los insumos
    /// </summary>
    [TestMethod]
    public void GuardaOrdenYReservaLosInsumos()
    {
        int id = _servicio.GuardarOrden(Orden());
        Assert.AreEqual(98m, _catalogo.BuscarArticulos("PRUEBA")[0].Existencia);
        Assert.AreEqual("Pendiente", _servicio.BuscarOrdenes()[0].Estado);
        Assert.AreEqual(2m, _servicio.BuscarDetalle(id)[0].Cantidad);
    }

    /// <summary>
    /// comprueba que reprogramar no duplica el descuento de stock
    /// </summary>
    [TestMethod]
    public void ReprogramarNoDuplicaElDescuentoDeStock()
    {
        OrdenServicio orden = Orden();
        orden.Id = _servicio.GuardarOrden(orden);
        orden.Inicio = orden.Inicio.AddHours(1);
        orden.Fin = orden.Fin.AddHours(1);
        orden.Detalles[0].Cantidad = 5;
        _servicio.GuardarOrden(orden);
        Assert.AreEqual(95m, _catalogo.BuscarArticulos("PRUEBA")[0].Existencia);
        Assert.AreEqual(1, _servicio.BuscarOrdenes().Count);
    }

    /// <summary>
    /// comprueba que no permite solapamiento pero acepta citas contiguas
    /// </summary>
    [TestMethod]
    public void NoPermiteSolapamientoPeroAceptaCitasContiguas()
    {
        _servicio.GuardarOrden(Orden());
        Assert.ThrowsException<ArgumentException>(() => _servicio.GuardarOrden(Orden()));
        _servicio.GuardarOrden(Orden(10));
        Assert.AreEqual(2, _servicio.BuscarOrdenes().Count);
    }

    /// <summary>
    /// comprueba que cancelar devuelve stock yliberar horario
    /// </summary>
    [TestMethod]
    public void CancelarDevuelveStockYLiberarHorario()
    {
        int id = _servicio.GuardarOrden(Orden());
        _servicio.CambiarEstado(id, "Cancelada");
        Assert.ThrowsException<InvalidOperationException>(() => _servicio.CambiarEstado(id, "Cancelada"));
        Assert.AreEqual(100m, _catalogo.BuscarArticulos("PRUEBA")[0].Existencia);
        _servicio.GuardarOrden(Orden());
        Assert.AreEqual(2, _servicio.BuscarOrdenes().Count);
    }

    /// <summary>
    /// comprueba que finalizar no descuenta de nuevo ybloquea edicion
    /// </summary>
    [TestMethod]
    public void FinalizarNoDescuentaDeNuevoYBloqueaEdicion()
    {
        OrdenServicio orden = Orden();
        orden.Id = _servicio.GuardarOrden(orden);
        _servicio.CambiarEstado(orden.Id, "EnProceso");
        _servicio.CambiarEstado(orden.Id, "Finalizada");
        Assert.AreEqual(98m, _catalogo.BuscarArticulos("PRUEBA")[0].Existencia);
        Assert.ThrowsException<InvalidOperationException>(() => _servicio.GuardarOrden(orden));
    }

    /// <summary>
    /// comprueba que error de stock conserva la orden anterior
    /// </summary>
    [TestMethod]
    public void ErrorDeStockConservaLaOrdenAnterior()
    {
        OrdenServicio orden = Orden();
        orden.Id = _servicio.GuardarOrden(orden);
        orden.Detalles[0].Cantidad = 200;
        Assert.ThrowsException<InvalidOperationException>(() => _servicio.GuardarOrden(orden));
        Assert.AreEqual(98m, _catalogo.BuscarArticulos("PRUEBA")[0].Existencia);
        Assert.AreEqual(2m, _servicio.BuscarDetalle(orden.Id)[0].Cantidad);
    }

    /// <summary>
    /// comprueba que no acepta material de otro cliente
    /// </summary>
    [TestMethod]
    public void NoAceptaMaterialDeOtroCliente()
    {
        int otro = _servicio.GuardarCliente(new Cliente { Nombre="Otro contacto", Telefono="4497654321" });
        OrdenServicio orden = Orden();
        orden.ClienteId = otro;
        Assert.ThrowsException<InvalidOperationException>(() => _servicio.GuardarOrden(orden));
        Assert.AreEqual(0, _servicio.BuscarOrdenes().Count);
    }

    /// <summary>
    /// comprueba que no permite baja con ordenes activas
    /// </summary>
    [TestMethod]
    public void NoPermiteBajaConOrdenesActivas()
    {
        _servicio.GuardarOrden(Orden());
        Assert.ThrowsException<InvalidOperationException>(() => _servicio.BajaCliente(_cliente));
        Assert.ThrowsException<InvalidOperationException>(() => _servicio.BajaElemento(_elemento));
        Assert.ThrowsException<InvalidOperationException>(() => _catalogo.BajaEmpleado(_empleado));
    }

    /// <summary>
    /// dos conexiones intentan reservar el mismo horario
    /// </summary>
    [TestMethod]
    public async Task ReservasSimultaneasSoloGuardanUnaOrden()
    {
        OrdenServicio primera = Orden();
        OrdenServicio segunda = Orden();
        Task<bool> a = Task.Run(() => IntentarReserva(primera));
        Task<bool> b = Task.Run(() => IntentarReserva(segunda));
        bool[] resultados = await Task.WhenAll(a, b);
        Assert.AreNotEqual(resultados[0], resultados[1]);
        Assert.AreEqual(1, _servicio.BuscarOrdenes().Count);
    }

    /// <summary>
    /// atiende la operación de intentar reserva
    /// </summary>
    private bool IntentarReserva(OrdenServicio orden)
    {
        try { _servicio.GuardarOrden(orden); return true; }
        catch (ArgumentException error) when (error.Message == "HorarioOcupado") { return false; }
        catch (InvalidOperationException error) when (error.Message == "HorarioOcupado") { return false; }
    }
}
