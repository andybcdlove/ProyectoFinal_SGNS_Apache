using SGNS.Dominio;

namespace SGNS.Servicios;

/// <summary>
/// cada tipo de atención decide cómo cobrar los servicios y los insumos
/// </summary>
public abstract class CalculoServicio
{
    /// <summary>
    /// define el cálculo que debe resolver cada tipo de atención
    /// </summary>
    public abstract decimal Calcular(decimal servicios, decimal insumos, ConfiguracionNegocio configuracion);
}

/// <summary>
/// calcula una atención con precios normales
/// </summary>
public class ServicioEstandar : CalculoServicio
{
    /// <summary>
    /// suma el costo de los servicios y de los insumos
    /// </summary>
    public override decimal Calcular(decimal servicios, decimal insumos, ConfiguracionNegocio configuracion)
    {
        return servicios + insumos;
    }
}

/// <summary>
/// calcula una atención con el recargo urgente configurado
/// </summary>
public class ServicioUrgente : CalculoServicio
{
    /// <summary>
    /// aplica el recargo urgente a los servicios y suma los insumos
    /// </summary>
    public override decimal Calcular(decimal servicios, decimal insumos, ConfiguracionNegocio configuracion)
    {
        return servicios * (1 + configuracion.RecargoUrgente) + insumos;
    }
}

/// <summary>
/// calcula una atención en garantía cobrando únicamente los insumos
/// </summary>
public class ServicioGarantia : CalculoServicio
{
    /// <summary>
    /// cobra los insumos sin cobrar los servicios cubiertos por garantía
    /// </summary>
    public override decimal Calcular(decimal servicios, decimal insumos, ConfiguracionNegocio configuracion)
    {
        return insumos;
    }
}

/// <summary>
/// combina el tipo de servicio con descuentos por volumen y membresía
/// </summary>
public static class CalculoOrden
{
    /// <summary>
    /// valida las partidas y aplica el tipo de servicio, los descuentos y el impuesto
    /// </summary>
    public static void Calcular(OrdenServicio orden, bool membresia, ConfiguracionNegocio configuracion)
    {
        decimal servicios = 0;
        decimal insumos = 0;
        decimal cantidad = 0;
        HashSet<int> codigos = new HashSet<int>();
        foreach (DetalleOrden detalle in orden.Detalles)
        {
            if (detalle.ArticuloId <= 0 || detalle.Cantidad <= 0 || detalle.Cantidad > 999999.99m || decimal.Round(detalle.Cantidad, 2) != detalle.Cantidad)
                throw new ArgumentException("CantidadInvalida");
            if (detalle.Precio <= 0 || detalle.Precio > 999999.99m || decimal.Round(detalle.Precio, 2) != detalle.Precio) throw new ArgumentException("PrecioInvalido");
            if (!codigos.Add(detalle.ArticuloId)) throw new ArgumentException("ArticuloRepetido");
            if (detalle.EsServicio) servicios += detalle.Importe;
            else insumos += detalle.Importe;
            cantidad += detalle.Cantidad;
        }
        CalculoServicio calculo;
        if (orden.Tipo == "Estandar") calculo = new ServicioEstandar();
        else if (orden.Tipo == "Urgente") calculo = new ServicioUrgente();
        else if (orden.Tipo == "Garantia") calculo = new ServicioGarantia();
        else throw new ArgumentException("TipoInvalido");
        decimal baseCobro = Math.Round(calculo.Calcular(servicios, insumos, configuracion), 2, MidpointRounding.AwayFromZero);
        decimal tasaVolumen = 0;
        if (cantidad >= 500) tasaVolumen = 0.10m;
        else if (cantidad >= 100) tasaVolumen = 0.05m;
        decimal total = baseCobro * (1 - tasaVolumen);
        if (membresia) total *= 1 - configuracion.DescuentoMembresia;
        orden.Total = Math.Round(total, 2, MidpointRounding.AwayFromZero);
        orden.Descuento = baseCobro - orden.Total;
        orden.TasaImpuesto = configuracion.TasaImpuesto;
        orden.Moneda = configuracion.Moneda;
        orden.Subtotal = Math.Round(orden.Total / (1 + orden.TasaImpuesto), 2, MidpointRounding.AwayFromZero);
        orden.Impuesto = orden.Total - orden.Subtotal;
    }
}
