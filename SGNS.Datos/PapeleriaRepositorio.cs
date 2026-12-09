using Microsoft.Data.SqlClient;
using SGNS.Dominio;
using System.Data;

namespace SGNS.Datos;

/// <summary>
/// guarda el catálogo y confirma las ventas junto con sus movimientos de stock
/// </summary>
public class PapeleriaRepositorio : IPapeleriaRepositorio
{
    private readonly string _cadena;
    /// <summary>
    /// prepara papeleria repositorio con los datos necesarios
    /// </summary>
    public PapeleriaRepositorio(string cadena) { _cadena = cadena; }

    /// <summary>
    /// busca artículos activos por código o nombre
    /// </summary>
    public List<Articulo> BuscarArticulos(string texto)
    {
        List<Articulo> lista = new List<Articulo>();
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlCommand comando = new SqlCommand("SELECT Id,Codigo,Nombre,Ubicacion,Precio,Existencia,EsServicio FROM dbo.Articulos WHERE Activo=1 AND (@texto=N'' OR CHARINDEX(@texto,Codigo)>0 OR CHARINDEX(@texto,Nombre)>0) ORDER BY Nombre", conexion);
        comando.Parameters.AddWithValue("@texto", texto);
        using SqlDataReader lector = comando.ExecuteReader();
        while (lector.Read())
        {
            Articulo articulo = new Articulo();
            articulo.Id = lector.GetInt32(0);
            articulo.Codigo = lector.GetString(1);
            articulo.Nombre = lector.GetString(2);
            articulo.Ubicacion = lector.GetString(3);
            articulo.Precio = lector.GetDecimal(4);
            articulo.Existencia = lector.GetDecimal(5);
            articulo.EsServicio = lector.GetBoolean(6);
            lista.Add(articulo);
        }
        return lista;
    }

    /// <summary>
    /// la existencia solo se captura al dar de alta para no sobrescribir ventas simultáneas
    /// </summary>
    public int GuardarArticulo(Articulo articulo)
    {
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlTransaction transaccion = conexion.BeginTransaction();
        string sql = "INSERT INTO dbo.Articulos (Codigo,Nombre,Ubicacion,Precio,Existencia,EsServicio) OUTPUT INSERTED.Id VALUES (@codigo,@nombre,@ubicacion,@precio,@existencia,@servicio)";
        if (articulo.Id > 0)
            sql = "UPDATE dbo.Articulos SET Codigo=@codigo,Nombre=@nombre,Ubicacion=@ubicacion,Precio=@precio OUTPUT INSERTED.Id WHERE Id=@id AND Activo=1 AND EsServicio=@servicio";
        using SqlCommand comando = new SqlCommand(sql, conexion, transaccion);
        comando.Parameters.AddWithValue("@id", articulo.Id);
        comando.Parameters.AddWithValue("@codigo", articulo.Codigo);
        comando.Parameters.AddWithValue("@nombre", articulo.Nombre);
        comando.Parameters.AddWithValue("@ubicacion", articulo.Ubicacion);
        comando.Parameters.AddWithValue("@precio", articulo.Precio);
        comando.Parameters.AddWithValue("@existencia", articulo.Existencia);
        comando.Parameters.AddWithValue("@servicio", articulo.EsServicio);
        object? resultado = comando.ExecuteScalar();
        if (resultado == null) throw new InvalidOperationException("RegistroNoDisponible");
        int id = Convert.ToInt32(resultado);
        if (articulo.Id == 0 && articulo.Existencia > 0)
            Movimiento(conexion, transaccion, id, articulo.Existencia, "alta", null);
        transaccion.Commit();
        return id;
    }

    /// <summary>
    /// atiende la operación de ajustar existencia
    /// </summary>
    public void AjustarExistencia(int id, decimal cantidad, string motivo)
    {
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlTransaction transaccion = conexion.BeginTransaction();
        using SqlCommand comando = new SqlCommand("UPDATE dbo.Articulos SET Existencia=Existencia+@cantidad WHERE Id=@id AND Activo=1 AND EsServicio=0 AND Existencia+@cantidad BETWEEN 0 AND 999999.99", conexion, transaccion);
        comando.Parameters.AddWithValue("@id", id);
        comando.Parameters.AddWithValue("@cantidad", cantidad);
        if (comando.ExecuteNonQuery() != 1) throw new InvalidOperationException("StockInsuficiente");
        Movimiento(conexion, transaccion, id, cantidad, motivo, null);
        transaccion.Commit();
    }

