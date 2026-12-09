using Microsoft.Data.SqlClient;
using SGNS.Dominio;
using SGNS.Servicios;
using System.Text;

namespace ProyectoFinal_SGNS_Apache.Presentacion;

/// <summary>
/// muestra la agenda y permite preparar las órdenes de atención
/// </summary>
public partial class OrdenesForm : Form
{
    private readonly OrdenServicioGestion _servicio = null!;
    private readonly PapeleriaServicio _catalogo = null!;
    private readonly IdiomaServicio _idiomas = null!;
    private readonly ConfiguracionNegocio _configuracion = null!;
    private readonly ExportacionCsvServicio _exportacion = null!;
    private readonly List<DetalleOrden> _detalles = new List<DetalleOrden>();
    private int _id;
    private bool _cargando;
    private bool _cambios;

    /// <summary>
    /// prepara ordenes form con los datos necesarios
    /// </summary>
    public OrdenesForm()
    {
        InitializeComponent();
    }

    /// <summary>
    /// prepara ordenes form con los datos necesarios
    /// </summary>
    public OrdenesForm(OrdenServicioGestion servicio, PapeleriaServicio catalogo, IdiomaServicio idiomas, ConfiguracionNegocio configuracion, ExportacionCsvServicio exportacion) : this()
    {
        _servicio = servicio;
        _catalogo = catalogo;
        _idiomas = idiomas;
        colAgendaFolio.DataPropertyName = "Folio";
        colAgendaCliente.DataPropertyName = "Cliente";
        colAgendaEmpleado.DataPropertyName = "Empleado";
        colAgendaInicio.DataPropertyName = "Inicio";
        colAgendaEstado.DataPropertyName = "Estado";
        colAgendaTipo.DataPropertyName = "Tipo";
        colDetalleCodigo.DataPropertyName = "Codigo";
        colDetalleNombre.DataPropertyName = "Nombre";
        colDetalleCantidad.DataPropertyName = "Cantidad";
        colDetallePrecio.DataPropertyName = "Precio";
        colDetalleImporte.DataPropertyName = "Importe";
        _configuracion = configuracion;
        _exportacion = exportacion;
        cmbIdioma.SelectedIndex = idiomas.Idioma == "es" ? 0 : 1;
        cmbIdioma.SelectedIndexChanged += CambiarIdioma;
        btnActualizar.Click += Actualizar;
        btnClientes.Click += AbrirClientes;
        btnExportarCerradas.Click += Exportar;
        dgvAgenda.SelectionChanged += SeleccionarOrden;
        dgvAgenda.CellFormatting += FormatoAgenda;
        btnNuevo.Click += Nueva;
        btnEditarOrden.Click += Editar;
        btnIniciarOrden.Click += Iniciar;
        btnFinalizarOrden.Click += Finalizar;
        btnCancelarOrden.Click += Cancelar;
        btnAgregar.Click += Agregar;
        btnQuitar.Click += Quitar;
        btnNuevo2.Click += Nueva;
        btnGuardarOrden.Click += Guardar;
        chkActivas.CheckedChanged += ActualizarAgenda;
        cmbCliente.SelectedIndexChanged += CambiarCliente;
        cmbElemento.SelectedIndexChanged += Cambio;
        cmbEmpleado.SelectedIndexChanged += Cambio;
        cmbTipo.SelectedIndexChanged += CambioTipo;
        dtpInicio.ValueChanged += Cambio;
        dtpFin.ValueChanged += Cambio;
        txtDiagnostico.TextChanged += Cambio;
        _idiomas.IdiomaCambiado += Traducir;
        Load += Cargar;
        FormClosing += Cerrar;
        FormClosed += Liberar;
        KeyDown += Atajos;
        _cargando = true;
        Traducir(this, EventArgs.Empty);
        _cargando = false;
    }


