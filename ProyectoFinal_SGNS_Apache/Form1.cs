using SGNS.Dominio;
using SGNS.Servicios;
using SGNS.Datos;
using Microsoft.Data.SqlClient;
using ProyectoFinal_SGNS_Apache.Presentacion;
using ProyectoFinal_SGNS_Apache.Servicios;

namespace ProyectoFinal_SGNS_Apache;

/// <summary>
/// presenta el inicio y permite editar la configuración del negocio
/// </summary>
public partial class Form1 : Form
{
    private readonly IdiomaServicio _idiomas = new IdiomaServicio();
    private readonly ConfiguracionServicio _servicio;
    private ConfiguracionNegocio _configuracion = new ConfiguracionNegocio();
    private bool _cargando;
    private bool _cambiosPendientes;
    private bool _archivoValido;

    /// <summary>
    /// inicializa los controles y conecta sus eventos
    /// </summary>
    public Form1()
    {
        InitializeComponent();
        string carpeta = RutasProyecto.ObtenerCarpeta();
        string ruta = Path.Combine(carpeta, "appsettings.json");
        _servicio = new ConfiguracionServicio(ruta);
        AppDomain.CurrentDomain.SetData("DataDirectory", Path.Combine(carpeta, "Datos"));
        _idiomas.IdiomaCambiado += IdiomaCambiado;
        cmbIdioma.SelectedIndex = 0;
        cmbIdioma.SelectedIndexChanged += CambiarIdioma;
        btnGuardar.Click += GuardarConfiguracion;
        btnRestablecer.Click += DeshacerCambios;
        btnSalir.Click += Salir;
        btnAbrirConfiguracion.Click += AbrirConfiguracion;
        btnVentas.Click += AbrirPapeleria;
        btnOrdenes.Click += AbrirOrdenes;
        btnCatalogoCsv.Click += AbrirCsv;
        txtNombre.TextChanged += MarcarCambio;
        nudImpuesto.ValueChanged += MarcarCambio;
        nudUrgente.ValueChanged += MarcarCambio;
        nudMembresia.ValueChanged += MarcarCambio;
        dtpApertura.ValueChanged += MarcarCambio;
        dtpCierre.ValueChanged += MarcarCambio;
        cmbMoneda.SelectedIndexChanged += MarcarCambio;
        cmbIdiomaPredeterminado.SelectedIndexChanged += MarcarCambio;
        Load += CargarVentana;
        FormClosing += CerrarVentana;
        KeyDown += AtajosTeclado;
        TraducirControles(this);
    }

    /// <summary>
    /// carga el json antes de permitir modificaciones
    /// </summary>
    private void CargarVentana(object? sender, EventArgs e)
    {
        try
        {
            _configuracion = _servicio.Cargar();
            _archivoValido = true;
            _idiomas.Cambiar(_configuracion.Idioma);
            cmbIdioma.SelectedIndex = _configuracion.Idioma == "es" ? 0 : 1;
            MostrarConfiguracion();
        }
        catch (Exception error) when (error is IOException || error is InvalidDataException || error is UnauthorizedAccessException || error is System.Text.Json.JsonException)
        {
            btnGuardar.Enabled = false;
            grpDatos.Enabled = false;
            grpPreferencias.Enabled = false;
            MostrarMensaje("ErrorArchivo", true);
        }
    }

    /// <summary>
    /// copia los valores guardados a los controles sin marcar cambios
    /// </summary>
    private void MostrarConfiguracion()
    {
        _cargando = true;
        txtNombre.Text = _configuracion.NombreNegocio;
        nudImpuesto.Value = _configuracion.TasaImpuesto * 100;
        nudUrgente.Value = _configuracion.RecargoUrgente * 100;
        nudMembresia.Value = _configuracion.DescuentoMembresia * 100;
        dtpApertura.Value = DateTime.Today.Add(TimeOnly.ParseExact(_configuracion.HoraApertura, "HH:mm").ToTimeSpan());
        dtpCierre.Value = DateTime.Today.Add(TimeOnly.ParseExact(_configuracion.HoraCierre, "HH:mm").ToTimeSpan());
        cmbMoneda.SelectedItem = _configuracion.Moneda;
        cmbIdiomaPredeterminado.SelectedIndex = _configuracion.Idioma == "es" ? 0 : 1;
        _cargando = false;
        _cambiosPendientes = false;
        ActualizarInicio();
    }

