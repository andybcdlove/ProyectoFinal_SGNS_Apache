using Microsoft.Data.SqlClient;
using SGNS.Dominio;
using System.Data;

namespace SGNS.Datos;

/// <summary>
/// guarda clientes y órdenes con sus materiales y horarios
/// </summary>
public class OrdenRepositorio : IOrdenRepositorio
{
    private readonly string _cadena;
    /// <summary>
    /// recibe la cadena de conexión para consultar clientes y órdenes
    /// </summary>
    public OrdenRepositorio(string cadena) { _cadena = cadena; }

    /// <summary>
    /// busca clientes activos por nombre o teléfono
    /// </summary>
    public List<Cliente> BuscarClientes(string texto)
    {
        List<Cliente> lista = new List<Cliente>();
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlCommand comando = new SqlCommand("SELECT Id,Nombre,Telefono,Correo,Membresia FROM dbo.Clientes WHERE Activo=1 AND (@texto=N'' OR CHARINDEX(@texto,Nombre)>0 OR CHARINDEX(@texto,Telefono)>0) ORDER BY Nombre", conexion);
        comando.Parameters.AddWithValue("@texto", texto);
        using SqlDataReader lector = comando.ExecuteReader();
        while (lector.Read()) lista.Add(new Cliente { Id=lector.GetInt32(0), Nombre=lector.GetString(1), Telefono=lector.GetString(2), Correo=lector.GetString(3), Membresia=lector.GetBoolean(4) });
        return lista;
    }

    /// <summary>
    /// registra un cliente nuevo o actualiza sus datos
    /// </summary>
    public int GuardarCliente(Cliente cliente)
    {
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        string sql = "INSERT INTO dbo.Clientes (Nombre,Telefono,Correo,Membresia) OUTPUT INSERTED.Id VALUES (@nombre,@telefono,@correo,@membresia)";
        if (cliente.Id > 0) sql = "UPDATE dbo.Clientes SET Nombre=@nombre,Telefono=@telefono,Correo=@correo,Membresia=@membresia OUTPUT INSERTED.Id WHERE Id=@id AND Activo=1";
        using SqlCommand comando = new SqlCommand(sql, conexion);
        comando.Parameters.AddWithValue("@id", cliente.Id);
        comando.Parameters.AddWithValue("@nombre", cliente.Nombre);
        comando.Parameters.AddWithValue("@telefono", cliente.Telefono);
        comando.Parameters.AddWithValue("@correo", cliente.Correo);
        comando.Parameters.AddWithValue("@membresia", cliente.Membresia);
        object? id = comando.ExecuteScalar();
        if (id == null) throw new InvalidOperationException("RegistroNoDisponible");
        return Convert.ToInt32(id);
    }

    /// <summary>
    /// desactiva el registro de cliente conservando su historial
    /// </summary>
    public void BajaCliente(int id)
    {
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlTransaction transaccion = conexion.BeginTransaction();
        BloquearAgenda(conexion, transaccion);
        using SqlCommand pendientes = new SqlCommand("SELECT COUNT(*) FROM dbo.Ordenes WHERE ClienteId=@id AND Estado IN ('Pendiente','EnProceso')", conexion, transaccion);
        pendientes.Parameters.AddWithValue("@id", id);
        if (Convert.ToInt32(pendientes.ExecuteScalar()) > 0) throw new InvalidOperationException("TieneOrdenesActivas");
        using SqlCommand comando = new SqlCommand("UPDATE dbo.Clientes SET Activo=0 WHERE Id=@id AND Activo=1; UPDATE dbo.Elementos SET Activo=0 WHERE ClienteId=@id", conexion, transaccion);
        comando.Parameters.AddWithValue("@id", id);
        if (comando.ExecuteNonQuery() == 0) throw new InvalidOperationException("RegistroNoDisponible");
        transaccion.Commit();
    }

