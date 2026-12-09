using Microsoft.Data.SqlClient;

namespace SGNS.Datos;

/// <summary>
/// crea respaldos y permite restaurarlos sin reemplazar una base existente
/// </summary>
public class RespaldoDatos
{
    private readonly string _cadena;

    /// <summary>
    /// prepara respaldo datos con los datos necesarios
    /// </summary>
    public RespaldoDatos(string cadena)
    {
        _cadena = cadena;
    }

    /// <summary>
    /// sql server genera el archivo y comprueba su integridad
    /// </summary>
    public void Crear(string ruta)
    {
        ruta = Path.GetFullPath(ruta);
        if (File.Exists(ruta)) throw new IOException("El archivo de respaldo ya existe");
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        using SqlConnection conexion = new SqlConnection(_cadena);
        conexion.Open();
        string nombre = conexion.Database.Replace("]", "]]");
        using SqlCommand comando = new SqlCommand("BACKUP DATABASE [" + nombre + "] TO DISK = @ruta WITH COPY_ONLY, CHECKSUM", conexion);
        comando.CommandTimeout = 120;
        comando.Parameters.AddWithValue("@ruta", ruta);
        comando.ExecuteNonQuery();
        Verificar(ruta);
    }

    /// <summary>
    /// verifica los datos de la operación
    /// </summary>
    public void Verificar(string ruta)
    {
        using SqlConnection conexion = AbrirMaster();
        using SqlCommand comando = new SqlCommand("RESTORE VERIFYONLY FROM DISK = @ruta WITH CHECKSUM", conexion);
        comando.CommandTimeout = 120;
        comando.Parameters.AddWithValue("@ruta", Path.GetFullPath(ruta));
        comando.ExecuteNonQuery();
    }

    /// <summary>
    /// restaura en una carpeta nueva y rechaza cualquier base que ya exista
    /// </summary>
    public string RestaurarCopia(string ruta, string carpeta)
    {
        ruta = Path.GetFullPath(ruta);
        carpeta = Path.GetFullPath(carpeta);
        BaseDatos copia = new BaseDatos(_cadena, carpeta);
        SqlConnectionStringBuilder cadena = new SqlConnectionStringBuilder(copia.CadenaConexion);
        string nombre = cadena.InitialCatalog;
        string archivo = cadena.AttachDBFilename;
        string registro = Path.Combine(carpeta, "SGNS_Apache_log.ldf");
        if (File.Exists(archivo) || File.Exists(registro)) throw new IOException("La carpeta de destino ya contiene una base de datos");
        using SqlConnection conexion = AbrirMaster();
        using SqlCommand buscar = new SqlCommand("SELECT COUNT(*) FROM sys.databases WHERE name = @nombre", conexion);
        buscar.Parameters.AddWithValue("@nombre", nombre);
        if (Convert.ToInt32(buscar.ExecuteScalar()) != 0) throw new InvalidOperationException("La base de destino ya existe");
        string datos = "";
        string log = "";
        int cantidad = 0;
        using (SqlCommand lista = new SqlCommand("RESTORE FILELISTONLY FROM DISK = @ruta", conexion))
        {
            lista.Parameters.AddWithValue("@ruta", ruta);
            using SqlDataReader lector = lista.ExecuteReader();
            while (lector.Read())
            {
                cantidad++;
                if (lector["Type"].ToString() == "D") datos = lector["LogicalName"].ToString()!;
                if (lector["Type"].ToString() == "L") log = lector["LogicalName"].ToString()!;
            }
        }
        if (cantidad != 2 || datos == "" || log == "") throw new InvalidDataException("El respaldo debe contener un archivo de datos y uno de registro");
        Directory.CreateDirectory(carpeta);
        using SqlCommand restaurar = new SqlCommand("RESTORE DATABASE [" + nombre.Replace("]", "]]") + "] FROM DISK = @ruta WITH MOVE @datos TO @archivo, MOVE @log TO @registro, CHECKSUM", conexion);
        restaurar.CommandTimeout = 120;
        restaurar.Parameters.AddWithValue("@ruta", ruta);
        restaurar.Parameters.AddWithValue("@datos", datos);
        restaurar.Parameters.AddWithValue("@archivo", archivo);
        restaurar.Parameters.AddWithValue("@log", log);
        restaurar.Parameters.AddWithValue("@registro", registro);
        restaurar.ExecuteNonQuery();
        return copia.CadenaConexion;
    }

    /// <summary>
    /// abre master
    /// </summary>
    private SqlConnection AbrirMaster()
    {
        SqlConnectionStringBuilder cadena = new SqlConnectionStringBuilder(_cadena);
        cadena.InitialCatalog = "master";
        cadena.AttachDBFilename = "";
        SqlConnection conexion = new SqlConnection(cadena.ConnectionString);
        try { conexion.Open(); return conexion; }
        catch { conexion.Dispose(); throw; }
    }
}
