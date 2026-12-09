namespace SGNS.Dominio;

/// <summary>
/// separa las operaciones del negocio de las consultas sql
/// </summary>
public interface IPapeleriaRepositorio
{
    /// <summary>
    /// busca artículos activos por código o nombre
    /// </summary>
    List<Articulo> BuscarArticulos(string texto);
    /// <summary>
    /// registra un artículo nuevo o actualiza sus datos del catálogo
    /// </summary>
    int GuardarArticulo(Articulo articulo);
    /// <summary>
    /// atiende la operación de ajustar existencia
    /// </summary>
    void AjustarExistencia(int id, decimal cantidad, string motivo);
    /// <summary>
    /// desactiva el registro de articulo conservando su historial
    /// </summary>
    void BajaArticulo(int id);
    /// <summary>
    /// obtiene los empleados activos para asignar la atención
    /// </summary>
    List<Empleado> BuscarEmpleados();
    /// <summary>
    /// registra un empleado nuevo o actualiza sus datos
    /// </summary>
    int GuardarEmpleado(Empleado empleado);
    /// <summary>
    /// desactiva el registro de empleado conservando su historial
    /// </summary>
    void BajaEmpleado(int id);
    /// <summary>
    /// guarda la nota de venta y sus partidas con la salida de existencias correspondiente
    /// </summary>
    int GuardarVenta(NotaVenta nota);
    /// <summary>
    /// obtiene las notas de venta con su empleado y estado de cobro
    /// </summary>
    List<NotaVenta> BuscarNotas();
    /// <summary>
    /// obtiene las partidas de la nota de venta seleccionada
    /// </summary>
    List<DetalleVenta> BuscarDetalles(int notaId);
    /// <summary>
    /// cambia estatus
    /// </summary>
    void CambiarEstatus(int notaId, string estatus);
}
