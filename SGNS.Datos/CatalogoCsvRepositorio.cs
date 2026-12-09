using System.Data;
using Microsoft.Data.SqlClient;
using SGNS.Dominio;

namespace SGNS.Datos;

/// <summary>
/// revisa el catálogo existente y confirma la importación completa en una transacción
/// </summary>
public class CatalogoCsvRepositorio : ICatalogoCsvRepositorio
{
    private readonly string _cadena;

    /// <summary>
    /// prepara catalogo csv repositorio con los datos necesarios
    /// </summary>
    public CatalogoCsvRepositorio(string cadena)
    {
        _cadena = cadena;
    }

    /// <summary>
    /// revisa los datos de la operación
    /// </summary>
    public ResultadoCsv Revisar(ResultadoCsv resultado)
    {
        if (resultado.Validos.Count == 0) return resultado;
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        List<FilaCatalogoCsv> aceptadas = new List<FilaCatalogoCsv>();
        foreach (FilaCatalogoCsv fila in resultado.Validos)
        {
            ArticuloExistente? existente = Buscar(conexion, null, fila.Codigo);
            string error = RevisarTipo(fila, existente);
            if (error == "") aceptadas.Add(fila);
            else resultado.Errores.Add(new ErrorCsv { Linea = fila.Linea, Codigo = fila.Codigo, Clave = error });
        }
        resultado.Validos = aceptadas;
        resultado.Errores = resultado.Errores.OrderBy(error => error.Linea).ToList();
        return resultado;
    }

    /// <summary>
    /// vuelve a comprobar los registros porque pueden cambiar después de la vista previa
    /// </summary>
    public ResultadoImportacionCsv Aplicar(IReadOnlyCollection<FilaCatalogoCsv> filas)
    {
        if (filas.Count == 0) throw new ArgumentException("CsvSinFilas");
        HashSet<string> codigos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (FilaCatalogoCsv fila in filas)
        {
            if (string.IsNullOrWhiteSpace(fila.Codigo)) throw new ArgumentException("CodigoInvalido");
            if (!codigos.Add(fila.Codigo.Trim())) throw new ArgumentException("CsvCodigoRepetido");
            if (fila.EsServicio && fila.Existencia != 0) throw new ArgumentException("CsvExistenciaServicio");
        }

        ResultadoImportacionCsv resultado = new ResultadoImportacionCsv();
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        using SqlTransaction transaccion = conexion.BeginTransaction(IsolationLevel.Serializable);
        foreach (FilaCatalogoCsv fila in filas)
        {
            ArticuloExistente? existente = Buscar(conexion, transaccion, fila.Codigo);
            string error = RevisarTipo(fila, existente);
            if (error != "") throw new InvalidOperationException(error);
            if (existente == null)
            {
                using SqlCommand insertar = new SqlCommand("INSERT INTO dbo.Articulos (Codigo,Nombre,Precio,Existencia,Ubicacion,EsServicio) OUTPUT INSERTED.Id VALUES (@codigo,@nombre,@precio,@existencia,@ubicacion,@servicio)", conexion, transaccion);
                AgregarParametros(insertar, fila);
                insertar.Parameters.Add("@existencia", SqlDbType.Decimal).Value = fila.Existencia;
                insertar.Parameters["@existencia"].Precision = 10;
                insertar.Parameters["@existencia"].Scale = 2;
                insertar.Parameters.Add("@servicio", SqlDbType.Bit).Value = fila.EsServicio;
                int id = Convert.ToInt32(insertar.ExecuteScalar());
                if (fila.Existencia > 0)
                {
                    using SqlCommand movimiento = new SqlCommand("INSERT INTO dbo.MovimientosStock (ArticuloId,Cantidad,Motivo) VALUES (@id,@cantidad,N'importación csv')", conexion, transaccion);
                    movimiento.Parameters.Add("@id", SqlDbType.Int).Value = id;
                    movimiento.Parameters.Add("@cantidad", SqlDbType.Decimal).Value = fila.Existencia;
                    movimiento.Parameters["@cantidad"].Precision = 10;
                    movimiento.Parameters["@cantidad"].Scale = 2;
                    movimiento.ExecuteNonQuery();
                }
                resultado.Insertados++;
            }
            else
            {
                // el stock conserva los movimientos realizados desde el mostrador
                using SqlCommand actualizar = new SqlCommand("UPDATE dbo.Articulos SET Nombre=@nombre,Precio=@precio,Ubicacion=@ubicacion WHERE Id=@id", conexion, transaccion);
                AgregarParametros(actualizar, fila);
                actualizar.Parameters.Add("@id", SqlDbType.Int).Value = existente.Id;
                actualizar.ExecuteNonQuery();
                resultado.Actualizados++;
            }
        }
        transaccion.Commit();
        return resultado;
    }

    /// <summary>
    /// agrega parametros
    /// </summary>
    private static void AgregarParametros(SqlCommand comando, FilaCatalogoCsv fila)
    {
        comando.Parameters.Add("@codigo", SqlDbType.NVarChar, 20).Value = fila.Codigo;
        comando.Parameters.Add("@nombre", SqlDbType.NVarChar, 100).Value = fila.Nombre;
        comando.Parameters.Add("@ubicacion", SqlDbType.NVarChar, 20).Value = fila.Ubicacion;
        comando.Parameters.Add("@precio", SqlDbType.Decimal).Value = fila.Precio;
        comando.Parameters["@precio"].Precision = 10;
        comando.Parameters["@precio"].Scale = 2;
    }

    /// <summary>
    /// consulta los datos de la operación
    /// </summary>
    private static ArticuloExistente? Buscar(SqlConnection conexion, SqlTransaction? transaccion, string codigo)
    {
        string bloqueo = transaccion == null ? "" : " WITH (UPDLOCK,HOLDLOCK)";
        using SqlCommand comando = new SqlCommand("SELECT Id,Activo,EsServicio FROM dbo.Articulos" + bloqueo + " WHERE Codigo COLLATE Latin1_General_100_CI_AS=@codigo", conexion, transaccion);
        comando.Parameters.Add("@codigo", SqlDbType.NVarChar, 20).Value = codigo;
        using SqlDataReader lector = comando.ExecuteReader();
        if (!lector.Read()) return null;
        return new ArticuloExistente { Id = lector.GetInt32(0), Activo = lector.GetBoolean(1), EsServicio = lector.GetBoolean(2) };
    }

    /// <summary>
    /// revisa tipo
    /// </summary>
    private static string RevisarTipo(FilaCatalogoCsv fila, ArticuloExistente? existente)
    {
        if (existente == null) return "";
        if (!existente.Activo) return "CsvArticuloInactivo";
        if (existente.EsServicio != fila.EsServicio) return "CsvTipoDistinto";
        return "";
    }

    /// <summary>
    /// reúne los datos y operaciones de articulo existente
    /// </summary>
    private class ArticuloExistente
    {
        /// <summary>
        /// identificador del registro en la base de datos
        /// </summary>
        public int Id { get; set; }
        /// <summary>
        /// almacena activo del registro
        /// </summary>
        public bool Activo { get; set; }
        /// <summary>
        /// indica si el artículo es un servicio sin existencias físicas
        /// </summary>
        public bool EsServicio { get; set; }
    }
}
