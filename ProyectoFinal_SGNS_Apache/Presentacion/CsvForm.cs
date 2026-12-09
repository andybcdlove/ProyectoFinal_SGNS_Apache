using Microsoft.Data.SqlClient;
using SGNS.Dominio;
using SGNS.Servicios;

namespace ProyectoFinal_SGNS_Apache.Presentacion;

/// <summary>
/// permite revisar las filas del archivo antes de actualizar el catálogo
/// </summary>
public partial class CsvForm : Form
{
    private readonly ImportacionCsvServicio _servicio = null!;
    private readonly IdiomaServicio _idiomas = null!;
    private ResultadoCsv? _resultado;
    private ResultadoImportacionCsv? _importacion;

    /// <summary>
    /// prepara csv form con los datos necesarios
    /// </summary>
    public CsvForm()
    {
        InitializeComponent();
    }

    /// <summary>
    /// prepara csv form con los datos necesarios
    /// </summary>
    public CsvForm(ImportacionCsvServicio servicio, IdiomaServicio idiomas) : this()
    {
        _servicio = servicio;
        _idiomas = idiomas;
        colValidosLinea.DataPropertyName = "Linea";
        colValidosCodigo.DataPropertyName = "Codigo";
        colValidosNombre.DataPropertyName = "Nombre";
        colValidosPrecio.DataPropertyName = "Precio";
        colValidosExistencia.DataPropertyName = "Existencia";
        colValidosUbicacion.DataPropertyName = "Ubicacion";
        colValidosEsServicio.DataPropertyName = "EsServicio";
        colErroresLinea.DataPropertyName = "Linea";
        colErroresCodigo.DataPropertyName = "Codigo";
        colErroresClave.DataPropertyName = "Clave";
        cmbIdioma.SelectedIndex = idiomas.Idioma == "es" ? 0 : 1;
        cmbIdioma.SelectedIndexChanged += CambiarIdioma;
        btnElegirCsv.Click += Elegir;
        dgvErrores.CellFormatting += TraducirError;
        btnAplicar.Click += Aplicar;
        _idiomas.IdiomaCambiado += Traducir;
        FormClosed += Liberar;
        KeyDown += Atajos;
        Traducir(this, EventArgs.Empty);
    }

    /// <summary>
    /// muestra las filas válidas y los errores sin modificar la base
    /// </summary>
    private void Elegir(object? sender, EventArgs e)
    {
        using OpenFileDialog dialogo = new OpenFileDialog();
        dialogo.Title = _idiomas.Obtener("ElegirCsv");
        dialogo.Filter = _idiomas.Obtener("FiltroCsv");
        dialogo.CheckFileExists = true;
        dialogo.Multiselect = false;
        if (dialogo.ShowDialog(this) != DialogResult.OK) return;
        btnAplicar.Enabled = false;
        _resultado = null;
        _importacion = null;
        dgvValidos.DataSource = null;
        dgvErrores.DataSource = null;
        lblArchivo.Text = Path.GetFileName(dialogo.FileName);
        Ejecutar(() =>
        {
            _resultado = _servicio.Previsualizar(dialogo.FileName);
            dgvValidos.DataSource = _resultado.Validos;
            dgvErrores.DataSource = _resultado.Errores;
            btnAplicar.Enabled = _resultado.Validos.Count > 0;
        });
        Resumen();
    }

    /// <summary>
    /// solicita confirmar el lote revisado antes de sincronizarlo
    /// </summary>
    private void Aplicar(object? sender, EventArgs e)
    {
        if (_resultado == null || !btnAplicar.Enabled) return;
        if (!ControlesFormulario.Confirmar(this, _idiomas, "ConfirmarCsv")) return;
        Ejecutar(() =>
        {
            _importacion = _servicio.Aplicar(_resultado);
            btnAplicar.Enabled = false;
            Resumen();
            ControlesFormulario.Avisar(this, _idiomas, "CsvAplicado");
        });
    }

    /// <summary>
    /// presenta errores de archivo y de conexión en el idioma actual
    /// </summary>
    private void Ejecutar(Action accion)
    {
        try { UseWaitCursor = true; accion(); }
        catch (SqlException) { ControlesFormulario.Avisar(this, _idiomas, "ErrorDatos", true); }
        catch (ArgumentException error) { ControlesFormulario.Avisar(this, _idiomas, error.Message, true); }
        catch (InvalidOperationException error) { ControlesFormulario.Avisar(this, _idiomas, error.Message, true); }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            ControlesFormulario.Avisar(this, _idiomas, "ErrorArchivo", true);
        }
        finally { UseWaitCursor = false; }
    }

    /// <summary>
    /// atiende la operación de resumen
    /// </summary>
    private void Resumen()
    {
        if (_importacion != null)
            lblResumen.Text = _idiomas.Obtener("CsvInsertados") + " " + _importacion.Insertados + "     " + _idiomas.Obtener("CsvActualizados") + " " + _importacion.Actualizados;
        else if (_resultado != null)
            lblResumen.Text = _idiomas.Obtener("CsvValidos") + " " + _resultado.Validos.Count + "     " + _idiomas.Obtener("CsvErrores") + " " + _resultado.Errores.Count;
        else lblResumen.Text = _idiomas.Obtener("CsvSinSeleccion");
    }

    /// <summary>
    /// traduce error
    /// </summary>
    private void TraducirError(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (dgvErrores.Columns[e.ColumnIndex].DataPropertyName == "Clave" && e.Value is string clave)
        {
            e.Value = _idiomas.Obtener(clave);
            e.FormattingApplied = true;
        }
    }

    /// <summary>
    /// cambia idioma
    /// </summary>
    private void CambiarIdioma(object? sender, EventArgs e) { _idiomas.Cambiar(cmbIdioma.SelectedIndex == 0 ? "es" : "en"); }
    /// <summary>
    /// traduce los datos de la operación
    /// </summary>
    private void Traducir(object? sender, EventArgs e)
    {
        Text = _idiomas.Obtener("CatalogoCsv");
        ControlesFormulario.Traducir(this, _idiomas);
        cmbIdioma.SelectedIndex = _idiomas.Idioma == "es" ? 0 : 1;
        dgvErrores.Invalidate();
        Resumen();
    }
    /// <summary>
    /// atiende la operación de liberar
    /// </summary>
    private void Liberar(object? sender, FormClosedEventArgs e) { _idiomas.IdiomaCambiado -= Traducir; }
    /// <summary>
    /// atiende la operación de atajos
    /// </summary>
    private void Atajos(object? sender, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); }
}
