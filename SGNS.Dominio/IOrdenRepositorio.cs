namespace SGNS.Dominio;

/// <summary>
/// reúne los datos y operaciones de iorden repositorio
/// </summary>
public interface IOrdenRepositorio
{
    /// <summary>
    /// busca clientes activos por nombre o teléfono
    /// </summary>
    List<Cliente> BuscarClientes(string texto);
    /// <summary>
    /// registra un cliente nuevo o actualiza sus datos
    /// </summary>
    int GuardarCliente(Cliente cliente);
    /// <summary>
    /// desactiva el registro de cliente conservando su historial
    /// </summary>
    void BajaCliente(int id);
    /// <summary>
    /// obtiene los materiales activos del cliente seleccionado
    /// </summary>
    List<ElementoAtencion> BuscarElementos(int clienteId);
    /// <summary>
    /// registra o actualiza un material vinculado con su cliente
    /// </summary>
    int GuardarElemento(ElementoAtencion elemento);
    /// <summary>
    /// desactiva el registro de elemento conservando su historial
    /// </summary>
    void BajaElemento(int id);
    /// <summary>
    /// obtiene las órdenes con los datos de atención y sus importes
    /// </summary>
    List<OrdenServicio> BuscarOrdenes();
    /// <summary>
    /// obtiene las partidas de la orden seleccionada
    /// </summary>
    List<DetalleOrden> BuscarDetalle(int ordenId);
    /// <summary>
    /// guarda la orden y sus partidas con la reserva de existencias correspondiente
    /// </summary>
    int GuardarOrden(OrdenServicio orden);
    /// <summary>
    /// cambia estado
    /// </summary>
    void CambiarEstado(int id, string estado);
}
