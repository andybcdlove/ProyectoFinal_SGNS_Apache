using Microsoft.Data.SqlClient;
using SGNS.Dominio;
using SGNS.Servicios;

namespace ProyectoFinal_SGNS_Apache.Presentacion;

/// <summary>
/// captura los contactos y los materiales que necesitan seguimiento
/// </summary>
public partial class ClientesForm : Form
{
    private readonly OrdenServicioGestion _servicio = null!;
    private readonly IdiomaServicio _idiomas = null!;
    private int _clienteId;
    private int _elementoId;
    private bool _cargando;
    private bool _cambioCliente;
    private bool _cambioElemento;
    private int _clienteMaterial;

    /// <summary>
    /// prepara clientes form con los datos necesarios
    /// </summary>
    public ClientesForm()
    {
        InitializeComponent();
    }

    /// <summary>
    /// prepara clientes form con los datos necesarios
    /// </summary>
    public ClientesForm(OrdenServicioGestion servicio, IdiomaServicio idiomas) : this()
    {
        _servicio = servicio;
        _idiomas = idiomas;
        colClientesNombre.DataPropertyName = "Nombre";
        colClientesTelefono.DataPropertyName = "Telefono";
        colClientesCorreo.DataPropertyName = "Correo";
        colClientesMembresia.DataPropertyName = "Membresia";
        colElementosNombre.DataPropertyName = "Nombre";
        colElementosObservaciones.DataPropertyName = "Observaciones";
        cmbIdioma.SelectedIndex = idiomas.Idioma == "es" ? 0 : 1;
        cmbIdioma.SelectedIndexChanged += CambiarIdioma;
        btnActualizar.Click += Actualizar;
        btnEditar.Click += EditarCliente;
        btnNuevo.Click += NuevoCliente;
        btnGuardar.Click += GuardarCliente;
        btnBaja.Click += BajaCliente;
        btnEditar2.Click += EditarElemento;
        btnNuevo2.Click += NuevoElemento;
        btnGuardar2.Click += GuardarElemento;
        btnBaja2.Click += BajaElemento;
        txtBuscar.TextChanged += Buscar;
        cmbCliente.SelectedIndexChanged += ElegirClienteMaterial;
        txtNombre.TextChanged += CambioCliente;
        txtTelefono.TextChanged += CambioCliente;
        txtCorreo.TextChanged += CambioCliente;
        chkMembresia.CheckedChanged += CambioCliente;
        txtMaterial.TextChanged += CambioElemento;
        txtObservaciones.TextChanged += CambioElemento;
        _idiomas.IdiomaCambiado += Traducir;
        Load += Actualizar;
        FormClosing += Cerrar;
        FormClosed += Liberar;
        Traducir(this, EventArgs.Empty);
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
    private bool Descartar(bool cambios) { return !cambios || ControlesFormulario.Confirmar(this, _idiomas, "CambiosPendientes"); }
    /// <summary>
    /// atiende la operación de seleccion
    /// </summary>
    private T Seleccion<T>(DataGridView tabla) where T : class
    {
        if (tabla.SelectedRows.Count > 0 && tabla.SelectedRows[0].DataBoundItem is T registro) return registro;
        throw new ArgumentException("SeleccionarRegistro");
    }
    /// <summary>
    /// actualiza los datos de la operación
    /// </summary>
    private void Actualizar(object? sender, EventArgs e) { Ejecutar(Actualizar); }
    /// <summary>
    /// actualiza los datos de la operación
    /// </summary>
    private void Actualizar()
    {
        BuscarClientes();
        _cargando = true;
        cmbCliente.DisplayMember = "Nombre";
        cmbCliente.ValueMember = "Id";
        cmbCliente.DataSource = _servicio.BuscarClientes("");
        if (_clienteMaterial > 0) cmbCliente.SelectedValue = _clienteMaterial;
        _clienteMaterial = (cmbCliente.SelectedItem as Cliente)?.Id ?? 0;
        _cargando = false;
        CargarElementos();
    }
    /// <summary>
    /// consulta los datos de la operación
    /// </summary>
    private void Buscar(object? sender, EventArgs e) { Ejecutar(BuscarClientes); }
    /// <summary>
    /// busca clientes activos por nombre o teléfono
    /// </summary>
    private void BuscarClientes() { dgvClientes.DataSource = _servicio.BuscarClientes(txtBuscar.Text); }
    /// <summary>
    /// carga elementos
    /// </summary>
    private void CargarElementos() { dgvElementos.DataSource = _servicio.BuscarElementos(_clienteMaterial); }
    /// <summary>
    /// atiende la operación de elegir cliente material
    /// </summary>
    private void ElegirClienteMaterial(object? sender, EventArgs e)
    {
        if (_cargando) return;
        if (!Descartar(_cambioElemento))
        {
            _cargando = true;
            cmbCliente.SelectedValue = _clienteMaterial;
            _cargando = false;
            return;
        }
        _clienteMaterial = (cmbCliente.SelectedItem as Cliente)?.Id ?? 0;
        MostrarElemento(new ElementoAtencion());
        Ejecutar(CargarElementos);
    }
    /// <summary>
    /// atiende la operación de nuevo cliente
    /// </summary>
    private void NuevoCliente(object? sender, EventArgs e) { if (Descartar(_cambioCliente)) MostrarCliente(new Cliente()); }
    /// <summary>
    /// atiende la operación de editar cliente
    /// </summary>
    private void EditarCliente(object? sender, EventArgs e) { Ejecutar(EditarCliente); }
    /// <summary>
    /// atiende la operación de editar cliente
    /// </summary>
    private void EditarCliente() { if (Descartar(_cambioCliente)) MostrarCliente(Seleccion<Cliente>(dgvClientes)); }
    /// <summary>
    /// muestra cliente
    /// </summary>
    private void MostrarCliente(Cliente cliente)
    {
        _cargando = true;
        _clienteId = cliente.Id;
        txtNombre.Text = cliente.Nombre;
        txtTelefono.Text = cliente.Telefono;
        txtCorreo.Text = cliente.Correo;
        chkMembresia.Checked = cliente.Membresia;
        _cargando = false;
        _cambioCliente = false;
        Traducir(this, EventArgs.Empty);
    }
    /// <summary>
    /// registra un cliente nuevo o actualiza sus datos
    /// </summary>
    private void GuardarCliente(object? sender, EventArgs e) { Ejecutar(GuardarCliente); }
    /// <summary>
    /// registra un cliente nuevo o actualiza sus datos
    /// </summary>
    private void GuardarCliente()
    {
        _servicio.GuardarCliente(new Cliente { Id=_clienteId, Nombre=txtNombre.Text, Telefono=txtTelefono.Text, Correo=txtCorreo.Text, Membresia=chkMembresia.Checked });
        MostrarCliente(new Cliente());
        Actualizar();
        Avisar("RegistroGuardado");
    }
    /// <summary>
    /// desactiva el registro de cliente conservando su historial
    /// </summary>
    private void BajaCliente(object? sender, EventArgs e) { Ejecutar(BajaCliente); }
    /// <summary>
    /// desactiva el registro de cliente conservando su historial
    /// </summary>
    private void BajaCliente()
    {
        Cliente cliente = Seleccion<Cliente>(dgvClientes);
        if (!Descartar(_cambioCliente || _cambioElemento) || !ControlesFormulario.Confirmar(this, _idiomas, "ConfirmarBaja", true)) return;
        _servicio.BajaCliente(cliente.Id);
        MostrarCliente(new Cliente());
        MostrarElemento(new ElementoAtencion());
        Actualizar();
        Avisar("RegistroBaja");
    }
    /// <summary>
    /// atiende la operación de nuevo elemento
    /// </summary>
    private void NuevoElemento(object? sender, EventArgs e) { if (Descartar(_cambioElemento)) MostrarElemento(new ElementoAtencion()); }
    /// <summary>
    /// atiende la operación de editar elemento
    /// </summary>
    private void EditarElemento(object? sender, EventArgs e) { Ejecutar(EditarElemento); }
    /// <summary>
    /// atiende la operación de editar elemento
    /// </summary>
    private void EditarElemento() { if (Descartar(_cambioElemento)) MostrarElemento(Seleccion<ElementoAtencion>(dgvElementos)); }
    /// <summary>
    /// muestra elemento
    /// </summary>
    private void MostrarElemento(ElementoAtencion elemento)
    {
        _cargando = true;
        _elementoId = elemento.Id;
        txtMaterial.Text = elemento.Nombre;
        txtObservaciones.Text = elemento.Observaciones;
        _cargando = false;
        _cambioElemento = false;
        Traducir(this, EventArgs.Empty);
    }
    /// <summary>
    /// registra o actualiza un material vinculado con su cliente
    /// </summary>
    private void GuardarElemento(object? sender, EventArgs e) { Ejecutar(GuardarElemento); }
    /// <summary>
    /// registra o actualiza un material vinculado con su cliente
    /// </summary>
    private void GuardarElemento()
    {
        _servicio.GuardarElemento(new ElementoAtencion { Id=_elementoId, ClienteId=_clienteMaterial, Nombre=txtMaterial.Text, Observaciones=txtObservaciones.Text });
        MostrarElemento(new ElementoAtencion());
        CargarElementos();
        Avisar("RegistroGuardado");
    }
    /// <summary>
    /// desactiva el registro de elemento conservando su historial
    /// </summary>
    private void BajaElemento(object? sender, EventArgs e) { Ejecutar(BajaElemento); }
    /// <summary>
    /// desactiva el registro de elemento conservando su historial
    /// </summary>
    private void BajaElemento()
    {
        ElementoAtencion elemento = Seleccion<ElementoAtencion>(dgvElementos);
        if (!Descartar(_cambioElemento) || !ControlesFormulario.Confirmar(this, _idiomas, "ConfirmarBaja", true)) return;
        _servicio.BajaElemento(elemento.Id);
        MostrarElemento(new ElementoAtencion());
        CargarElementos();
        Avisar("RegistroBaja");
    }
    /// <summary>
    /// atiende la operación de cambio cliente
    /// </summary>
    private void CambioCliente(object? sender, EventArgs e) { if (!_cargando) _cambioCliente = true; }
    /// <summary>
    /// atiende la operación de cambio elemento
    /// </summary>
    private void CambioElemento(object? sender, EventArgs e) { if (!_cargando) _cambioElemento = true; }
    /// <summary>
    /// cambia idioma
    /// </summary>
    private void CambiarIdioma(object? sender, EventArgs e) { _idiomas.Cambiar(cmbIdioma.SelectedIndex == 0 ? "es" : "en"); }
    /// <summary>
    /// traduce los datos de la operación
    /// </summary>
    private void Traducir(object? sender, EventArgs e)
    {
        Text = _idiomas.Obtener("Clientes");
        ControlesFormulario.Traducir(this, _idiomas);
        cmbIdioma.SelectedIndex = _idiomas.Idioma == "es" ? 0 : 1;
        lblFolioCliente.Text = _clienteId == 0 ? _idiomas.Obtener("Nuevo") : _idiomas.Obtener("Folio") + " " + _clienteId;
        lblFolioElemento.Text = _elementoId == 0 ? _idiomas.Obtener("Nuevo") : _idiomas.Obtener("Folio") + " " + _elementoId;
    }
    /// <summary>
    /// atiende la operación de cerrar
    /// </summary>
    private void Cerrar(object? sender, FormClosingEventArgs e) { e.Cancel = !Descartar(_cambioCliente || _cambioElemento); }
    /// <summary>
    /// atiende la operación de liberar
    /// </summary>
    private void Liberar(object? sender, FormClosedEventArgs e) { _idiomas.IdiomaCambiado -= Traducir; }
}
