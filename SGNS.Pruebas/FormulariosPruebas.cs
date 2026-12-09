using Microsoft.VisualStudio.TestTools.UnitTesting;
using ProyectoFinal_SGNS_Apache.Presentacion;
using SGNS.Dominio;
using SGNS.Servicios;

namespace SGNS.Pruebas;

/// <summary>
/// comprueba que el diseño no necesita una conexión ni servicios al abrirse
/// </summary>
[TestClass]
public class FormulariosPruebas
{
    /// <summary>
    /// comprueba que los formularios se crean sin servicios para el disenador
    /// </summary>
    [TestMethod]
    public void LosFormulariosSeCreanSinServiciosParaElDisenador()
    {
        EnHiloVisual(() =>
        {
            using PapeleriaForm ventas = new PapeleriaForm();
            using ClientesForm clientes = new ClientesForm();
            using OrdenesForm ordenes = new OrdenesForm();
            using CsvForm csv = new CsvForm();
            foreach (Form ventana in new Form[] { ventas, clientes, ordenes, csv })
            {
                Assert.IsTrue(ventana.Controls.Count > 0);
                foreach (Control control in Controles(ventana))
                    Assert.IsFalse(string.IsNullOrWhiteSpace(control.Name), ventana.Name + " contiene un control sin nombre");
            }
            Assert.AreEqual(2, Controles(ordenes).OfType<DateTimePicker>().Count());
            Assert.IsTrue(Controles(ventas).OfType<DataGridView>().All(tabla => tabla.Columns.Count > 0));
        });
    }

    /// <summary>
    /// cambiar el idioma conserva las mismas instancias que creó el diseñador
    /// </summary>
    [TestMethod]
    public void ElCambioDeIdiomaConservaLosControlesDelDiseno()
    {
        EnHiloVisual(() =>
        {
            IdiomaServicio idiomas = new IdiomaServicio();
            ConfiguracionNegocio configuracion = new ConfiguracionNegocio();
            using PapeleriaForm ventas = new PapeleriaForm(null!, idiomas, configuracion);
            using ClientesForm clientes = new ClientesForm(null!, idiomas);
            using OrdenesForm ordenes = new OrdenesForm(null!, null!, idiomas, configuracion, null!);
            using CsvForm csv = new CsvForm(null!, idiomas);
            List<Control> controles = new List<Control>();
            foreach (Form ventana in new Form[] { ventas, clientes, ordenes, csv }) controles.AddRange(Controles(ventana));
            foreach (string idioma in new[] { "en", "es" })
            {
                idiomas.Cambiar(idioma);
                Assert.AreEqual("MXN", controles.Single(control => control.Name == "lblMonedaValor").Text);
                foreach (Control control in controles)
                {
                    Assert.IsFalse(control.IsDisposed);
                    if (control.Tag is string clave) Assert.AreEqual(idiomas.Obtener(clave), control.Text);
                    if (control is DataGridView tabla)
                        foreach (DataGridViewColumn columna in tabla.Columns)
                            Assert.AreEqual(idiomas.Obtener((string)columna.Tag!), columna.HeaderText);
                    if (control.Name == "cmbIdioma") Assert.AreEqual(idioma == "es" ? 0 : 1, ((ComboBox)control).SelectedIndex);
                }
            }
        });
    }

    /// <summary>
    /// atiende la operación de controles
    /// </summary>
    private static List<Control> Controles(Control padre)
    {
        List<Control> resultado = new List<Control>();
        foreach (Control control in padre.Controls)
        {
            resultado.Add(control);
            if (control is TabControl || control is TabPage || control is Panel || control is GroupBox)
                resultado.AddRange(Controles(control));
        }
        return resultado;
    }

    /// <summary>
    /// atiende la operación de en hilo visual
    /// </summary>
    private static void EnHiloVisual(Action accion)
    {
        Exception? error = null;
        Thread hilo = new Thread(() =>
        {
            try { accion(); }
            catch (Exception excepcion) { error = excepcion; }
        });
        hilo.SetApartmentState(ApartmentState.STA);
        hilo.Start();
        Assert.IsTrue(hilo.Join(TimeSpan.FromSeconds(20)), "la revisión del formulario no terminó");
        if (error != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();
    }
}