    /// <summary>
    /// desactiva el registro de articulo conservando su historial
    /// </summary>
    public void BajaArticulo(int id)
    {
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlCommand comando = new SqlCommand("UPDATE dbo.Articulos SET Activo=0 WHERE Id=@id AND Activo=1", conexion);
        comando.Parameters.AddWithValue("@id", id);
        if (comando.ExecuteNonQuery() != 1) throw new InvalidOperationException("RegistroNoDisponible");
    }

    /// <summary>
    /// obtiene los empleados activos para asignar la atención
    /// </summary>
    public List<Empleado> BuscarEmpleados()
    {
        List<Empleado> lista = new List<Empleado>();
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlCommand comando = new SqlCommand("SELECT Id,Nombre,Puesto FROM dbo.Empleados WHERE Activo=1 ORDER BY Nombre", conexion);
        using SqlDataReader lector = comando.ExecuteReader();
        while (lector.Read())
            lista.Add(new Empleado { Id = lector.GetInt32(0), Nombre = lector.GetString(1), Puesto = lector.GetString(2) });
        return lista;
    }

    /// <summary>
    /// registra un empleado nuevo o actualiza sus datos
    /// </summary>
    public int GuardarEmpleado(Empleado empleado)
    {
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        string sql = "INSERT INTO dbo.Empleados (Nombre,Puesto) OUTPUT INSERTED.Id VALUES (@nombre,@puesto)";
        if (empleado.Id > 0) sql = "UPDATE dbo.Empleados SET Nombre=@nombre,Puesto=@puesto OUTPUT INSERTED.Id WHERE Id=@id AND Activo=1";
        using SqlCommand comando = new SqlCommand(sql, conexion);
        comando.Parameters.AddWithValue("@id", empleado.Id);
        comando.Parameters.AddWithValue("@nombre", empleado.Nombre);
        comando.Parameters.AddWithValue("@puesto", empleado.Puesto);
        object? resultado = comando.ExecuteScalar();
        if (resultado == null) throw new InvalidOperationException("RegistroNoDisponible");
        return Convert.ToInt32(resultado);
    }

    /// <summary>
    /// desactiva el registro de empleado conservando su historial
    /// </summary>
    public void BajaEmpleado(int id)
    {
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlTransaction transaccion = conexion.BeginTransaction();
        using SqlCommand bloqueo = new SqlCommand("DECLARE @resultado int; EXEC @resultado=sys.sp_getapplock @Resource=N'SGNS_Agenda',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000; SELECT @resultado", conexion, transaccion);
        if (Convert.ToInt32(bloqueo.ExecuteScalar()) < 0) throw new InvalidOperationException("AgendaOcupada");
        using SqlCommand pendientes = new SqlCommand("SELECT COUNT(*) FROM dbo.Ordenes WHERE EmpleadoId=@id AND Estado IN ('Pendiente','EnProceso')", conexion, transaccion);
        pendientes.Parameters.AddWithValue("@id", id);
        if (Convert.ToInt32(pendientes.ExecuteScalar()) > 0) throw new InvalidOperationException("TieneOrdenesActivas");
        using SqlCommand comando = new SqlCommand("UPDATE dbo.Empleados SET Activo=0 WHERE Id=@id AND Activo=1", conexion, transaccion);
        comando.Parameters.AddWithValue("@id", id);
        if (comando.ExecuteNonQuery() != 1) throw new InvalidOperationException("RegistroNoDisponible");
        transaccion.Commit();
    }

