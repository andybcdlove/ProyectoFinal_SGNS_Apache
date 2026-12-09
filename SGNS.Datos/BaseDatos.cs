using Microsoft.Data.SqlClient;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace SGNS.Datos;

/// <summary>
/// prepara una base local y conserva sus archivos dentro de la carpeta del proyecto
/// </summary>
public class BaseDatos
{
    private readonly string _carpeta;
    /// <summary>
    /// datos de conexión con la base local de sql server
    /// </summary>
    public string CadenaConexion { get; }

    /// <summary>
    /// prepara base datos con los datos necesarios
    /// </summary>
    public BaseDatos(string cadenaConexion, string carpetaDatos)
    {
        _carpeta = Path.GetFullPath(carpetaDatos);
        SqlConnectionStringBuilder cadena = new SqlConnectionStringBuilder(cadenaConexion);
        string archivo = Path.Combine(_carpeta, "SGNS_Apache.mdf");
        cadena.AttachDBFilename = archivo;
        cadena.ConnectTimeout = 10;
        // el nombre distingue las copias del proyecto para que no compartan datos por accidente
        byte[] resumen = SHA256.HashData(Encoding.UTF8.GetBytes(archivo.ToUpperInvariant()));
        cadena.InitialCatalog = "SGNS_Apache_" + Convert.ToHexString(resumen).Substring(0, 12);
        CadenaConexion = cadena.ConnectionString;
    }

    /// <summary>
    /// crea los archivos una sola vez y después comprueba las tablas necesarias
    /// </summary>
    public void Inicializar()
    {
        Directory.CreateDirectory(_carpeta);
        SqlConnectionStringBuilder cadena = new SqlConnectionStringBuilder(CadenaConexion);
        string nombre = cadena.InitialCatalog;
        string archivo = cadena.AttachDBFilename;
        cadena.AttachDBFilename = "";
        cadena.InitialCatalog = "master";
        using (SqlConnection conexion = new SqlConnection(cadena.ConnectionString))
        {
            conexion.Open();
            using SqlCommand buscar = new SqlCommand("SELECT COUNT(*) FROM sys.databases WHERE name = @nombre", conexion);
            buscar.Parameters.AddWithValue("@nombre", nombre);
            if (Convert.ToInt32(buscar.ExecuteScalar()) == 0)
            {
                string sql;
                if (File.Exists(archivo))
                    sql = "CREATE DATABASE [" + nombre + "] ON (FILENAME = N'" + Escapar(archivo) + "') FOR ATTACH";
                else
                    sql = "CREATE DATABASE [" + nombre + "] ON PRIMARY (NAME = N'SGNS_Datos', FILENAME = N'" + Escapar(archivo) + "') LOG ON (NAME = N'SGNS_Log', FILENAME = N'" + Escapar(Path.Combine(_carpeta, "SGNS_Apache_log.ldf")) + "')";
                // los nombres de archivos no admiten parámetros en create database y se escapan antes de usarlos
                using SqlCommand crear = new SqlCommand(sql, conexion);
                crear.ExecuteNonQuery();
            }
        }
        using SqlConnection datos = new SqlConnection(CadenaConexion);
        datos.Open();
        using SqlTransaction transaccion = datos.BeginTransaction();
        using Stream archivoSql = Assembly.GetExecutingAssembly().GetManifestResourceStream("SGNS.Datos.Scripts.CrearTablas.sql")!;
        using StreamReader lector = new StreamReader(archivoSql);
        using SqlCommand tablas = new SqlCommand(lector.ReadToEnd(), datos, transaccion);
        tablas.ExecuteNonQuery();
        using Stream datosIniciales = Assembly.GetExecutingAssembly().GetManifestResourceStream("SGNS.Datos.Scripts.DatosIniciales.sql")!;
        using StreamReader lectorDatos = new StreamReader(datosIniciales);
        using SqlCommand insertar = new SqlCommand(lectorDatos.ReadToEnd(), datos, transaccion);
        insertar.ExecuteNonQuery();
        using Stream archivoAgenda = Assembly.GetExecutingAssembly().GetManifestResourceStream("SGNS.Datos.Scripts.CrearAgenda.sql")!;
        using StreamReader lectorAgenda = new StreamReader(archivoAgenda);
        using SqlCommand agenda = new SqlCommand(lectorAgenda.ReadToEnd(), datos, transaccion);
        agenda.ExecuteNonQuery();
        using Stream archivoEjemplos = Assembly.GetExecutingAssembly().GetManifestResourceStream("SGNS.Datos.Scripts.DatosEjemplo.sql")!;
        using StreamReader lectorEjemplos = new StreamReader(archivoEjemplos);
        using SqlCommand ejemplos = new SqlCommand(lectorEjemplos.ReadToEnd(), datos, transaccion);
        ejemplos.ExecuteNonQuery();
        transaccion.Commit();
    }

    /// <summary>
    /// protege las comillas de las rutas al crear los archivos de sql server
    /// </summary>
    private static string Escapar(string texto)
    {
        return texto.Replace("'", "''");
    }
}
