using Microsoft.Data.SqlClient;
using SGNS.Dominio;
using SGNS.Servicios;

namespace ProyectoFinal_SGNS_Apache.Presentacion;

/// <summary>
/// muestra el inventario y permite registrar ventas de mostrador
/// </summary>
public partial class PapeleriaForm : Form
{
    private readonly PapeleriaServicio _servicio = null!;
    private readonly IdiomaServicio _idiomas = null!;
    private readonly ConfiguracionNegocio _configuracion = null!;
    private List<Articulo> _articulos = new List<Articulo>();
    private readonly List<DetalleVenta> _carrito = new List<DetalleVenta>();
    private int _articuloId;
    private int _empleadoId;
    private bool _cargando;
    private bool _cambioArticulo;
    private bool _cambioEmpleado;

    /// <summary>
    /// prepara papeleria form con los datos necesarios
    /// </summary>
    public PapeleriaForm()
    {
        InitializeComponent();
    }

    /// <summary>
    /// prepara papeleria form con los datos necesarios
    /// </summary>
    public PapeleriaForm(PapeleriaServicio servicio, IdiomaServicio idiomas, ConfiguracionNegocio configuracion) : this()
    {
        _servicio = servicio;
        _idiomas = idiomas;
        colArticulosCodigo.DataPropertyName = "Codigo";
        colArticulosNombre.DataPropertyName = "Nombre";
        colArticulosPrecio.DataPropertyName = "Precio";
        colArticulosExistencia.DataPropertyName = "Existencia";
        colArticulosEsServicio.DataPropertyName = "EsServicio";
        colArticulosUbicacion.DataPropertyName = "Ubicacion";
        colEmpleadosNombre.DataPropertyName = "Nombre";
        colEmpleadosPuesto.DataPropertyName = "Puesto";
        colVentaCodigo.DataPropertyName = "Codigo";
        colVentaNombre.DataPropertyName = "Nombre";
        colVentaCantidad.DataPropertyName = "Cantidad";
        colVentaPrecio.DataPropertyName = "Precio";
        colVentaImporte.DataPropertyName = "Importe";
        colNotasFolio.DataPropertyName = "Folio";
        colNotasFecha.DataPropertyName = "Fecha";
        colNotasEmpleado.DataPropertyName = "Empleado";
        colNotasEstatus.DataPropertyName = "Estatus";
        colNotasMoneda.DataPropertyName = "Moneda";
        colNotasTotal.DataPropertyName = "Total";
        colDetalleCodigo.DataPropertyName = "Codigo";
        colDetalleNombre.DataPropertyName = "Nombre";
        colDetalleCantidad.DataPropertyName = "Cantidad";
        colDetallePrecio.DataPropertyName = "Precio";
        colDetalleImporte.DataPropertyName = "Importe";
        _configuracion = configuracion;
        Text = configuracion.NombreNegocio;
        lblNegocio.Text = configuracion.NombreNegocio;
        cmbIdioma.SelectedIndex = idiomas.Idioma == "es" ? 0 : 1;
        cmbIdioma.SelectedIndexChanged += CambiarIdioma;
        btnActualizar.Click += Actualizar;
        dgvArticulos.CellDoubleClick += EditarArticulo;
        btnNuevo.Click += NuevoArticulo;
        btnGuardar.Click += GuardarArticulo;
        btnBaja.Click += BajaArticulo;
        btnAplicarAjuste.Click += AjustarStock;
        dgvEmpleados.CellDoubleClick += EditarEmpleado;
        btnNuevo2.Click += NuevoEmpleado;
        btnGuardar2.Click += GuardarEmpleado;
        btnBaja2.Click += BajaEmpleado;
        lblMonedaValor.Text = _configuracion.Moneda;
        txtCodigoVenta.KeyDown += AgregarConEnter;
        btnAgregar.Click += AgregarVenta;
        btnQuitar.Click += QuitarVenta;
        btnConfirmarVenta.Click += GuardarVenta;
        dgvNotas.SelectionChanged += VerDetalle;
        dgvNotas.CellFormatting += FormatoEstado;
        btnActualizar2.Click += Actualizar;
        btnCobrar.Click += CobrarNota;
        btnCancelarNota.Click += CancelarNota;
        _idiomas.IdiomaCambiado += Traducir;
        Load += Cargar;
        FormClosing += ConfirmarCierre;
        FormClosed += Liberar;
        tmrBusqueda.Tick += Buscar;
        txtBuscar.TextChanged += PrepararBusqueda;
        txtCodigo.TextChanged += CambioArticulo;
        txtNombre.TextChanged += CambioArticulo;
        txtUbicacion.TextChanged += CambioArticulo;
        nudPrecio.ValueChanged += CambioArticulo;
        nudExistencia.ValueChanged += CambioArticulo;
        chkServicio.CheckedChanged += TipoArticulo;
        txtEmpleado.TextChanged += CambioEmpleado;
        txtPuesto.TextChanged += CambioEmpleado;
        tmrBusqueda.Interval = 300;
        Traducir(this, EventArgs.Empty);
    }