    /// <summary>
    /// obtiene los materiales activos del cliente seleccionado
    /// </summary>
    public List<ElementoAtencion> BuscarElementos(int clienteId)
    {
        List<ElementoAtencion> lista = new List<ElementoAtencion>();
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlCommand comando = new SqlCommand("SELECT e.Id,e.Nombre,e.Observaciones FROM dbo.Elementos e JOIN dbo.Clientes c ON c.Id=e.ClienteId WHERE e.ClienteId=@cliente AND e.Activo=1 AND c.Activo=1 ORDER BY e.Nombre", conexion);
        comando.Parameters.AddWithValue("@cliente", clienteId);
        using SqlDataReader lector = comando.ExecuteReader();
        while (lector.Read()) lista.Add(new ElementoAtencion { Id=lector.GetInt32(0), ClienteId=clienteId, Nombre=lector.GetString(1), Observaciones=lector.GetString(2) });
        return lista;
    }

    /// <summary>
    /// registra o actualiza un material vinculado con su cliente
    /// </summary>
    public int GuardarElemento(ElementoAtencion elemento)
    {
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlTransaction transaccion = conexion.BeginTransaction();
        BloquearAgenda(conexion, transaccion);
        using SqlCommand cliente = new SqlCommand("SELECT Id FROM dbo.Clientes WHERE Id=@id AND Activo=1", conexion, transaccion);
        cliente.Parameters.AddWithValue("@id", elemento.ClienteId);
        if (cliente.ExecuteScalar() == null) throw new InvalidOperationException("RegistroNoDisponible");
        string sql = "INSERT INTO dbo.Elementos (ClienteId,Nombre,Observaciones) OUTPUT INSERTED.Id VALUES (@cliente,@nombre,@observaciones)";
        if (elemento.Id > 0) sql = "UPDATE dbo.Elementos SET Nombre=@nombre,Observaciones=@observaciones OUTPUT INSERTED.Id WHERE Id=@id AND ClienteId=@cliente AND Activo=1";
        using SqlCommand comando = new SqlCommand(sql, conexion, transaccion);
        comando.Parameters.AddWithValue("@id", elemento.Id);
        comando.Parameters.AddWithValue("@cliente", elemento.ClienteId);
        comando.Parameters.AddWithValue("@nombre", elemento.Nombre);
        comando.Parameters.AddWithValue("@observaciones", elemento.Observaciones);
        object? id = comando.ExecuteScalar();
        if (id == null) throw new InvalidOperationException("RegistroNoDisponible");
        transaccion.Commit();
        return Convert.ToInt32(id);
    }

    /// <summary>
    /// desactiva el registro de elemento conservando su historial
    /// </summary>
    public void BajaElemento(int id)
    {
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlTransaction transaccion = conexion.BeginTransaction();
        BloquearAgenda(conexion, transaccion);
        using SqlCommand pendientes = new SqlCommand("SELECT COUNT(*) FROM dbo.Ordenes WHERE ElementoId=@id AND Estado IN ('Pendiente','EnProceso')", conexion, transaccion);
        pendientes.Parameters.AddWithValue("@id", id);
        if (Convert.ToInt32(pendientes.ExecuteScalar()) > 0) throw new InvalidOperationException("TieneOrdenesActivas");
        using SqlCommand comando = new SqlCommand("UPDATE dbo.Elementos SET Activo=0 WHERE Id=@id AND Activo=1", conexion, transaccion);
        comando.Parameters.AddWithValue("@id", id);
        if (comando.ExecuteNonQuery() != 1) throw new InvalidOperationException("RegistroNoDisponible");
        transaccion.Commit();
    }

