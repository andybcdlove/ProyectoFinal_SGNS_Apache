using SGNS.Dominio;

namespace SGNS.Servicios;

/// <summary>
/// valida la captura y prepara las notas antes de guardarlas
/// </summary>
public class PapeleriaServicio
{
    private readonly IPapeleriaRepositorio _repositorio;
    /// <summary>
    /// recibe el repositorio usado para validar y guardar las operaciones de venta
    /// </summary>
    public PapeleriaServicio(IPapeleriaRepositorio repositorio) { _repositorio = repositorio; }

    /// <summary>
    /// busca artículos activos por código o nombre
    /// </summary>
    public List<Articulo> BuscarArticulos(string texto) { return _repositorio.BuscarArticulos(texto.Trim()); }
    /// <summary>
    /// obtiene los empleados activos para asignar la atención
    /// </summary>
    public List<Empleado> BuscarEmpleados() { return _repositorio.BuscarEmpleados(); }
    /// <summary>
    /// obtiene las notas de venta con su empleado y estado de cobro
    /// </summary>
    public List<NotaVenta> BuscarNotas() { return _repositorio.BuscarNotas(); }
    /// <summary>
    /// obtiene las partidas de la nota de venta seleccionada
    /// </summary>
    public List<DetalleVenta> BuscarDetalles(int id) { return _repositorio.BuscarDetalles(id); }

    /// <summary>
    /// registra un artículo nuevo o actualiza sus datos del catálogo
    /// </summary>
    public int GuardarArticulo(Articulo articulo)
    {
        articulo.Codigo = articulo.Codigo.Trim();
        articulo.Nombre = articulo.Nombre.Trim();
        articulo.Ubicacion = articulo.Ubicacion.Trim();
        string error = ValidarArticulo(articulo);
        if (error != "") throw new ArgumentException(error);
        if (articulo.EsServicio) articulo.Existencia = 0;
        return _repositorio.GuardarArticulo(articulo);
    }

    /// <summary>
    /// valida articulo
    /// </summary>
    public static string ValidarArticulo(Articulo articulo)
    {
        if (string.IsNullOrWhiteSpace(articulo.Codigo) || articulo.Codigo.Length > 20) return "CodigoInvalido";
        foreach (char caracter in articulo.Codigo)
            if (!char.IsLetterOrDigit(caracter) && caracter != '-' && caracter != '_') return "CodigoInvalido";
        if (string.IsNullOrWhiteSpace(articulo.Nombre) || articulo.Nombre.Length > 100) return "NombreArticuloInvalido";
        if (articulo.Precio <= 0 || articulo.Precio > 999999.99m || decimal.Round(articulo.Precio, 2) != articulo.Precio) return "PrecioInvalido";
        if (articulo.Existencia < 0 || articulo.Existencia > 999999.99m || decimal.Round(articulo.Existencia, 2) != articulo.Existencia) return "ExistenciaInvalida";
        if (articulo.Ubicacion.Length > 20) return "UbicacionInvalida";
        return "";
    }

    /// <summary>
    /// los movimientos suman o restan unidades sin reemplazar el stock de otra venta
    /// </summary>
    public void AjustarExistencia(int id, decimal cantidad, string motivo)
    {
        if (id <= 0 || cantidad == 0 || Math.Abs(cantidad) > 999999.99m || decimal.Round(cantidad, 2) != cantidad) throw new ArgumentException("AjusteInvalido");
        if (string.IsNullOrWhiteSpace(motivo) || motivo.Trim().Length > 200) throw new ArgumentException("MotivoInvalido");
        _repositorio.AjustarExistencia(id, cantidad, motivo.Trim());
    }

    /// <summary>
    /// desactiva el registro de articulo conservando su historial
    /// </summary>
    public void BajaArticulo(int id) { _repositorio.BajaArticulo(id); }
    /// <summary>
    /// desactiva el registro de empleado conservando su historial
    /// </summary>
    public void BajaEmpleado(int id) { _repositorio.BajaEmpleado(id); }

    /// <summary>
    /// registra un empleado nuevo o actualiza sus datos
    /// </summary>
    public int GuardarEmpleado(Empleado empleado)
    {
        empleado.Nombre = empleado.Nombre.Trim();
        empleado.Puesto = empleado.Puesto.Trim();
        if (empleado.Nombre.Length == 0 || empleado.Nombre.Length > 100 || empleado.Puesto.Length == 0 || empleado.Puesto.Length > 50)
            throw new ArgumentException("EmpleadoInvalido");
        return _repositorio.GuardarEmpleado(empleado);
    }

    /// <summary>
    /// los precios del mostrador ya incluyen el impuesto y se desglosan sin cobrarlo otra vez
    /// </summary>
    public static void CalcularTotales(NotaVenta nota)
    {
        if (nota.TasaImpuesto < 0 || nota.TasaImpuesto > 1) throw new ArgumentException("PorcentajeInvalido");
        decimal total = 0;
        HashSet<int> articulos = new HashSet<int>();
        foreach (DetalleVenta detalle in nota.Detalles)
        {
            if (detalle.ArticuloId <= 0 || detalle.Cantidad <= 0 || detalle.Cantidad > 999999.99m || decimal.Round(detalle.Cantidad, 2) != detalle.Cantidad)
                throw new ArgumentException("CantidadInvalida");
            if (detalle.Precio <= 0 || detalle.Precio > 999999.99m || decimal.Round(detalle.Precio, 2) != detalle.Precio)
                throw new ArgumentException("PrecioInvalido");
            if (!articulos.Add(detalle.ArticuloId)) throw new ArgumentException("ArticuloRepetido");
            total += detalle.Importe;
        }
        nota.Total = total;
        nota.Subtotal = Math.Round(total / (1 + nota.TasaImpuesto), 2, MidpointRounding.AwayFromZero);
        nota.Impuesto = total - nota.Subtotal;
    }

    /// <summary>
    /// guarda la nota de venta y sus partidas con la salida de existencias correspondiente
    /// </summary>
    public int GuardarVenta(NotaVenta nota)
    {
        if (nota.EmpleadoId <= 0) throw new ArgumentException("ElegirEmpleado");
        if (nota.Detalles.Count == 0) throw new ArgumentException("VentaVacia");
        if (nota.Estatus != "Cobrado" && nota.Estatus != "Pendiente") throw new ArgumentException("EstatusInvalido");
        if (nota.Moneda != "MXN" && nota.Moneda != "USD") throw new ArgumentException("MonedaInvalida");
        CalcularTotales(nota);
        return _repositorio.GuardarVenta(nota);
    }

    /// <summary>
    /// cambia estatus
    /// </summary>
    public void CambiarEstatus(int id, string estatus)
    {
        if (estatus != "Cobrado" && estatus != "Cancelado") throw new ArgumentException("EstatusInvalido");
        _repositorio.CambiarEstatus(id, estatus);
    }
}