    /// <summary>
    /// concentra los avisos para no mostrar detalles técnicos de sql al operador
    /// </summary>
    private void Ejecutar(Action accion)
    {
        try { accion(); }
        catch (SqlException error)
        {
            Avisar(error.Number == 2601 || error.Number == 2627 ? "CodigoDuplicado" : "ErrorDatos", true);
        }
        catch (ArgumentException error) { Avisar(error.Message, true); }
        catch (InvalidOperationException error) { Avisar(error.Message, true); }
    }

    /// <summary>
    /// atiende la operación de avisar
    /// </summary>
    private void Avisar(string clave, bool error = false) { ControlesFormulario.Avisar(this, _idiomas, clave, error); }
    /// <summary>
    /// carga los datos de la operación
    /// </summary>
    private void Cargar(object? sender, EventArgs e) { Ejecutar(Recargar); }
    /// <summary>
    /// actualiza los datos de la operación
    /// </summary>
    private void Actualizar(object? sender, EventArgs e) { Ejecutar(Recargar); }
    /// <summary>
    /// atiende la operación de recargar
    /// </summary>
    private void Recargar()
    {
        CargarCatalogo();
        CargarEmpleados();
        dgvNotas.DataSource = _servicio.BuscarNotas();
    }

    /// <summary>
    /// carga catalogo
    /// </summary>
    private void CargarCatalogo()
    {
        dgvArticulos.DataSource = _servicio.BuscarArticulos(txtBuscar.Text);
        _articulos = _servicio.BuscarArticulos("");
        cmbArticulo.DataSource = _articulos;
        cmbArticulo.DisplayMember = "Nombre";
        cmbArticulo.ValueMember = "Id";
    }

    /// <summary>
    /// carga empleados
    /// </summary>
    private void CargarEmpleados()
    {
        int seleccionado = (cmbEmpleado.SelectedItem as Empleado)?.Id ?? 0;
        List<Empleado> empleados = _servicio.BuscarEmpleados();
        dgvEmpleados.DataSource = empleados;
        cmbEmpleado.DataSource = empleados;
        cmbEmpleado.DisplayMember = "Nombre";
        cmbEmpleado.ValueMember = "Id";
        cmbEmpleado.SelectedIndex = -1;
        foreach (Empleado empleado in empleados)
            if (empleado.Id == seleccionado) cmbEmpleado.SelectedValue = seleccionado;
    }

    /// <summary>
    /// prepara busqueda
    /// </summary>
    private void PrepararBusqueda(object? sender, EventArgs e) { tmrBusqueda.Stop(); tmrBusqueda.Start(); }
    /// <summary>
    /// consulta los datos de la operación
    /// </summary>
    private void Buscar(object? sender, EventArgs e) { tmrBusqueda.Stop(); Ejecutar(CargarCatalogo); }

    /// <summary>
    /// atiende la operación de seleccion
    /// </summary>
    private T Seleccion<T>(DataGridView tabla) where T : class
    {
        if (tabla.SelectedRows.Count > 0 && tabla.SelectedRows[0].DataBoundItem is T registro)
            return registro;
        throw new ArgumentException("SeleccionarRegistro");
    }

