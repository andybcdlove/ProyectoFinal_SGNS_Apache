using Microsoft.Data.SqlClient;
using SGNS.Datos;
using SGNS.Dominio;
using SGNS.Servicios;

// prepara un respaldo del negocio y comprueba una restauración independiente
try
{
    DirectoryInfo? carpeta = new DirectoryInfo(AppContext.BaseDirectory);
    while (carpeta != null && !File.Exists(Path.Combine(carpeta.FullName, "ProyectoFinal_SGNS_Apache.slnx"))) carpeta = carpeta.Parent;
    if (carpeta == null) throw new DirectoryNotFoundException("Ejecuta esta herramienta desde la solución del proyecto");
    string aplicacion = Path.Combine(carpeta.FullName, "ProyectoFinal_SGNS_Apache");
    ConfiguracionNegocio configuracion = new ConfiguracionServicio(Path.Combine(aplicacion, "appsettings.json")).Cargar();
    BaseDatos datos = new BaseDatos(configuracion.CadenaConexion, Path.Combine(aplicacion, "Datos"));
    datos.Inicializar();
    string momento = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
    string respaldo = Path.Combine(carpeta.FullName, "Respaldos", "SGNS_" + momento + ".bak");
    RespaldoDatos servicio = new RespaldoDatos(datos.CadenaConexion);
    servicio.Crear(respaldo);
    Console.WriteLine("Respaldo creado y verificado");
    Console.WriteLine(respaldo);
    string cadenaCopia = servicio.RestaurarCopia(respaldo, Path.Combine(carpeta.FullName, "Respaldos", "Comprobacion_" + momento));
    using SqlConnection copia = new SqlConnection(cadenaCopia);
    copia.Open();
    using SqlCommand integridad = new SqlCommand("DBCC CHECKDB WITH NO_INFOMSGS", copia);
    integridad.CommandTimeout = 120;
    integridad.ExecuteNonQuery();
    using SqlCommand conteo = new SqlCommand("SELECT (SELECT COUNT(*) FROM dbo.Articulos), (SELECT COUNT(*) FROM dbo.Empleados), (SELECT COUNT(*) FROM dbo.NotasVenta), (SELECT COUNT(*) FROM dbo.Ordenes)", copia);
    using SqlDataReader lector = conteo.ExecuteReader();
    lector.Read();
    Console.WriteLine("Restauración comprobada sin modificar la base del negocio");
    Console.WriteLine("Artículos " + lector.GetInt32(0) + ", empleados " + lector.GetInt32(1) + ", notas " + lector.GetInt32(2) + ", órdenes " + lector.GetInt32(3));
}
catch (Exception error)
{
    Console.Error.WriteLine("No se completó el respaldo, " + error.Message);
    Environment.ExitCode = 1;
}
