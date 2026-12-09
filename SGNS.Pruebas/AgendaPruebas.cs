using Microsoft.VisualStudio.TestTools.UnitTesting;
using SGNS.Dominio;
using SGNS.Servicios;

namespace SGNS.Pruebas;

/// <summary>
/// reúne los datos y operaciones de agenda pruebas
/// </summary>
[TestClass]
public class AgendaPruebas
{
    /// <summary>
    /// atiende la operación de hora
    /// </summary>
    private static DateTime Hora(int hora, int minuto = 0) { return new DateTime(2030, 1, 15, hora, minuto, 0); }

    /// <summary>
    /// comprueba que acepta intervalos contiguos
    /// </summary>
    [TestMethod]
    public void AceptaIntervalosContiguos()
    {
        List<IntervaloAgenda> citas = new List<IntervaloAgenda> { new IntervaloAgenda(1, 1, Hora(9), Hora(10)) };
        Assert.IsFalse(AgendaServicio.HaySolapamiento(new IntervaloAgenda(0, 1, Hora(10), Hora(11)), citas));
    }

    /// <summary>
    /// comprueba que rechaza intervalos contenidos
    /// </summary>
    [TestMethod]
    public void RechazaIntervalosContenidos()
    {
        List<IntervaloAgenda> citas = new List<IntervaloAgenda> { new IntervaloAgenda(1, 1, Hora(9), Hora(11)) };
        Assert.IsTrue(AgendaServicio.HaySolapamiento(new IntervaloAgenda(0, 1, Hora(9, 30), Hora(10)), citas));
    }

    /// <summary>
    /// comprueba que ignora la misma orden yotro empleado
    /// </summary>
    [TestMethod]
    public void IgnoraLaMismaOrdenYOtroEmpleado()
    {
        List<IntervaloAgenda> citas = new List<IntervaloAgenda> { new IntervaloAgenda(1, 1, Hora(9), Hora(11)), new IntervaloAgenda(2, 2, Hora(9), Hora(11)) };
        Assert.IsFalse(AgendaServicio.HaySolapamiento(new IntervaloAgenda(1, 1, Hora(9), Hora(11)), citas));
    }

    /// <summary>
    /// comprueba que rechaza horas fuera de atencion
    /// </summary>
    [TestMethod]
    public void RechazaHorasFueraDeAtencion()
    {
        Assert.AreEqual("FueraHorario", AgendaServicio.ValidarHorario(Hora(8), Hora(10), new ConfiguracionNegocio()));
        Assert.AreEqual("IntervaloInvalido", AgendaServicio.ValidarHorario(Hora(10), Hora(10), new ConfiguracionNegocio()));
    }

    /// <summary>
    /// atiende la operación de orden
    /// </summary>
    private static OrdenServicio Orden(string tipo, decimal cantidad)
    {
        OrdenServicio orden = new OrdenServicio { Tipo=tipo };
        orden.Detalles.Add(new DetalleOrden { ArticuloId=1, Precio=1, Cantidad=cantidad, EsServicio=true });
        return orden;
    }

    /// <summary>
    /// comprueba que descuentos respetan los escalones
    /// </summary>
    [TestMethod]
    public void DescuentosRespetanLosEscalones()
    {
        OrdenServicio orden = Orden("Estandar", 99);
        CalculoOrden.Calcular(orden, false, new ConfiguracionNegocio());
        Assert.AreEqual(99m, orden.Total);
        orden.Detalles[0].Cantidad = 100;
        CalculoOrden.Calcular(orden, false, new ConfiguracionNegocio());
        Assert.AreEqual(95m, orden.Total);
        orden.Detalles[0].Cantidad = 500;
        CalculoOrden.Calcular(orden, false, new ConfiguracionNegocio());
        Assert.AreEqual(450m, orden.Total);
    }

    /// <summary>
    /// comprueba que urgente combina recargo ydescuentos
    /// </summary>
    [TestMethod]
    public void UrgenteCombinaRecargoYDescuentos()
    {
        OrdenServicio orden = Orden("Urgente", 100);
        CalculoOrden.Calcular(orden, true, new ConfiguracionNegocio());
        Assert.AreEqual(112.81m, orden.Total);
        Assert.AreEqual(12.19m, orden.Descuento);
        Assert.AreEqual(orden.Total, orden.Subtotal + orden.Impuesto);
    }

    /// <summary>
    /// comprueba que garantia cobra solo los insumos
    /// </summary>
    [TestMethod]
    public void GarantiaCobraSoloLosInsumos()
    {
        OrdenServicio orden = Orden("Garantia", 1);
        orden.Detalles.Add(new DetalleOrden { ArticuloId=2, Cantidad=2, Precio=10, EsServicio=false });
        CalculoOrden.Calcular(orden, false, new ConfiguracionNegocio());
        Assert.AreEqual(20m, orden.Total);
    }

    /// <summary>
    /// comprueba que usa el recargo configurado
    /// </summary>
    [TestMethod]
    public void UsaElRecargoConfigurado()
    {
        OrdenServicio orden = Orden("Urgente", 10);
        CalculoOrden.Calcular(orden, false, new ConfiguracionNegocio { RecargoUrgente=0.50m });
        Assert.AreEqual(15m, orden.Total);
    }
}