    /// <summary>
    /// atiende la operación de ejecutar
    /// </summary>
    private void Ejecutar(Action accion)
    {
        try { accion(); }
        catch (SqlException) { Avisar("ErrorDatos", true); }
        catch (ArgumentException error) { Avisar(error.Message, true); }
        catch (InvalidOperationException error) { Avisar(error.Message, true); }
    }
    /// <summary>
    /// atiende la operación de avisar
    /// </summary>
    private void Avisar(string clave, bool error = false) { ControlesFormulario.Avisar(this, _idiomas, clave, error); }
    /// <summary>
    /// atiende la operación de descartar
    /// </summary>
    private bool Descartar() { return !_cambios || ControlesFormulario.Confirmar(this, _idiomas, "CambiosPendientes"); }
    /// <summary>
    /// carga los datos de la operación
    /// </summary>
    private void Cargar(object? sender, EventArgs e) { Ejecutar(Cargar); }
    /// <summary>
    /// carga los datos de la operación
    /// </summary>
    private void Cargar() { Opciones(); Limpiar(); CargarAgenda(); }
    /// <summary>
    /// actualiza los datos de la operación
    /// </summary>
    private void Actualizar(object? sender, EventArgs e) { Ejecutar(Refrescar); }
    /// <summary>
    /// atiende la operación de refrescar
    /// </summary>
    private void Refrescar() { Opciones(); Totales(); CargarAgenda(); }
    /// <summary>
    /// actualiza agenda
    /// </summary>
    private void ActualizarAgenda(object? sender, EventArgs e) { Ejecutar(CargarAgenda); }