    /// <summary>
    /// atiende la operación de descartar
    /// </summary>
    private bool Descartar(bool cambios) { return !cambios || ControlesFormulario.Confirmar(this, _idiomas, "CambiosPendientes"); }
    /// <summary>
    /// atiende la operación de nuevo articulo
    /// </summary>
    private void NuevoArticulo(object? sender, EventArgs e) { if (Descartar(_cambioArticulo)) MostrarArticulo(new Articulo()); }
    /// <summary>
    /// atiende la operación de editar articulo
    /// </summary>
    private void EditarArticulo(object? sender, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) Ejecutar(EditarArticulo); }
    /// <summary>
    /// atiende la operación de editar articulo
    /// </summary>
    private void EditarArticulo() { if (Descartar(_cambioArticulo)) MostrarArticulo(Seleccion<Articulo>(dgvArticulos)); }
    /// <summary>
    /// muestra articulo
    /// </summary>
    private void MostrarArticulo(Articulo articulo)
    {
        _cargando = true;
        _articuloId = articulo.Id;
        txtCodigo.Text = articulo.Codigo;
        txtNombre.Text = articulo.Nombre;
        txtUbicacion.Text = articulo.Ubicacion;
        nudPrecio.Value = articulo.Precio;
        nudExistencia.Value = articulo.Existencia;
        chkServicio.Checked = articulo.EsServicio;
        chkServicio.Enabled = _articuloId == 0;
        nudExistencia.Enabled = _articuloId == 0 && !articulo.EsServicio;
        lblEdicion.Text = _articuloId == 0 ? _idiomas.Obtener("Nuevo") : articulo.Codigo;
        _cargando = false;
        _cambioArticulo = false;
    }

    /// <summary>
    /// registra un artículo nuevo o actualiza sus datos del catálogo
    /// </summary>
    private void GuardarArticulo(object? sender, EventArgs e) { Ejecutar(GuardarArticulo); }
    /// <summary>
    /// registra un artículo nuevo o actualiza sus datos del catálogo
    /// </summary>
    private void GuardarArticulo()
    {
        Articulo articulo = new Articulo { Id=_articuloId, Codigo=txtCodigo.Text, Nombre=txtNombre.Text, Ubicacion=txtUbicacion.Text, Precio=nudPrecio.Value, Existencia=nudExistencia.Value, EsServicio=chkServicio.Checked };
        articulo.Id = _servicio.GuardarArticulo(articulo);
        MostrarArticulo(new Articulo());
        CargarCatalogo();
        Avisar("RegistroGuardado");
    }

    /// <summary>
    /// desactiva el registro de articulo conservando su historial
    /// </summary>
    private void BajaArticulo(object? sender, EventArgs e) { Ejecutar(BajaArticulo); }
    /// <summary>
    /// desactiva el registro de articulo conservando su historial
    /// </summary>
    private void BajaArticulo()
    {
        Articulo articulo = Seleccion<Articulo>(dgvArticulos);
        if (!Descartar(_cambioArticulo) || !ControlesFormulario.Confirmar(this, _idiomas, "ConfirmarBaja", true)) return;
        _servicio.BajaArticulo(articulo.Id);
        MostrarArticulo(new Articulo());
        CargarCatalogo();
        Avisar("RegistroBaja");
    }

    /// <summary>
    /// atiende la operación de ajustar stock
    /// </summary>
    private void AjustarStock(object? sender, EventArgs e) { Ejecutar(AjustarStock); }
    /// <summary>
    /// atiende la operación de ajustar stock
    /// </summary>
    private void AjustarStock()
    {
        Articulo articulo = Seleccion<Articulo>(dgvArticulos);
        _servicio.AjustarExistencia(articulo.Id, nudAjuste.Value, txtMotivo.Text);
        nudAjuste.Value = 0;
        txtMotivo.Clear();
        CargarCatalogo();
        Avisar("RegistroGuardado");
    }

    /// <summary>
    /// atiende la operación de tipo articulo
    /// </summary>
    private void TipoArticulo(object? sender, EventArgs e)
    {
        if (!_cargando && chkServicio.Checked) nudExistencia.Value = 0;
        nudExistencia.Enabled = _articuloId == 0 && !chkServicio.Checked;
        CambioArticulo(sender, e);
    }
    /// <summary>
    /// atiende la operación de cambio articulo
    /// </summary>
    private void CambioArticulo(object? sender, EventArgs e) { if (!_cargando) _cambioArticulo = true; }
    /// <summary>
    /// atiende la operación de cambio empleado
    /// </summary>
    private void CambioEmpleado(object? sender, EventArgs e) { if (!_cargando) _cambioEmpleado = true; }

    /// <summary>
    /// atiende la operación de nuevo empleado
    /// </summary>
    private void NuevoEmpleado(object? sender, EventArgs e) { if (Descartar(_cambioEmpleado)) MostrarEmpleado(new Empleado()); }
    /// <summary>
    /// atiende la operación de editar empleado
    /// </summary>
    private void EditarEmpleado(object? sender, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) Ejecutar(EditarEmpleado); }
    /// <summary>
    /// atiende la operación de editar empleado
    /// </summary>
    private void EditarEmpleado() { if (Descartar(_cambioEmpleado)) MostrarEmpleado(Seleccion<Empleado>(dgvEmpleados)); }
    /// <summary>
    /// muestra empleado
    /// </summary>
    private void MostrarEmpleado(Empleado empleado)
    {
        _cargando = true;
        _empleadoId = empleado.Id;
        txtEmpleado.Text = empleado.Nombre;
        txtPuesto.Text = empleado.Puesto;
        _cargando = false;
        _cambioEmpleado = false;
    }

    /// <summary>
    /// registra un empleado nuevo o actualiza sus datos
    /// </summary>
    private void GuardarEmpleado(object? sender, EventArgs e) { Ejecutar(GuardarEmpleado); }
    /// <summary>
    /// registra un empleado nuevo o actualiza sus datos
    /// </summary>
    private void GuardarEmpleado()
    {
        _servicio.GuardarEmpleado(new Empleado { Id=_empleadoId, Nombre=txtEmpleado.Text, Puesto=txtPuesto.Text });
        MostrarEmpleado(new Empleado());
        CargarEmpleados();
        Avisar("RegistroGuardado");
    }

    /// <summary>
    /// desactiva el registro de empleado conservando su historial
    /// </summary>
    private void BajaEmpleado(object? sender, EventArgs e) { Ejecutar(BajaEmpleado); }
    /// <summary>
    /// desactiva el registro de empleado conservando su historial
    /// </summary>
    private void BajaEmpleado()
    {
        Empleado empleado = Seleccion<Empleado>(dgvEmpleados);
        if (!Descartar(_cambioEmpleado) || !ControlesFormulario.Confirmar(this, _idiomas, "ConfirmarBaja", true)) return;
        _servicio.BajaEmpleado(empleado.Id);
        MostrarEmpleado(new Empleado());
        CargarEmpleados();
        Avisar("RegistroBaja");
    }

    /// <summary>
    /// agrega con enter
    /// </summary>
    private void AgregarConEnter(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter) { Ejecutar(AgregarVenta); e.SuppressKeyPress = true; }
    }
    /// <summary>
    /// agrega venta
    /// </summary>
    private void AgregarVenta(object? sender, EventArgs e) { Ejecutar(AgregarVenta); }
    /// <summary>
    /// agrega venta
    /// </summary>
    private void AgregarVenta()
    {
        Articulo? articulo = cmbArticulo.SelectedItem as Articulo;
        if (txtCodigoVenta.Text.Trim() != "")
        {
            articulo = null;
            foreach (Articulo actual in _articulos)
                if (actual.Codigo.Equals(txtCodigoVenta.Text.Trim(), StringComparison.OrdinalIgnoreCase)) articulo = actual;
        }
        if (articulo == null) throw new ArgumentException("ArticuloNoEncontrado");
        foreach (DetalleVenta detalle in _carrito)
        {
            if (detalle.ArticuloId == articulo.Id)
            {
                if (detalle.Cantidad + nudCantidad.Value > 999999.99m) throw new ArgumentException("CantidadInvalida");
                detalle.Cantidad += nudCantidad.Value;
                ActualizarCarrito();
                txtCodigoVenta.Clear();
                return;
            }
        }
        _carrito.Add(new DetalleVenta { ArticuloId=articulo.Id, Codigo=articulo.Codigo, Nombre=articulo.Nombre, Precio=articulo.Precio, Cantidad=nudCantidad.Value });
        txtCodigoVenta.Clear();
        ActualizarCarrito();
    }

    /// <summary>
    /// prepara nota
    /// </summary>
    private NotaVenta PrepararNota()
    {
        NotaVenta nota = new NotaVenta();
        nota.Detalles = new List<DetalleVenta>(_carrito);
        nota.EmpleadoId = (cmbEmpleado.SelectedItem as Empleado)?.Id ?? 0;
        nota.Estatus = cmbEstatus.SelectedIndex == 1 ? "Pendiente" : "Cobrado";
        nota.Moneda = _configuracion.Moneda;
        nota.TasaImpuesto = _configuracion.TasaImpuesto;
        PapeleriaServicio.CalcularTotales(nota);
        return nota;
    }

    /// <summary>
    /// actualiza carrito
    /// </summary>
    private void ActualizarCarrito()
    {
        dgvVenta.DataSource = null;
        dgvVenta.DataSource = new List<DetalleVenta>(_carrito);
        NotaVenta nota = PrepararNota();
        lblTotales.Text = _idiomas.Obtener("Subtotal") + "  " + nota.Subtotal.ToString("N2") + "     " + _idiomas.Obtener("ImpuestoVenta") + "  " + nota.Impuesto.ToString("N2") + "     " + _idiomas.Obtener("Total") + "  " + nota.Total.ToString("N2") + " " + nota.Moneda;
    }

    /// <summary>
    /// quita venta
    /// </summary>
    private void QuitarVenta(object? sender, EventArgs e) { Ejecutar(QuitarVenta); }
    /// <summary>
    /// quita venta
    /// </summary>
    private void QuitarVenta() { _carrito.Remove(Seleccion<DetalleVenta>(dgvVenta)); ActualizarCarrito(); }
    /// <summary>
    /// guarda la nota de venta y sus partidas con la salida de existencias correspondiente
    /// </summary>
    private void GuardarVenta(object? sender, EventArgs e) { Ejecutar(GuardarVenta); }
    /// <summary>
    /// guarda la nota de venta y sus partidas con la salida de existencias correspondiente
    /// </summary>
    private void GuardarVenta()
    {
        NotaVenta nota = PrepararNota();
        int folio = _servicio.GuardarVenta(nota);
        _carrito.Clear();
        ActualizarCarrito();
        // el carrito se vacía después del guardado para impedir una venta duplicada
        MessageBox.Show(this, _idiomas.Obtener("VentaGuardada") + " " + folio.ToString("D5"), _idiomas.Obtener("Aplicacion"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        Recargar();
    }

    /// <summary>
    /// atiende la operación de ver detalle
    /// </summary>
    private void VerDetalle(object? sender, EventArgs e)
    {
        if (dgvNotas.SelectedRows.Count == 0) { dgvDetalle.DataSource = null; return; }
        Ejecutar(CargarDetalle);
    }
    /// <summary>
    /// carga detalle
    /// </summary>
    private void CargarDetalle() { dgvDetalle.DataSource = _servicio.BuscarDetalles(Seleccion<NotaVenta>(dgvNotas).Id); }
    /// <summary>
    /// atiende la operación de cobrar nota
    /// </summary>
    private void CobrarNota(object? sender, EventArgs e) { Ejecutar(CobrarNota); }
    /// <summary>
    /// atiende la operación de cobrar nota
    /// </summary>
    private void CobrarNota() { CambiarNota("Cobrado", "ConfirmarCobro"); }
    /// <summary>
    /// cancela nota
    /// </summary>
    private void CancelarNota(object? sender, EventArgs e) { Ejecutar(CancelarNota); }
    /// <summary>
    /// cancela nota
    /// </summary>
    private void CancelarNota() { CambiarNota("Cancelado", "ConfirmarCancelacion"); }
    /// <summary>
    /// cambia nota
    /// </summary>
    private void CambiarNota(string estatus, string pregunta)
    {
        NotaVenta nota = Seleccion<NotaVenta>(dgvNotas);
        if (!ControlesFormulario.Confirmar(this, _idiomas, pregunta)) return;
        _servicio.CambiarEstatus(nota.Id, estatus);
        Recargar();
    }

    /// <summary>
    /// atiende la operación de formato estado
    /// </summary>
    private void FormatoEstado(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || dgvNotas.Columns[e.ColumnIndex].DataPropertyName != "Estatus" || e.Value is not string estado) return;
        e.Value = _idiomas.Obtener(estado);
        e.FormattingApplied = true;
        e.CellStyle.BackColor = estado == "Pendiente" ? Color.LightYellow : estado == "Cancelado" ? Color.MistyRose : Color.Honeydew;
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
        ControlesFormulario.Traducir(this, _idiomas);
        cmbIdioma.SelectedIndex = _idiomas.Idioma == "es" ? 0 : 1;
        int indice = Math.Max(0, cmbEstatus.SelectedIndex);
        cmbEstatus.Items.Clear();
        cmbEstatus.Items.Add(_idiomas.Obtener("Cobrado"));
        cmbEstatus.Items.Add(_idiomas.Obtener("Pendiente"));
        cmbEstatus.SelectedIndex = indice;
        if (_articuloId == 0) lblEdicion.Text = _idiomas.Obtener("Nuevo");
        dgvNotas.Invalidate();
        ActualizarCarrito();
    }

    /// <summary>
    /// confirma cierre
    /// </summary>
    private void ConfirmarCierre(object? sender, FormClosingEventArgs e)
    {
        e.Cancel = !Descartar(_cambioArticulo || _cambioEmpleado || _carrito.Count > 0);
    }

    /// <summary>
    /// atiende la operación de liberar
    /// </summary>
    private void Liberar(object? sender, FormClosedEventArgs e)
    {
        tmrBusqueda.Stop();
        tmrBusqueda.Dispose();
        _idiomas.IdiomaCambiado -= Traducir;
    }
}