    /// <summary>
    /// actualiza el resumen con los últimos datos guardados
    /// </summary>
    private void ActualizarInicio()
    {
        Text = _configuracion.NombreNegocio + " | " + _idiomas.Obtener("Aplicacion");
        lblNegocio.Text = _configuracion.NombreNegocio;
        lblHorarioValor.Text = _configuracion.HoraApertura + " – " + _configuracion.HoraCierre;
        lblImpuestoValor.Text = (_configuracion.TasaImpuesto * 100).ToString("0.##") + " %";
        lblMonedaValor.Text = _configuracion.Moneda;
    }

    /// <summary>
    /// captura los controles el servicio valida y escribe
    /// </summary>
    private void GuardarConfiguracion(object? sender, EventArgs e)
    {
        if (!_archivoValido) return;
        ConfiguracionNegocio nueva = new ConfiguracionNegocio();
        nueva.NombreNegocio = txtNombre.Text.Trim();
        nueva.TasaImpuesto = nudImpuesto.Value / 100;
        nueva.RecargoUrgente = nudUrgente.Value / 100;
        nueva.DescuentoMembresia = nudMembresia.Value / 100;
        nueva.HoraApertura = dtpApertura.Value.ToString("HH:mm");
        nueva.HoraCierre = dtpCierre.Value.ToString("HH:mm");
        nueva.Moneda = cmbMoneda.Text;
        nueva.Idioma = cmbIdiomaPredeterminado.SelectedIndex == 0 ? "es" : "en";
        nueva.CadenaConexion = _configuracion.CadenaConexion;
        string error = _servicio.Validar(nueva);
        if (error != "")
        {
            MostrarMensaje(error, true);
            return;
        }
        try
        {
            _servicio.Guardar(nueva);
            _configuracion = nueva;
            _cambiosPendientes = false;
            _idiomas.Cambiar(nueva.Idioma);
            cmbIdioma.SelectedIndex = nueva.Idioma == "es" ? 0 : 1;
            ActualizarInicio();
            MostrarMensaje("Guardado", false);
        }
        catch (Exception excepcion) when (excepcion is IOException || excepcion is UnauthorizedAccessException)
        {
            MostrarMensaje("ErrorArchivo", true);
        }
    }

    /// <summary>
    /// vuelve a los valores guardados
    /// </summary>
    private void DeshacerCambios(object? sender, EventArgs e)
    {
        if (_archivoValido && ConfirmarDescarte()) MostrarConfiguracion();
    }

    /// <summary>
    /// registra modificaciones del usuario
    /// </summary>
    private void MarcarCambio(object? sender, EventArgs e)
    {
        if (!_cargando) _cambiosPendientes = true;
    }

    /// <summary>
    /// cambia solo el idioma visible el inicial se guarda desde configuración
    /// </summary>
    private void CambiarIdioma(object? sender, EventArgs e)
    {
        _idiomas.Cambiar(cmbIdioma.SelectedIndex == 0 ? "es" : "en");
    }

    /// <summary>
    /// responde al evento propio del servicio de traducciones
    /// </summary>
    private void IdiomaCambiado(object? sender, EventArgs e)
    {
        cmbIdioma.SelectedIndex = _idiomas.Idioma == "es" ? 0 : 1;
        TraducirControles(this);
        ActualizarInicio();
    }

    /// <summary>
    /// traduce los controles mediante su clave tag
    /// </summary>
    private void TraducirControles(Control contenedor)
    {
        foreach (Control control in contenedor.Controls)
        {
            if (control.Tag is string clave) control.Text = _idiomas.Obtener(clave);
            TraducirControles(control);
        }
    }

    /// <summary>
    /// muestra un diálogo en el idioma actual
    /// </summary>
    private void MostrarMensaje(string clave, bool esError)
    {
        ControlesFormulario.Avisar(this, _idiomas, clave, esError);
    }

    /// <summary>
    /// pide confirmación antes de perder datos capturados
    /// </summary>
    private bool ConfirmarDescarte()
    {
        if (!_cambiosPendientes) return true;
        return ControlesFormulario.Confirmar(this, _idiomas, "CambiosPendientes");
    }

    /// <summary>
    /// abre las preferencias desde el inicio
    /// </summary>
    private void AbrirConfiguracion(object? sender, EventArgs e)
    {
        tabPrincipal.SelectedTab = tabConfiguracion;
        txtNombre.Focus();
    }