    /// <summary>
    /// atiende la operación de opciones
    /// </summary>
    private void Opciones()
    {
        int cliente = (cmbCliente.SelectedItem as Cliente)?.Id ?? 0;
        int empleado = (cmbEmpleado.SelectedItem as Empleado)?.Id ?? 0;
        _cargando = true;
        cmbCliente.DisplayMember = "Nombre";
        cmbCliente.ValueMember = "Id";
        cmbCliente.DataSource = _servicio.BuscarClientes("");
        cmbCliente.SelectedIndex = -1;
        if (cliente > 0) cmbCliente.SelectedValue = cliente;
        cmbEmpleado.DisplayMember = "Nombre";
        cmbEmpleado.ValueMember = "Id";
        cmbEmpleado.DataSource = _catalogo.BuscarEmpleados();
        cmbEmpleado.SelectedIndex = -1;
        if (empleado > 0) cmbEmpleado.SelectedValue = empleado;
        cmbArticulo.DisplayMember = "Nombre";
        cmbArticulo.DataSource = _catalogo.BuscarArticulos("");
        CargarMateriales();
        _cargando = false;
    }
    /// <summary>
    /// carga materiales
    /// </summary>
    private void CargarMateriales()
    {
        int elemento = (cmbElemento.SelectedItem as ElementoAtencion)?.Id ?? 0;
        int cliente = (cmbCliente.SelectedItem as Cliente)?.Id ?? 0;
        cmbElemento.DisplayMember = "Nombre";
        cmbElemento.ValueMember = "Id";
        cmbElemento.DataSource = _servicio.BuscarElementos(cliente);
        cmbElemento.SelectedIndex = -1;
        if (elemento > 0) cmbElemento.SelectedValue = elemento;
    }
    /// <summary>
    /// carga agenda
    /// </summary>
    private void CargarAgenda()
    {
        List<OrdenServicio> ordenes = new List<OrdenServicio>();
        foreach (OrdenServicio orden in _servicio.BuscarOrdenes())
            if (!chkActivas.Checked || orden.Estado == "Pendiente" || orden.Estado == "EnProceso") ordenes.Add(orden);
        dgvAgenda.DataSource = ordenes;
        if (ordenes.Count == 0) txtResumen.Text = _idiomas.Obtener("SinRegistros");
    }
    /// <summary>
    /// atiende la operación de seleccionada
    /// </summary>
    private OrdenServicio Seleccionada()
    {
        if (dgvAgenda.SelectedRows.Count > 0 && dgvAgenda.SelectedRows[0].DataBoundItem is OrdenServicio orden) return orden;
        throw new ArgumentException("SeleccionarRegistro");
    }
    /// <summary>
    /// selecciona orden
    /// </summary>
    private void SeleccionarOrden(object? sender, EventArgs e)
    {
        if (dgvAgenda.SelectedRows.Count > 0) Ejecutar(MostrarResumen);
    }
    /// <summary>
    /// muestra resumen
    /// </summary>
    private void MostrarResumen()
    {
        OrdenServicio orden = Seleccionada();
        StringBuilder texto = new StringBuilder();
        texto.AppendLine(_idiomas.Obtener("Folio") + " " + orden.Folio);
        texto.AppendLine(_idiomas.Obtener("Cliente") + "  " + orden.Cliente);
        texto.AppendLine(_idiomas.Obtener("Elemento") + "  " + orden.Elemento);
        texto.AppendLine(_idiomas.Obtener("Empleado") + "  " + orden.Empleado);
        texto.AppendLine(orden.Inicio.ToString("dd/MM/yyyy HH:mm") + " — " + orden.Fin.ToString("HH:mm"));
        texto.AppendLine(_idiomas.Obtener(orden.Estado) + "  " + _idiomas.Obtener(orden.Tipo));
        texto.AppendLine();
        texto.AppendLine(orden.Diagnostico);
        texto.AppendLine();
        foreach (DetalleOrden detalle in _servicio.BuscarDetalle(orden.Id))
            texto.AppendLine(detalle.Codigo + "  " + detalle.Nombre + "  × " + detalle.Cantidad.ToString("0.##") + "  " + detalle.Importe.ToString("N2"));
        texto.AppendLine();
        texto.AppendLine(_idiomas.Obtener("Descuento") + "  " + orden.Descuento.ToString("N2"));
        texto.AppendLine(_idiomas.Obtener("Subtotal") + "  " + orden.Subtotal.ToString("N2"));
        texto.AppendLine(_idiomas.Obtener("ImpuestoVenta") + "  " + orden.Impuesto.ToString("N2"));
        texto.AppendLine(_idiomas.Obtener("Total") + "  " + orden.Total.ToString("N2") + " " + orden.Moneda);
        txtResumen.Text = texto.ToString();
    }
    /// <summary>
    /// abre clientes
    /// </summary>
    private void AbrirClientes(object? sender, EventArgs e)
    {
        using ClientesForm ventana = new ClientesForm(_servicio, _idiomas);
        ventana.ShowDialog(this);
        Ejecutar(Refrescar);
    }
    /// <summary>
    /// cambia cliente
    /// </summary>
    private void CambiarCliente(object? sender, EventArgs e)
    {
        if (_cargando) return;
        Ejecutar(CargarMateriales);
        Cambio(sender, e);
        Totales();
    }
    /// <summary>
    /// atiende la operación de cambio
    /// </summary>
    private void Cambio(object? sender, EventArgs e) { if (!_cargando) _cambios = true; }
    /// <summary>
    /// atiende la operación de cambio tipo
    /// </summary>
    private void CambioTipo(object? sender, EventArgs e) { Cambio(sender, e); if (!_cargando) Totales(); }
    /// <summary>
    /// atiende la operación de nueva
    /// </summary>
    private void Nueva(object? sender, EventArgs e) { if (Descartar()) { Limpiar(); tabOrdenes.SelectedIndex = 1; } }
    /// <summary>
    /// limpia los datos de la operación
    /// </summary>
    private void Limpiar()
    {
        _cargando = true;
        _id = 0;
        cmbCliente.SelectedIndex = -1;
        cmbElemento.DataSource = null;
        cmbEmpleado.SelectedIndex = -1;
        cmbTipo.SelectedIndex = 0;
        DateTime apertura = DateTime.Today.Add(TimeOnly.ParseExact(_configuracion.HoraApertura, "HH:mm").ToTimeSpan());
        dtpInicio.Value = apertura;
        dtpFin.Value = apertura.AddMinutes(30);
        txtDiagnostico.Clear();
        _detalles.Clear();
        MostrarDetalle();
        lblFolio.Text = _idiomas.Obtener("Nuevo");
        _cargando = false;
        _cambios = false;
    }
    /// <summary>
    /// atiende la operación de editar
    /// </summary>
    private void Editar(object? sender, EventArgs e) { Ejecutar(Editar); }
    /// <summary>
    /// atiende la operación de editar
    /// </summary>
    private void Editar()
    {
        OrdenServicio orden = Seleccionada();
        if (orden.Estado == "Finalizada" || orden.Estado == "Cancelada") throw new ArgumentException("OrdenCerrada");
        if (!Descartar()) return;
        Opciones();
        _cargando = true;
        _id = orden.Id;
        cmbCliente.SelectedValue = orden.ClienteId;
        CargarMateriales();
        cmbElemento.SelectedValue = orden.ElementoId;
        cmbEmpleado.SelectedValue = orden.EmpleadoId;
        cmbTipo.SelectedIndex = orden.Tipo == "Urgente" ? 1 : orden.Tipo == "Garantia" ? 2 : 0;
        dtpInicio.Value = orden.Inicio;
        dtpFin.Value = orden.Fin;
        txtDiagnostico.Text = orden.Diagnostico;
        _detalles.Clear();
        _detalles.AddRange(_servicio.BuscarDetalle(orden.Id));
        MostrarDetalle();
        lblFolio.Text = _idiomas.Obtener("Folio") + " " + orden.Folio;
        _cargando = false;
        _cambios = false;
        tabOrdenes.SelectedIndex = 1;
    }
    /// <summary>
    /// agrega los datos de la operación
    /// </summary>
    private void Agregar(object? sender, EventArgs e) { Ejecutar(Agregar); }
    /// <summary>
    /// agrega los datos de la operación
    /// </summary>
    private void Agregar()
    {
        if (cmbArticulo.SelectedItem is not Articulo articulo) throw new ArgumentException("ArticuloNoEncontrado");
        foreach (DetalleOrden detalle in _detalles)
            if (detalle.ArticuloId == articulo.Id) throw new ArgumentException("ArticuloRepetido");
        _detalles.Add(new DetalleOrden { ArticuloId=articulo.Id, Codigo=articulo.Codigo, Nombre=articulo.Nombre, Precio=articulo.Precio, Cantidad=nudCantidad.Value, EsServicio=articulo.EsServicio });
        _cambios = true;
        MostrarDetalle();
    }
    /// <summary>
    /// quita los datos de la operación
    /// </summary>
    private void Quitar(object? sender, EventArgs e)
    {
        if (dgvDetalle.SelectedRows.Count == 0) { Avisar("SeleccionarRegistro", true); return; }
        _detalles.Remove((DetalleOrden)dgvDetalle.SelectedRows[0].DataBoundItem!);
        _cambios = true;
        MostrarDetalle();
    }
    /// <summary>
    /// atiende la operación de capturar
    /// </summary>
    private OrdenServicio Capturar()
    {
        return new OrdenServicio { Id=_id, ClienteId=(cmbCliente.SelectedItem as Cliente)?.Id ?? 0, ElementoId=(cmbElemento.SelectedItem as ElementoAtencion)?.Id ?? 0, EmpleadoId=(cmbEmpleado.SelectedItem as Empleado)?.Id ?? 0, Inicio=dtpInicio.Value, Fin=dtpFin.Value, Diagnostico=txtDiagnostico.Text, Tipo=cmbTipo.SelectedIndex == 1 ? "Urgente" : cmbTipo.SelectedIndex == 2 ? "Garantia" : "Estandar", Detalles=new List<DetalleOrden>(_detalles) };
    }
    /// <summary>
    /// muestra detalle
    /// </summary>
    private void MostrarDetalle()
    {
        dgvDetalle.DataSource = null;
        dgvDetalle.DataSource = new List<DetalleOrden>(_detalles);
        Totales();
    }
    /// <summary>
    /// atiende la operación de totales
    /// </summary>
    private void Totales()
    {
        OrdenServicio orden = Capturar();
        CalculoOrden.Calcular(orden, (cmbCliente.SelectedItem as Cliente)?.Membresia ?? false, _configuracion);
        lblTotales.Text = _idiomas.Obtener("Descuento") + " " + orden.Descuento.ToString("N2") + "     " + _idiomas.Obtener("Subtotal") + " " + orden.Subtotal.ToString("N2") + "     " + _idiomas.Obtener("ImpuestoVenta") + " " + orden.Impuesto.ToString("N2") + "     " + _idiomas.Obtener("Total") + " " + orden.Total.ToString("N2") + " " + orden.Moneda;
    }
    /// <summary>
    /// guarda los datos de la operación
    /// </summary>
    private void Guardar(object? sender, EventArgs e) { Ejecutar(Guardar); }
    /// <summary>
    /// guarda los datos de la operación
    /// </summary>
    private void Guardar()
    {
        OrdenServicio orden = Capturar();
        _servicio.GuardarOrden(orden);
        Limpiar();
        CargarAgenda();
        tabOrdenes.SelectedIndex = 0;
        Avisar("OrdenGuardada");
    }
    /// <summary>
    /// atiende la operación de iniciar
    /// </summary>
    private void Iniciar(object? sender, EventArgs e) { Ejecutar(Iniciar); }
    /// <summary>
    /// atiende la operación de iniciar
    /// </summary>
    private void Iniciar() { Estado("EnProceso"); }
    /// <summary>
    /// atiende la operación de finalizar
    /// </summary>
    private void Finalizar(object? sender, EventArgs e) { Ejecutar(Finalizar); }
    /// <summary>
    /// atiende la operación de finalizar
    /// </summary>
    private void Finalizar() { Estado("Finalizada"); }
    /// <summary>
    /// cancela los datos de la operación
    /// </summary>
    private void Cancelar(object? sender, EventArgs e) { Ejecutar(Cancelar); }
    /// <summary>
    /// cancela los datos de la operación
    /// </summary>
    private void Cancelar() { Estado("Cancelada"); }
    /// <summary>
    /// atiende la operación de estado
    /// </summary>
    private void Estado(string estado)
    {
        OrdenServicio orden = Seleccionada();
        if (!ControlesFormulario.Confirmar(this, _idiomas, "ConfirmarEstadoOrden")) return;
        _servicio.CambiarEstado(orden.Id, estado);
        CargarAgenda();
    }
    /// <summary>
    /// atiende la operación de formato agenda
    /// </summary>
    private void FormatoAgenda(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || dgvAgenda.Rows[e.RowIndex].DataBoundItem is not OrdenServicio orden) return;
        Color color = Color.White;
        if (orden.Estado == "Finalizada") color = Color.Honeydew;
        else if (orden.Estado == "Cancelada") color = Color.Gainsboro;
        else if (orden.Tipo == "Urgente" || orden.Inicio < DateTime.Now) color = Color.MistyRose;
        else if (orden.Estado == "EnProceso") color = Color.LightCyan;
        else color = Color.LightYellow;
        e.CellStyle.BackColor = color;
        string columna = dgvAgenda.Columns[e.ColumnIndex].DataPropertyName;
        if ((columna == "Estado" || columna == "Tipo") && e.Value is string clave) { e.Value = _idiomas.Obtener(clave); e.FormattingApplied = true; }
    }
    /// <summary>
    /// cambia idioma
    /// </summary>
    private void CambiarIdioma(object? sender, EventArgs e) { _idiomas.Cambiar(cmbIdioma.SelectedIndex == 0 ? "es" : "en"); }

    /// <summary>
    /// exporta los totales de las órdenes finalizadas
    /// </summary>
    private void Exportar(object? sender, EventArgs e)
    {
        try
        {
            _exportacion.ExportarFinalizadas(_servicio.BuscarOrdenes());
            Avisar("CsvExportado");
        }
        catch (SqlException) { Avisar("ErrorDatos", true); }
        catch (ArgumentException error) { Avisar(error.Message, true); }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            Avisar("ErrorArchivo", true);
        }
    }
    /// <summary>
    /// traduce los datos de la operación
    /// </summary>
    private void Traducir(object? sender, EventArgs e)
    {
        Text = _idiomas.Obtener("Ordenes");
        ControlesFormulario.Traducir(this, _idiomas);
        cmbIdioma.SelectedIndex = _idiomas.Idioma == "es" ? 0 : 1;
        bool cargando = _cargando;
        _cargando = true;
        int tipo = Math.Max(0, cmbTipo.SelectedIndex);
        cmbTipo.Items.Clear();
        cmbTipo.Items.AddRange(new object[] { _idiomas.Obtener("Estandar"), _idiomas.Obtener("Urgente"), _idiomas.Obtener("Garantia") });
        cmbTipo.SelectedIndex = tipo;
        _cargando = cargando;
        dgvAgenda.Invalidate();
        lblFolio.Text = _id == 0 ? _idiomas.Obtener("Nuevo") : _idiomas.Obtener("Folio") + " " + _id.ToString("D5");
        Totales();
        if (dgvAgenda.SelectedRows.Count > 0) Ejecutar(MostrarResumen);
        else txtResumen.Text = _idiomas.Obtener("SinRegistros");
    }
    /// <summary>
    /// atiende la operación de cerrar
    /// </summary>
    private void Cerrar(object? sender, FormClosingEventArgs e) { e.Cancel = !Descartar(); }
    /// <summary>
    /// atiende la operación de liberar
    /// </summary>
    private void Liberar(object? sender, FormClosedEventArgs e) { _idiomas.IdiomaCambiado -= Traducir; }
    /// <summary>
    /// atiende la operación de atajos
    /// </summary>
    private void Atajos(object? sender, KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.S) { Ejecutar(Guardar); e.SuppressKeyPress = true; }
        if (e.KeyCode == Keys.Escape) Close();
    }
}