    /// <summary>
    /// obtiene las órdenes con los datos de atención y sus importes
    /// </summary>
    public List<OrdenServicio> BuscarOrdenes()
    {
        List<OrdenServicio> lista = new List<OrdenServicio>();
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlCommand comando = new SqlCommand("SELECT o.Id,o.ClienteId,o.ElementoId,o.EmpleadoId,c.Nombre,m.Nombre,e.Nombre,o.Inicio,o.Fin,o.Diagnostico,o.Tipo,o.Estado,o.Moneda,o.TasaImpuesto,o.Descuento,o.Subtotal,o.Impuesto,o.Total FROM dbo.Ordenes o JOIN dbo.Clientes c ON c.Id=o.ClienteId JOIN dbo.Elementos m ON m.Id=o.ElementoId JOIN dbo.Empleados e ON e.Id=o.EmpleadoId ORDER BY o.Inicio DESC,o.Id DESC", conexion);
        using SqlDataReader lector = comando.ExecuteReader();
        while (lector.Read())
            lista.Add(new OrdenServicio { Id=lector.GetInt32(0), ClienteId=lector.GetInt32(1), ElementoId=lector.GetInt32(2), EmpleadoId=lector.GetInt32(3), Cliente=lector.GetString(4), Elemento=lector.GetString(5), Empleado=lector.GetString(6), Inicio=lector.GetDateTime(7), Fin=lector.GetDateTime(8), Diagnostico=lector.GetString(9), Tipo=lector.GetString(10), Estado=lector.GetString(11), Moneda=lector.GetString(12), TasaImpuesto=lector.GetDecimal(13), Descuento=lector.GetDecimal(14), Subtotal=lector.GetDecimal(15), Impuesto=lector.GetDecimal(16), Total=lector.GetDecimal(17) });
        return lista;
    }

    /// <summary>
    /// obtiene las partidas de la orden seleccionada
    /// </summary>
    public List<DetalleOrden> BuscarDetalle(int ordenId)
    {
        List<DetalleOrden> lista = new List<DetalleOrden>();
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlCommand comando = new SqlCommand("SELECT ArticuloId,Codigo,Nombre,Cantidad,Precio,EsServicio FROM dbo.DetallesOrden WHERE OrdenId=@id ORDER BY Id", conexion);
        comando.Parameters.AddWithValue("@id", ordenId);
        using SqlDataReader lector = comando.ExecuteReader();
        while (lector.Read()) lista.Add(new DetalleOrden { ArticuloId=lector.GetInt32(0), Codigo=lector.GetString(1), Nombre=lector.GetString(2), Cantidad=lector.GetDecimal(3), Precio=lector.GetDecimal(4), EsServicio=lector.GetBoolean(5) });
        return lista;
    }

    /// <summary>
    /// el bloqueo cubre la revisión de horarios y el guardado para evitar reservas simultáneas
    /// </summary>
    private static void BloquearAgenda(SqlConnection conexion, SqlTransaction transaccion)
    {
        using SqlCommand bloqueo = new SqlCommand("DECLARE @resultado int; EXEC @resultado=sys.sp_getapplock @Resource=N'SGNS_Agenda',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000; SELECT @resultado", conexion, transaccion);
        if (Convert.ToInt32(bloqueo.ExecuteScalar()) < 0) throw new InvalidOperationException("AgendaOcupada");
    }

