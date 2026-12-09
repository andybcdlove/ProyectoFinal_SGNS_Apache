using Microsoft.VisualStudio.TestTools.UnitTesting;
using SGNS.Dominio;
using SGNS.Servicios;

namespace SGNS.Pruebas;

/// <summary>
/// comprueba precios finales y entradas que no deben aceptarse
/// </summary>
[TestClass]
public class CalculosPruebas
{
    /// <summary>
    /// comprueba que desglosa el impuesto sin aumentar el precio
    /// </summary>
    [TestMethod]
    public void DesglosaElImpuestoSinAumentarElPrecio()
    {
        NotaVenta nota = new NotaVenta { TasaImpuesto = 0.16m };
        nota.Detalles.Add(new DetalleVenta { ArticuloId=1, Cantidad=2, Precio=58 });
        PapeleriaServicio.CalcularTotales(nota);
        Assert.AreEqual(116m, nota.Total);
        Assert.AreEqual(100m, nota.Subtotal);
        Assert.AreEqual(16m, nota.Impuesto);
    }

    /// <summary>
    /// comprueba que permite cantidades fraccionarias
    /// </summary>
    [TestMethod]
    public void PermiteCantidadesFraccionarias()
    {
        NotaVenta nota = new NotaVenta { TasaImpuesto = 0.16m };
        nota.Detalles.Add(new DetalleVenta { ArticuloId=1, Cantidad=0.50m, Precio=7 });
        PapeleriaServicio.CalcularTotales(nota);
        Assert.AreEqual(3.50m, nota.Total);
        Assert.AreEqual(nota.Total, nota.Subtotal + nota.Impuesto);
    }

    /// <summary>
    /// comprueba que rechaza una cantidad negativa
    /// </summary>
    [TestMethod]
    public void RechazaUnaCantidadNegativa()
    {
        NotaVenta nota = new NotaVenta();
        nota.Detalles.Add(new DetalleVenta { ArticuloId=1, Cantidad=-1, Precio=7 });
        Assert.ThrowsException<ArgumentException>(() => PapeleriaServicio.CalcularTotales(nota));
    }

    /// <summary>
    /// comprueba que rechaza renglones duplicados
    /// </summary>
    [TestMethod]
    public void RechazaRenglonesDuplicados()
    {
        NotaVenta nota = new NotaVenta();
        nota.Detalles.Add(new DetalleVenta { ArticuloId=1, Cantidad=1, Precio=7 });
        nota.Detalles.Add(new DetalleVenta { ArticuloId=1, Cantidad=2, Precio=7 });
        Assert.ThrowsException<ArgumentException>(() => PapeleriaServicio.CalcularTotales(nota));
    }

    /// <summary>
    /// comprueba que rechaza precios con mas de dos decimales
    /// </summary>
    [TestMethod]
    public void RechazaPreciosConMasDeDosDecimales()
    {
        Articulo articulo = new Articulo { Codigo="A1", Nombre="Lápiz", Precio=1.001m };
        Assert.AreEqual("PrecioInvalido", PapeleriaServicio.ValidarArticulo(articulo));
    }

    /// <summary>
    /// comprueba que rechaza un horario invertido
    /// </summary>
    [TestMethod]
    public void RechazaUnHorarioInvertido()
    {
        ConfiguracionServicio servicio = new ConfiguracionServicio("archivo-no-utilizado.json");
        ConfiguracionNegocio datos = new ConfiguracionNegocio { HoraApertura="18:00", HoraCierre="09:00" };
        Assert.AreEqual("HorarioInvalido", servicio.Validar(datos));
    }

    /// <summary>
    /// comprueba que las traducciones no repiten claves
    /// </summary>
    [TestMethod]
    public void LasTraduccionesNoRepitenClaves()
    {
        IdiomaServicio idiomas = new IdiomaServicio();
        idiomas.Cambiar("en");
        Assert.AreEqual("New sale", idiomas.Obtener("Ventas"));
        idiomas.Cambiar("es");
        Assert.AreEqual("Registrar venta", idiomas.Obtener("Ventas"));
    }
}