    /// <summary>
    /// prepara la base local antes de abrir los módulos del mostrador
    /// </summary>
    private void AbrirPapeleria(object? sender, EventArgs e)
    {
        if (!_archivoValido) { MostrarMensaje("ErrorArchivo", true); return; }
        try
        {
            UseWaitCursor = true;
            BaseDatos datos = new BaseDatos(_configuracion.CadenaConexion, Path.Combine(RutasProyecto.ObtenerCarpeta(), "Datos"));
            datos.Inicializar();
            PapeleriaRepositorio repositorio = new PapeleriaRepositorio(datos.CadenaConexion);
            PapeleriaServicio servicio = new PapeleriaServicio(repositorio);
            UseWaitCursor = false;
            using PapeleriaForm ventana = new PapeleriaForm(servicio, _idiomas, _configuracion);
            ventana.ShowDialog(this);
        }
        catch (Exception error) when (error is SqlException || error is IOException || error is UnauthorizedAccessException)
        {
            MostrarMensaje("ErrorDatos", true);
        }
        finally { UseWaitCursor = false; }
    }

    /// <summary>
    /// abre las órdenes con los datos del negocio
    /// </summary>
    private void AbrirOrdenes(object? sender, EventArgs e)
    {
        if (!_archivoValido) { MostrarMensaje("ErrorArchivo", true); return; }
        try
        {
            UseWaitCursor = true;
            BaseDatos datos = new BaseDatos(_configuracion.CadenaConexion, Path.Combine(RutasProyecto.ObtenerCarpeta(), "Datos"));
            datos.Inicializar();
            PapeleriaRepositorio catalogo = new PapeleriaRepositorio(datos.CadenaConexion);
            OrdenServicioGestion servicio = new OrdenServicioGestion(new OrdenRepositorio(datos.CadenaConexion), catalogo, _configuracion);
            UseWaitCursor = false;
            ExportacionCsvServicio exportacion = new ExportacionCsvServicio(Path.Combine(RutasProyecto.ObtenerCarpeta(), "Archivos", "Exportaciones"));
            using OrdenesForm ventana = new OrdenesForm(servicio, new PapeleriaServicio(catalogo), _idiomas, _configuracion, exportacion);
            ventana.ShowDialog(this);
        }
        catch (Exception error) when (error is SqlException || error is IOException || error is UnauthorizedAccessException)
        {
            MostrarMensaje("ErrorDatos", true);
        }
        finally { UseWaitCursor = false; }
    }

    /// <summary>
    /// abre la revisión del catálogo antes de aplicar sus cambios
    /// </summary>
    private void AbrirCsv(object? sender, EventArgs e)
    {
        if (!_archivoValido) { MostrarMensaje("ErrorArchivo", true); return; }
        try
        {
            UseWaitCursor = true;
            string carpeta = RutasProyecto.ObtenerCarpeta();
            BaseDatos datos = new BaseDatos(_configuracion.CadenaConexion, Path.Combine(carpeta, "Datos"));
            datos.Inicializar();
            ImportacionCsvServicio servicio = new ImportacionCsvServicio(new CatalogoCsvRepositorio(datos.CadenaConexion), Path.Combine(carpeta, "Archivos", "Importaciones"));
            UseWaitCursor = false;
            using CsvForm ventana = new CsvForm(servicio, _idiomas);
            ventana.ShowDialog(this);
        }
        catch (Exception error) when (error is SqlException || error is IOException || error is UnauthorizedAccessException)
        {
            MostrarMensaje("ErrorDatos", true);
        }
        finally { UseWaitCursor = false; }
    }

    /// <summary>
    /// cierra la ventana
    /// </summary>
    private void Salir(object? sender, EventArgs e) { Close(); }

    /// <summary>
    /// protege los cambios pendientes al cerrar
    /// </summary>
    private void CerrarVentana(object? sender, FormClosingEventArgs e)
    {
        e.Cancel = !ConfirmarDescarte();
        if (!e.Cancel) _idiomas.IdiomaCambiado -= IdiomaCambiado;
    }

    /// <summary>
    /// guarda con control y s y sale con escape
    /// </summary>
    private void AtajosTeclado(object? sender, KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.S)
        {
            GuardarConfiguracion(sender, e);
            e.SuppressKeyPress = true;
        }
        if (e.KeyCode == Keys.Escape) Close();
    }
}