    /// <summary>
    /// si falla un renglón se deshacen la nota y todos sus descuentos de stock
    /// </summary>
    public int GuardarVenta(NotaVenta nota)
    {
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlTransaction transaccion = conexion.BeginTransaction(IsolationLevel.Serializable);
        using SqlCommand empleado = new SqlCommand("SELECT Id FROM dbo.Empleados WITH (UPDLOCK) WHERE Id=@id AND Activo=1", conexion, transaccion);
        empleado.Parameters.AddWithValue("@id", nota.EmpleadoId);
        if (empleado.ExecuteScalar() == null) throw new InvalidOperationException("ElegirEmpleado");
        using SqlCommand cabecera = new SqlCommand("INSERT INTO dbo.NotasVenta (EmpleadoId,Estatus,Moneda,TasaImpuesto,Subtotal,Impuesto,Total) OUTPUT INSERTED.Id VALUES (@empleado,@estatus,@moneda,@tasa,@subtotal,@impuesto,@total)", conexion, transaccion);
        cabecera.Parameters.AddWithValue("@empleado", nota.EmpleadoId);
        cabecera.Parameters.AddWithValue("@estatus", nota.Estatus);
        cabecera.Parameters.AddWithValue("@moneda", nota.Moneda);
        cabecera.Parameters.AddWithValue("@tasa", nota.TasaImpuesto);
        cabecera.Parameters.AddWithValue("@subtotal", nota.Subtotal);
        cabecera.Parameters.AddWithValue("@impuesto", nota.Impuesto);
        cabecera.Parameters.AddWithValue("@total", nota.Total);
        int notaId = Convert.ToInt32(cabecera.ExecuteScalar());
        foreach (DetalleVenta detalle in nota.Detalles)
        {
            using SqlCommand consultar = new SqlCommand("SELECT Codigo,Nombre,Precio,EsServicio FROM dbo.Articulos WITH (UPDLOCK) WHERE Id=@id AND Activo=1", conexion, transaccion);
            consultar.Parameters.AddWithValue("@id", detalle.ArticuloId);
            string codigo;
            string nombre;
            bool servicio;
            using (SqlDataReader lector = consultar.ExecuteReader())
            {
                if (!lector.Read()) throw new InvalidOperationException("RegistroNoDisponible");
                codigo = lector.GetString(0);
                nombre = lector.GetString(1);
                if (lector.GetDecimal(2) != detalle.Precio) throw new InvalidOperationException("PrecioCambio");
                servicio = lector.GetBoolean(3);
            }
            if (!servicio)
            {
                using SqlCommand descontar = new SqlCommand("UPDATE dbo.Articulos SET Existencia=Existencia-@cantidad WHERE Id=@id AND Existencia>=@cantidad", conexion, transaccion);
                descontar.Parameters.AddWithValue("@id", detalle.ArticuloId);
                descontar.Parameters.AddWithValue("@cantidad", detalle.Cantidad);
                if (descontar.ExecuteNonQuery() != 1) throw new InvalidOperationException("StockInsuficiente");
                Movimiento(conexion, transaccion, detalle.ArticuloId, -detalle.Cantidad, "venta", notaId);
            }
            using SqlCommand renglon = new SqlCommand("INSERT INTO dbo.DetallesVenta (NotaId,ArticuloId,Codigo,Nombre,Cantidad,Precio,EsServicio) VALUES (@nota,@articulo,@codigo,@nombre,@cantidad,@precio,@servicio)", conexion, transaccion);
            renglon.Parameters.AddWithValue("@nota", notaId);
            renglon.Parameters.AddWithValue("@articulo", detalle.ArticuloId);
            renglon.Parameters.AddWithValue("@codigo", codigo);
            renglon.Parameters.AddWithValue("@nombre", nombre);
            renglon.Parameters.AddWithValue("@cantidad", detalle.Cantidad);
            renglon.Parameters.AddWithValue("@precio", detalle.Precio);
            renglon.Parameters.AddWithValue("@servicio", servicio);
            renglon.ExecuteNonQuery();
        }
        transaccion.Commit();
        return notaId;
    }