    /// <summary>
    /// guarda la orden y sus partidas con la reserva de existencias correspondiente
    /// </summary>
    public int GuardarOrden(OrdenServicio orden)
    {
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlTransaction transaccion = conexion.BeginTransaction(IsolationLevel.Serializable);
        BloquearAgenda(conexion, transaccion);
        using SqlCommand validar = new SqlCommand("SELECT COUNT(*) FROM dbo.Elementos m JOIN dbo.Clientes c ON c.Id=m.ClienteId CROSS JOIN dbo.Empleados e WHERE m.Id=@elemento AND c.Id=@cliente AND e.Id=@empleado AND m.Activo=1 AND c.Activo=1 AND e.Activo=1", conexion, transaccion);
        validar.Parameters.AddWithValue("@elemento", orden.ElementoId);
        validar.Parameters.AddWithValue("@cliente", orden.ClienteId);
        validar.Parameters.AddWithValue("@empleado", orden.EmpleadoId);
        if (Convert.ToInt32(validar.ExecuteScalar()) != 1) throw new InvalidOperationException("RegistroNoDisponible");
        using SqlCommand horario = new SqlCommand("SELECT COUNT(*) FROM dbo.Ordenes WHERE EmpleadoId=@empleado AND Id<>@id AND Estado IN ('Pendiente','EnProceso') AND @inicio<Fin AND @fin>Inicio", conexion, transaccion);
        horario.Parameters.AddWithValue("@empleado", orden.EmpleadoId);
        horario.Parameters.AddWithValue("@id", orden.Id);
        horario.Parameters.AddWithValue("@inicio", orden.Inicio);
        horario.Parameters.AddWithValue("@fin", orden.Fin);
        if (Convert.ToInt32(horario.ExecuteScalar()) > 0) throw new InvalidOperationException("HorarioOcupado");
        if (orden.Id > 0)
        {
            using SqlCommand actual = new SqlCommand("SELECT Estado FROM dbo.Ordenes WHERE Id=@id", conexion, transaccion);
            actual.Parameters.AddWithValue("@id", orden.Id);
            string? estado = actual.ExecuteScalar() as string;
            if (estado != "Pendiente" && estado != "EnProceso") throw new InvalidOperationException("OrdenCerrada");
            DevolverStock(conexion, transaccion, orden.Id);
        }
        string sql = "INSERT INTO dbo.Ordenes (ClienteId,ElementoId,EmpleadoId,Inicio,Fin,Diagnostico,Tipo,Estado,Moneda,TasaImpuesto,Descuento,Subtotal,Impuesto,Total) OUTPUT INSERTED.Id VALUES (@cliente,@elemento,@empleado,@inicio,@fin,@diagnostico,@tipo,'Pendiente',@moneda,@tasa,@descuento,@subtotal,@impuesto,@total)";
        if (orden.Id > 0) sql = "UPDATE dbo.Ordenes SET ClienteId=@cliente,ElementoId=@elemento,EmpleadoId=@empleado,Inicio=@inicio,Fin=@fin,Diagnostico=@diagnostico,Tipo=@tipo,Moneda=@moneda,TasaImpuesto=@tasa,Descuento=@descuento,Subtotal=@subtotal,Impuesto=@impuesto,Total=@total OUTPUT INSERTED.Id WHERE Id=@id";
        using SqlCommand cabecera = new SqlCommand(sql, conexion, transaccion);
        cabecera.Parameters.AddWithValue("@id", orden.Id);
        cabecera.Parameters.AddWithValue("@cliente", orden.ClienteId);
        cabecera.Parameters.AddWithValue("@elemento", orden.ElementoId);
        cabecera.Parameters.AddWithValue("@empleado", orden.EmpleadoId);
        cabecera.Parameters.AddWithValue("@inicio", orden.Inicio);
        cabecera.Parameters.AddWithValue("@fin", orden.Fin);
        cabecera.Parameters.AddWithValue("@diagnostico", orden.Diagnostico);
        cabecera.Parameters.AddWithValue("@tipo", orden.Tipo);
        cabecera.Parameters.AddWithValue("@moneda", orden.Moneda);
        cabecera.Parameters.AddWithValue("@tasa", orden.TasaImpuesto);
        cabecera.Parameters.AddWithValue("@descuento", orden.Descuento);
        cabecera.Parameters.AddWithValue("@subtotal", orden.Subtotal);
        cabecera.Parameters.AddWithValue("@impuesto", orden.Impuesto);
        cabecera.Parameters.AddWithValue("@total", orden.Total);
        int id = Convert.ToInt32(cabecera.ExecuteScalar());
        using SqlCommand limpiar = new SqlCommand("DELETE FROM dbo.DetallesOrden WHERE OrdenId=@id", conexion, transaccion);
        limpiar.Parameters.AddWithValue("@id", id);
        limpiar.ExecuteNonQuery();
        foreach (DetalleOrden detalle in orden.Detalles)
        {
            using SqlCommand articulo = new SqlCommand("SELECT Codigo,Nombre,Precio,EsServicio FROM dbo.Articulos WITH (UPDLOCK) WHERE Id=@id AND Activo=1", conexion, transaccion);
            articulo.Parameters.AddWithValue("@id", detalle.ArticuloId);
            string codigo;
            string nombre;
            using (SqlDataReader lector = articulo.ExecuteReader())
            {
                if (!lector.Read()) throw new InvalidOperationException("RegistroNoDisponible");
                codigo = lector.GetString(0);
                nombre = lector.GetString(1);
                if (lector.GetDecimal(2) != detalle.Precio || lector.GetBoolean(3) != detalle.EsServicio) throw new InvalidOperationException("PrecioCambio");
            }
            if (!detalle.EsServicio)
            {
                using SqlCommand stock = new SqlCommand("UPDATE dbo.Articulos SET Existencia=Existencia-@cantidad WHERE Id=@id AND Existencia>=@cantidad", conexion, transaccion);
                stock.Parameters.AddWithValue("@cantidad", detalle.Cantidad);
                stock.Parameters.AddWithValue("@id", detalle.ArticuloId);
                if (stock.ExecuteNonQuery() != 1) throw new InvalidOperationException("StockInsuficiente");
            }
            using SqlCommand renglon = new SqlCommand("INSERT INTO dbo.DetallesOrden (OrdenId,ArticuloId,Codigo,Nombre,Cantidad,Precio,EsServicio) VALUES (@orden,@articulo,@codigo,@nombre,@cantidad,@precio,@servicio)", conexion, transaccion);
            renglon.Parameters.AddWithValue("@orden", id);
            renglon.Parameters.AddWithValue("@articulo", detalle.ArticuloId);
            renglon.Parameters.AddWithValue("@codigo", codigo);
            renglon.Parameters.AddWithValue("@nombre", nombre);
            renglon.Parameters.AddWithValue("@cantidad", detalle.Cantidad);
            renglon.Parameters.AddWithValue("@precio", detalle.Precio);
            renglon.Parameters.AddWithValue("@servicio", detalle.EsServicio);
            renglon.ExecuteNonQuery();
        }
        transaccion.Commit();
        return id;
    }

