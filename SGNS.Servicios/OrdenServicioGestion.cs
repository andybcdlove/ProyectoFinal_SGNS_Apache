using SGNS.Dominio;
using System.Net.Mail;

namespace SGNS.Servicios;

/// <summary>
/// valida los contactos y las órdenes antes de guardar sus datos
/// </summary>
public class OrdenServicioGestion
{
    private readonly IOrdenRepositorio _repositorio;
    private readonly IPapeleriaRepositorio _catalogo;
    private readonly ConfiguracionNegocio _configuracion;

    /// <summary>
    /// prepara orden servicio gestion con los datos necesarios
    /// </summary>
    public OrdenServicioGestion(IOrdenRepositorio repositorio, IPapeleriaRepositorio catalogo, ConfiguracionNegocio configuracion)
    {
        _repositorio = repositorio;
        _catalogo = catalogo;
        _configuracion = configuracion;
    }

    /// <summary>
    /// busca clientes activos por nombre o teléfono
    /// </summary>
    public List<Cliente> BuscarClientes(string texto) { return _repositorio.BuscarClientes(texto.Trim()); }
    /// <summary>
    /// obtiene los materiales activos del cliente seleccionado
    /// </summary>
    public List<ElementoAtencion> BuscarElementos(int clienteId) { return _repositorio.BuscarElementos(clienteId); }
    /// <summary>
    /// obtiene las órdenes con los datos de atención y sus importes
    /// </summary>
    public List<OrdenServicio> BuscarOrdenes() { return _repositorio.BuscarOrdenes(); }
    /// <summary>
    /// obtiene las partidas de la orden seleccionada
    /// </summary>
    public List<DetalleOrden> BuscarDetalle(int id) { return _repositorio.BuscarDetalle(id); }
    /// <summary>
    /// desactiva el registro de cliente conservando su historial
    /// </summary>
    public void BajaCliente(int id) { _repositorio.BajaCliente(id); }
    /// <summary>
    /// desactiva el registro de elemento conservando su historial
    /// </summary>
    public void BajaElemento(int id) { _repositorio.BajaElemento(id); }
    /// <summary>
    /// cambia estado
    /// </summary>
    public void CambiarEstado(int id, string estado)
    {
        if (estado != "EnProceso" && estado != "Finalizada" && estado != "Cancelada") throw new ArgumentException("EstatusInvalido");
        _repositorio.CambiarEstado(id, estado);
    }

    /// <summary>
    /// registra un cliente nuevo o actualiza sus datos
    /// </summary>
    public int GuardarCliente(Cliente cliente)
    {
        cliente.Nombre = cliente.Nombre.Trim();
        cliente.Telefono = cliente.Telefono.Trim();
        cliente.Correo = cliente.Correo.Trim();
        if (cliente.Nombre.Length == 0 || cliente.Nombre.Length > 100) throw new ArgumentException("NombreClienteInvalido");
        int digitos = 0;
        foreach (char letra in cliente.Telefono)
        {
            if (letra >= '0' && letra <= '9') digitos++;
            else if (letra != ' ' && letra != '+' && letra != '-' && letra != '(' && letra != ')') throw new ArgumentException("TelefonoInvalido");
        }
        if (digitos < 7 || digitos > 15 || cliente.Telefono.Length > 25) throw new ArgumentException("TelefonoInvalido");
        if (cliente.Correo.Length > 120 || (cliente.Correo != "" && (!MailAddress.TryCreate(cliente.Correo, out MailAddress? correo) || correo.Address != cliente.Correo)))
            throw new ArgumentException("CorreoInvalido");
        return _repositorio.GuardarCliente(cliente);
    }

    /// <summary>
    /// registra o actualiza un material vinculado con su cliente
    /// </summary>
    public int GuardarElemento(ElementoAtencion elemento)
    {
        elemento.Nombre = elemento.Nombre.Trim();
        elemento.Observaciones = elemento.Observaciones.Trim();
        if (elemento.ClienteId <= 0) throw new ArgumentException("ElegirCliente");
        if (elemento.Nombre.Length == 0 || elemento.Nombre.Length > 100 || elemento.Observaciones.Length > 500) throw new ArgumentException("ElementoInvalido");
        return _repositorio.GuardarElemento(elemento);
    }

    /// <summary>
    /// comprueba los datos actuales del catálogo antes de calcular los importes
    /// </summary>
    public int GuardarOrden(OrdenServicio orden)
    {
        if (orden.ClienteId <= 0 || orden.ElementoId <= 0) throw new ArgumentException("ElegirCliente");
        if (orden.EmpleadoId <= 0) throw new ArgumentException("ElegirEmpleado");
        string horario = AgendaServicio.ValidarHorario(orden.Inicio, orden.Fin, _configuracion);
        if (horario != "") throw new ArgumentException(horario);
        List<IntervaloAgenda> citas = new List<IntervaloAgenda>();
        foreach (OrdenServicio actual in _repositorio.BuscarOrdenes())
            if (actual.Estado == "Pendiente" || actual.Estado == "EnProceso") citas.Add(new IntervaloAgenda(actual.Id, actual.EmpleadoId, actual.Inicio, actual.Fin));
        if (AgendaServicio.HaySolapamiento(new IntervaloAgenda(orden.Id, orden.EmpleadoId, orden.Inicio, orden.Fin), citas)) throw new ArgumentException("HorarioOcupado");
        orden.Diagnostico = orden.Diagnostico.Trim();
        if (orden.Diagnostico.Length == 0 || orden.Diagnostico.Length > 500) throw new ArgumentException("DiagnosticoInvalido");
        if (orden.Detalles.Count == 0) throw new ArgumentException("VentaVacia");
        Cliente? cliente = null;
        foreach (Cliente actual in _repositorio.BuscarClientes("")) if (actual.Id == orden.ClienteId) cliente = actual;
        if (cliente == null) throw new ArgumentException("RegistroNoDisponible");
        List<Articulo> articulos = _catalogo.BuscarArticulos("");
        foreach (DetalleOrden detalle in orden.Detalles)
        {
            Articulo? articulo = null;
            foreach (Articulo actual in articulos) if (actual.Id == detalle.ArticuloId) articulo = actual;
            if (articulo == null) throw new ArgumentException("RegistroNoDisponible");
            if (articulo.Precio != detalle.Precio) throw new ArgumentException("PrecioCambio");
            detalle.EsServicio = articulo.EsServicio;
        }
        CalculoOrden.Calcular(orden, cliente.Membresia, _configuracion);
        return _repositorio.GuardarOrden(orden);
    }
}