    /// <summary>
    /// obtiene las notas de venta con su empleado y estado de cobro
    /// </summary>
    public List<NotaVenta> BuscarNotas()
    {
        List<NotaVenta> lista = new List<NotaVenta>();
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlCommand comando = new SqlCommand("SELECT n.Id,n.Fecha,n.EmpleadoId,e.Nombre,n.Estatus,n.Moneda,n.TasaImpuesto,n.Subtotal,n.Impuesto,n.Total FROM dbo.NotasVenta n JOIN dbo.Empleados e ON e.Id=n.EmpleadoId ORDER BY n.Id DESC", conexion);
        using SqlDataReader lector = comando.ExecuteReader();
        while (lector.Read())
            lista.Add(new NotaVenta { Id=lector.GetInt32(0), Fecha=lector.GetDateTime(1), EmpleadoId=lector.GetInt32(2), Empleado=lector.GetString(3), Estatus=lector.GetString(4), Moneda=lector.GetString(5), TasaImpuesto=lector.GetDecimal(6), Subtotal=lector.GetDecimal(7), Impuesto=lector.GetDecimal(8), Total=lector.GetDecimal(9) });
        return lista;
    }

    /// <summary>
    /// obtiene las partidas de la nota de venta seleccionada
    /// </summary>
    public List<DetalleVenta> BuscarDetalles(int notaId)
    {
        List<DetalleVenta> lista = new List<DetalleVenta>();
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlCommand comando = new SqlCommand("SELECT ArticuloId,Codigo,Nombre,Cantidad,Precio FROM dbo.DetallesVenta WHERE NotaId=@nota ORDER BY Id", conexion);
        comando.Parameters.AddWithValue("@nota", notaId);
        using SqlDataReader lector = comando.ExecuteReader();
        while (lector.Read())
            lista.Add(new DetalleVenta { ArticuloId=lector.GetInt32(0), Codigo=lector.GetString(1), Nombre=lector.GetString(2), Cantidad=lector.GetDecimal(3), Precio=lector.GetDecimal(4) });
        return lista;
    }

    /// <summary>
    /// el bloqueo de la nota impide devolver dos veces la misma existencia
    /// </summary>
    public void CambiarEstatus(int notaId, string estatus)
    {
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlTransaction transaccion = conexion.BeginTransaction(IsolationLevel.Serializable);
        using SqlCommand consultar = new SqlCommand("SELECT Estatus FROM dbo.NotasVenta WITH (UPDLOCK) WHERE Id=@id", conexion, transaccion);
        consultar.Parameters.AddWithValue("@id", notaId);
        string? actual = consultar.ExecuteScalar() as string;
        if (actual == null || actual == "Cancelado" || actual == estatus || (estatus == "Cobrado" && actual != "Pendiente"))
            throw new InvalidOperationException("CambioEstatusInvalido");
        if (estatus == "Cancelado")
        {
            using SqlCommand devolver = new SqlCommand("UPDATE a SET a.Existencia=a.Existencia+d.Cantidad FROM dbo.Articulos a JOIN dbo.DetallesVenta d ON d.ArticuloId=a.Id WHERE d.NotaId=@nota AND d.EsServicio=0; INSERT INTO dbo.MovimientosStock (ArticuloId,Cantidad,Motivo,NotaId) SELECT ArticuloId,Cantidad,N'cancelación',NotaId FROM dbo.DetallesVenta WHERE NotaId=@nota AND EsServicio=0", conexion, transaccion);
            devolver.Parameters.AddWithValue("@nota", notaId);
            devolver.ExecuteNonQuery();
        }
        using SqlCommand cambiar = new SqlCommand("UPDATE dbo.NotasVenta SET Estatus=@estatus WHERE Id=@id", conexion, transaccion);
        cambiar.Parameters.AddWithValue("@id", notaId);
        cambiar.Parameters.AddWithValue("@estatus", estatus);
        cambiar.ExecuteNonQuery();
        transaccion.Commit();
    }

    /// <summary>
    /// atiende la operación de movimiento
    /// </summary>
    private static void Movimiento(SqlConnection conexion, SqlTransaction transaccion, int articuloId, decimal cantidad, string motivo, int? notaId)
    {
        using SqlCommand comando = new SqlCommand("INSERT INTO dbo.MovimientosStock (ArticuloId,Cantidad,Motivo,NotaId) VALUES (@articulo,@cantidad,@motivo,@nota)", conexion, transaccion);
        comando.Parameters.AddWithValue("@articulo", articuloId);
        comando.Parameters.AddWithValue("@cantidad", cantidad);
        comando.Parameters.AddWithValue("@motivo", motivo);
        comando.Parameters.AddWithValue("@nota", (object?)notaId ?? DBNull.Value);
        comando.ExecuteNonQuery();
    }
}