    /// <summary>
    /// cambia estado
    /// </summary>
    public void CambiarEstado(int id, string estado)
    {
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlTransaction transaccion = conexion.BeginTransaction();
        BloquearAgenda(conexion, transaccion);
        using SqlCommand buscar = new SqlCommand("SELECT Estado FROM dbo.Ordenes WHERE Id=@id", conexion, transaccion);
        buscar.Parameters.AddWithValue("@id", id);
        string? actual = buscar.ExecuteScalar() as string;
        bool permitido = (actual == "Pendiente" && (estado == "EnProceso" || estado == "Cancelada")) || (actual == "EnProceso" && (estado == "Finalizada" || estado == "Cancelada"));
        if (!permitido) throw new InvalidOperationException("CambioEstatusInvalido");
        if (estado == "Cancelada") DevolverStock(conexion, transaccion, id);
        using SqlCommand cambiar = new SqlCommand("UPDATE dbo.Ordenes SET Estado=@estado WHERE Id=@id", conexion, transaccion);
        cambiar.Parameters.AddWithValue("@id", id);
        cambiar.Parameters.AddWithValue("@estado", estado);
        cambiar.ExecuteNonQuery();
        transaccion.Commit();
    }

    /// <summary>
    /// devuelve stock
    /// </summary>
    private static void DevolverStock(SqlConnection conexion, SqlTransaction transaccion, int id)
    {
        using SqlCommand devolver = new SqlCommand("UPDATE a SET a.Existencia=a.Existencia+d.Cantidad FROM dbo.Articulos a JOIN dbo.DetallesOrden d ON d.ArticuloId=a.Id WHERE d.OrdenId=@id AND d.EsServicio=0", conexion, transaccion);
        devolver.Parameters.AddWithValue("@id", id);
        devolver.ExecuteNonQuery();
    }
}
