using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SGNS.Datos;
using SGNS.Dominio;

namespace SGNS.Pruebas;

/// <summary>
/// comprueba la carga inicial y que abrir otra vez no repita las ventas
/// </summary>
[TestClass]
public class DatosEjemploPruebas
{
    /// <summary>
    /// comprueba que los ejemplos conservan totales ystock al reabrir
    /// </summary>
    [TestMethod]
    public void LosEjemplosConservanTotalesYStockAlReabrir()
    {
        DirectoryInfo? carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta != null && !File.Exists(Path.Combine(carpeta.FullName, "SGNS.Pruebas.csproj"))) carpeta = carpeta.Parent;
        Assert.IsNotNull(carpeta);
        BaseDatos datos = new BaseDatos(new ConfiguracionNegocio().CadenaConexion,
            Path.Combine(carpeta.FullName, "DatosEjemplosPruebas"));
        datos.Inicializar();
        datos.Inicializar();
        using SqlConnection conexion = new SqlConnection(datos.CadenaConexion);
        conexion.Open();
        Assert.AreEqual(5m, Leer(conexion, "SELECT COUNT(*) FROM dbo.NotasVenta"));
        Assert.AreEqual(3m, Leer(conexion, "SELECT COUNT(*) FROM dbo.Ordenes"));
        Assert.AreEqual(103m, Leer(conexion, "SELECT Existencia FROM dbo.Articulos WHERE Codigo = '7501122334451'"));
        Assert.AreEqual(66m, Leer(conexion, "SELECT Existencia FROM dbo.Articulos WHERE Codigo = '7501122334474'"));
        Assert.AreEqual(-5m, Leer(conexion, "SELECT SUM(Cantidad) FROM dbo.MovimientosStock"));
        Assert.AreEqual(0m, Leer(conexion, "SELECT COUNT(*) FROM dbo.NotasVenta n WHERE Total <> Subtotal + Impuesto OR Total <> (SELECT SUM(Cantidad * Precio) FROM dbo.DetallesVenta WHERE NotaId = n.Id)"));
        Assert.AreEqual(0m, Leer(conexion, "SELECT COUNT(*) FROM dbo.Ordenes o WHERE Total <> Subtotal + Impuesto OR Total <> (SELECT SUM(Cantidad * Precio) FROM dbo.DetallesOrden WHERE OrdenId = o.Id)"));
        Assert.AreEqual(5m, Leer(conexion, "SELECT COUNT(*) FROM dbo.Empleados WHERE Nombre IN (N'Carlos Pérez', N'Laura García', N'Ana López', N'Luis Hernández', N'Sofía Martínez')"));
        Assert.AreEqual(0m, Leer(conexion, "SELECT COUNT(*) FROM dbo.Ordenes a JOIN dbo.Ordenes b ON a.Id < b.Id AND a.EmpleadoId = b.EmpleadoId AND a.Inicio < b.Fin AND a.Fin > b.Inicio"));
    }

    /// <summary>
    /// lee los datos de la operación
    /// </summary>
    private static decimal Leer(SqlConnection conexion, string consulta)
    {
        using SqlCommand comando = new SqlCommand(consulta, conexion);
        return Convert.ToDecimal(comando.ExecuteScalar());
    }
}
