namespace SGNS.Servicios;

/// <summary>
/// centraliza los textos y avisa cuando cambia el idioma
/// </summary>
public class IdiomaServicio
{
    private readonly Dictionary<string, string[]> _textos = new Dictionary<string, string[]>();

    /// <summary>
    /// idioma actualmente visible
    /// </summary>
    public string Idioma { get; private set; } = "es";

    /// <summary>
    /// evento propio usado por los formularios para actualizar sus controles
    /// </summary>
    public event EventHandler? IdiomaCambiado;

    /// <summary>
    /// registra las traducciones de la primera etapa
    /// </summary>
    public IdiomaServicio()
    {
        Agregar("Aplicacion", "Gestión de servicios", "Service management");
        Agregar("Inicio", "Inicio", "Home");
        Agregar("Configuracion", "Configuración", "Settings");
        Agregar("Salir", "Salir", "Exit");
        Agregar("Idioma", "Idioma", "Language");
        Agregar("Bienvenida", "Administración del negocio", "Business administration");
        Agregar("Descripcion", "Consulta los datos generales del negocio y ajusta sus preferencias de operación.", "View business information and adjust its operating preferences.");
        Agregar("Horario", "Horario de atención", "Business hours");
        Agregar("Impuesto", "Impuesto (%)", "Tax (%)");
        Agregar("Moneda", "Moneda", "Currency");
        Agregar("NombreNegocio", "Nombre del negocio", "Business name");
        Agregar("Apertura", "Hora de apertura", "Opening time");
        Agregar("Cierre", "Hora de cierre", "Closing time");
        Agregar("RecargoUrgente", "Recargo urgente (%)", "Urgent surcharge (%)");
        Agregar("Membresia", "Descuento de membresía (%)", "Membership discount (%)");
        Agregar("IdiomaPredeterminado", "Idioma al iniciar", "Startup language");
        Agregar("Guardar", "Guardar cambios", "Save changes");
        Agregar("Restablecer", "Deshacer cambios", "Undo changes");
        Agregar("Guardado", "La configuración se guardó correctamente.", "Settings saved successfully.");
        Agregar("DatosGenerales", "Datos generales", "General information");
        Agregar("Preferencias", "Preferencias de operación", "Operating preferences");
        Agregar("NotaMoneda", "La moneda identifica los importes; no realiza conversiones.", "Currency labels amounts; it does not convert prices.");
        Agregar("Error", "No se pudo completar la operación", "The operation could not be completed");
        Agregar("ErrorArchivo", "No se pudo leer o guardar appsettings.json. Revisa el formato y los permisos del archivo.", "Could not read or save appsettings.json. Check the file format and permissions.");
        Agregar("ConfiguracionInvalida", "El archivo de configuración no contiene un objeto válido.", "The settings file does not contain a valid object.");
        Agregar("NombreInvalido", "Escribe un nombre de negocio de 1 a 80 caracteres.", "Enter a business name between 1 and 80 characters.");
        Agregar("PorcentajeInvalido", "Los porcentajes deben estar entre 0 y 100.", "Percentages must be between 0 and 100.");
        Agregar("HorarioInvalido", "La apertura debe ser anterior al cierre y pertenecer al mismo día.", "Opening time must be before closing time on the same day.");
        Agregar("MonedaInvalida", "Selecciona MXN o USD.", "Select MXN or USD.");
        Agregar("IdiomaInvalido", "Selecciona Español o English.", "Select Español or English.");
        Agregar("ConexionInvalida", "La cadena de conexión no puede estar vacía.", "The connection string cannot be empty.");
        Agregar("CambiosPendientes", "Hay cambios sin guardar. ¿Quieres descartarlos?", "There are unsaved changes. Discard them?");
        Agregar("Descartar", "Descartar", "Discard");
        Agregar("Continuar", "Seguir editando", "Keep editing");
        Agregar("Cerrar", "Cerrar", "Close");
        Agregar("Clientes", "Clientes", "Customers");
        Agregar("Elementos", "Materiales recibidos", "Received materials");
        Agregar("Cliente", "Cliente", "Customer");
        Agregar("Elemento", "Material recibido", "Received material");
        Agregar("Telefono", "Teléfono", "Phone");
        Agregar("Correo", "Correo electrónico", "Email");
        Agregar("MembresiaCliente", "Tiene membresía", "Has membership");
        Agregar("Ordenes", "Órdenes y agenda", "Orders and schedule");
        Agregar("Agenda", "Agenda", "Schedule");
        Agregar("CapturaOrden", "Captura de orden", "Order entry");
        Agregar("InicioCita", "Inicio", "Start");
        Agregar("FinCita", "Fin", "End");
        Agregar("Diagnostico", "Revisión inicial y diagnóstico", "Initial review and diagnosis");
        Agregar("TipoServicio", "Tipo de servicio", "Service type");
        Agregar("Estandar", "Estándar", "Standard");
        Agregar("Urgente", "Urgente", "Urgent");
        Agregar("Garantia", "Con garantía", "Under warranty");
        Agregar("EnProceso", "En proceso", "In progress");
        Agregar("Finalizada", "Finalizada", "Completed");
        Agregar("Cancelada", "Cancelada", "Cancelled");
        Agregar("SoloActivas", "Mostrar solo órdenes activas", "Show active orders only");
        Agregar("EditarOrden", "Editar orden", "Edit order");
        Agregar("IniciarOrden", "Iniciar atención", "Start service");
        Agregar("FinalizarOrden", "Finalizar", "Complete");
        Agregar("CancelarOrden", "Cancelar orden", "Cancel order");
        Agregar("GuardarOrden", "Guardar orden", "Save order");
        Agregar("Descuento", "Descuento", "Discount");
        Agregar("ConfirmarEstadoOrden", "¿Confirmar el cambio de estado de la orden seleccionada?", "Confirm the status change for the selected order?");
        Agregar("OrdenGuardada", "La orden se guardó correctamente.", "The order was saved successfully.");
        Agregar("IntervaloInvalido", "El inicio debe ser anterior al fin y ambos deben pertenecer al mismo día.", "Start must be before end on the same day.");
        Agregar("FueraHorario", "La cita debe quedar dentro del horario de atención configurado.", "The appointment must be within configured business hours.");
        Agregar("HorarioOcupado", "El responsable ya tiene una orden en ese horario. Elige otro intervalo.", "The assigned employee already has an order during that time. Choose another interval.");
        Agregar("AgendaOcupada", "La agenda está siendo actualizada. Vuelve a intentarlo.", "The schedule is being updated. Try again.");
        Agregar("ElegirCliente", "Selecciona un cliente y uno de sus materiales recibidos.", "Select a customer and one of their received materials.");
        Agregar("NombreClienteInvalido", "Escribe un nombre de 1 a 100 caracteres.", "Enter a name between 1 and 100 characters.");
        Agregar("TelefonoInvalido", "Escribe un teléfono de 7 a 15 dígitos.", "Enter a phone number with 7 to 15 digits.");
        Agregar("CorreoInvalido", "Escribe un correo válido o deja ese campo vacío.", "Enter a valid email address or leave the field empty.");
        Agregar("ElementoInvalido", "Escribe un nombre para el material y hasta 500 caracteres de observaciones.", "Enter a material name and up to 500 characters of notes.");
        Agregar("DiagnosticoInvalido", "Escribe la revisión inicial con hasta 500 caracteres.", "Enter the initial review using up to 500 characters.");
        Agregar("OrdenCerrada", "Las órdenes finalizadas o canceladas ya no se pueden editar.", "Completed or cancelled orders cannot be edited.");
        Agregar("TieneOrdenesActivas", "Primero finaliza o cancela las órdenes activas relacionadas con este registro.", "Complete or cancel the related active orders first.");
        Agregar("DetalleOrden", "Detalle de la orden", "Order details");
        Agregar("ReservaOrden", "Los insumos se reservan al guardar y se devuelven al cancelar.", "Supplies are reserved when saved and returned on cancellation.");
        Agregar("Articulos", "Artículos y servicios", "Products and services");
        Agregar("Empleados", "Empleados", "Employees");
        Agregar("Ventas", "Registrar venta", "New sale");
        Agregar("Notas", "Notas de venta", "Sales notes");
        Agregar("Codigo", "Código", "Code");
        Agregar("Nombre", "Nombre", "Name");
        Agregar("Ubicacion", "Ubicación", "Location");
        Agregar("Precio", "Precio final", "Final price");
        Agregar("Existencia", "Existencia inicial", "Initial stock");
        Agregar("Stock", "Existencia", "Stock");
        Agregar("EsServicio", "Es un servicio", "Is a service");
        Agregar("Cantidad", "Cantidad", "Quantity");
        Agregar("Ajuste", "Entrada o salida de stock", "Stock increase or decrease");
        Agregar("Motivo", "Motivo del ajuste", "Adjustment reason");
        Agregar("AplicarAjuste", "Aplicar ajuste", "Apply adjustment");
        Agregar("Puesto", "Puesto", "Position");
        Agregar("Empleado", "Atendió", "Served by");
        Agregar("Agregar", "Agregar", "Add");
        Agregar("Quitar", "Quitar selección", "Remove selection");
        Agregar("Subtotal", "Subtotal", "Subtotal");
        Agregar("ImpuestoVenta", "Impuesto incluido", "Included tax");
        Agregar("Total", "Total", "Total");
        Agregar("Importe", "Importe", "Amount");
        Agregar("Estatus", "Estado", "Status");
        Agregar("Fecha", "Fecha", "Date");
        Agregar("ConfirmarVenta", "Guardar nota", "Save sale");
        Agregar("Cobrar", "Marcar cobrada", "Mark as paid");
        Agregar("CancelarNota", "Cancelar nota", "Cancel sale");
        Agregar("ConfirmarCancelacion", "¿Cancelar esta nota y devolver sus productos al inventario?", "Cancel this sale and return its products to stock?");
        Agregar("ConfirmarCobro", "¿Marcar la nota seleccionada como cobrada?", "Mark the selected sale as paid?");
        Agregar("ConfirmarBaja", "¿Dar de baja el registro seleccionado? El historial se conserva.", "Deactivate the selected record? History is retained.");
        Agregar("Aceptar", "Aceptar", "Accept");
        Agregar("Cobrado", "Cobrado", "Paid");
        Agregar("Pendiente", "Pendiente", "Pending");
        Agregar("Cancelado", "Cancelado", "Cancelled");
        Agregar("CodigoInvalido", "Escribe un código de hasta 20 letras, números, guiones o guiones bajos.", "Enter a code with up to 20 letters, numbers, hyphens or underscores.");
        Agregar("NombreArticuloInvalido", "Escribe un nombre de 1 a 100 caracteres.", "Enter a name between 1 and 100 characters.");
        Agregar("PrecioInvalido", "El precio debe ser mayor a cero y tener hasta dos decimales.", "Price must be positive with up to two decimal places.");
        Agregar("ExistenciaInvalida", "La existencia debe estar entre 0 y 999999.99.", "Stock must be between 0 and 999999.99.");
        Agregar("UbicacionInvalida", "La ubicación admite hasta 20 caracteres.", "Location allows up to 20 characters.");
        Agregar("AjusteInvalido", "Escribe una cantidad distinta de cero con hasta dos decimales.", "Enter a nonzero quantity with up to two decimal places.");
        Agregar("MotivoInvalido", "Escribe el motivo del ajuste con hasta 200 caracteres.", "Enter the adjustment reason using up to 200 characters.");
        Agregar("EmpleadoInvalido", "Escribe el nombre y puesto del empleado.", "Enter the employee name and position.");
        Agregar("ElegirEmpleado", "Selecciona el empleado que atendió.", "Select the employee who served the sale.");
        Agregar("VentaVacia", "Agrega al menos un artículo o servicio.", "Add at least one product or service.");
        Agregar("EstatusInvalido", "El estado seleccionado no es válido.", "The selected status is invalid.");
        Agregar("CantidadInvalida", "La cantidad debe ser positiva y tener hasta dos decimales.", "Quantity must be positive with up to two decimal places.");
        Agregar("ArticuloRepetido", "El artículo ya está incluido en la nota.", "The product is already included in the sale.");
        Agregar("StockInsuficiente", "No hay suficiente existencia o el artículo no admite este ajuste.", "Insufficient stock or this product does not allow the adjustment.");
        Agregar("PrecioCambio", "Cambió un precio del catálogo. Quita ese artículo y agrégalo de nuevo antes de guardar.", "A catalog price changed. Remove that item and add it again before saving.");
        Agregar("CambioEstatusInvalido", "No se permite ese cambio de estado para la nota.", "That status change is not allowed for this sale.");
        Agregar("CodigoDuplicado", "Ese código ya está registrado, incluso si el artículo fue dado de baja.", "That code is already registered, including deactivated products.");
        Agregar("ArticuloNoEncontrado", "No se encontró el código. Revisa el catálogo.", "Code not found. Check the catalog.");
        Agregar("VentaGuardada", "Se guardó la nota con folio", "Sale saved with ID");
        Agregar("ExistenciaNota", "Las pendientes reservan stock. La cancelación devuelve los productos.", "Pending sales reserve stock. Cancelling returns products.");
        Agregar("PrecioNota", "Los precios ya incluyen el impuesto.", "Prices already include tax.");
        Agregar("Trabajos", "Trabajos recibidos", "Received jobs");
        Agregar("Buscar", "Buscar", "Search");
        Agregar("Nuevo", "Nuevo", "New");
        Agregar("Editar", "Editar selección", "Edit selection");
        Agregar("Baja", "Dar de baja", "Deactivate");
        Agregar("Cancelar", "Cancelar", "Cancel");
        Agregar("DescripcionTrabajo", "Descripción del trabajo", "Job description");
        Agregar("Tipo", "Tipo", "Type");
        Agregar("Hojas", "Cantidad de hojas", "Number of pages");
        Agregar("Observaciones", "Observaciones", "Notes");
        Agregar("Documento", "Documento", "Document");
        Agregar("Material", "Material", "Material");
        Agregar("Tramite", "Trámite digital", "Digital procedure");
        Agregar("Folio", "Folio", "ID");
        Agregar("RegistroGuardado", "El registro se guardó correctamente.", "The record was saved successfully.");
        Agregar("RegistroBaja", "El registro se dio de baja correctamente.", "The record was deactivated successfully.");
        Agregar("ConfirmarBajaTrabajo", "¿Dar de baja al trabajo seleccionado? Se conservará en el historial.", "Deactivate the selected job? It will remain in the history.");
        Agregar("SeleccionarRegistro", "Selecciona un registro de la tabla.", "Select a record in the table.");
        Agregar("DescripcionInvalida", "Describe el trabajo con 1 a 150 caracteres.", "Describe the job using 1 to 150 characters.");
        Agregar("TipoInvalido", "Selecciona un tipo de trabajo.", "Select a job type.");
        Agregar("HojasInvalidas", "Un documento necesita al menos una hoja. El límite es de 100000 hojas.", "A document requires at least one page. The limit is 100000 pages.");
        Agregar("ObservacionesInvalidas", "Las observaciones admiten hasta 500 caracteres.", "Notes allow up to 500 characters.");
        Agregar("RegistroNoDisponible", "El registro ya no está disponible. Actualiza la lista antes de continuar.", "The record is no longer available. Refresh the list before continuing.");
        Agregar("ErrorDatos", "No se pudo acceder a la base de datos. Comprueba que SQL Server LocalDB esté instalado y vuelve a intentarlo.", "Could not access the database. Check that SQL Server LocalDB is installed and try again.");
        Agregar("Actualizar", "Actualizar lista", "Refresh list");
        Agregar("SinRegistros", "No hay registros para mostrar.", "There are no records to display.");
        Agregar("TotalRegistros", "Registros", "Records");
        Agregar("CatalogoCsv", "Catálogo CSV", "CSV catalog");
        Agregar("ElegirCsv", "Seleccionar archivo CSV", "Select CSV file");
        Agregar("FiltroCsv", "Archivos CSV (*.csv)|*.csv", "CSV files (*.csv)|*.csv");
        Agregar("LineaCsv", "Línea", "Line");
        Agregar("MotivoCsv", "Motivo", "Reason");
        Agregar("CsvValidos", "Filas válidas", "Valid rows");
        Agregar("CsvErrores", "Filas con errores", "Rows with errors");
        Agregar("AplicarCsv", "Guardar filas válidas", "Save valid rows");
        Agregar("CsvReglas", "Los códigos nuevos se agregan, los existentes se actualizan conservando su stock.", "New codes are added, existing codes are updated keeping their current stock.");
        Agregar("CsvSinSeleccion", "Selecciona un archivo para revisar sus datos.", "Select a file to review its data.");
        Agregar("ConfirmarCsv", "Se guardarán solo las filas válidas. Los códigos existentes conservarán su stock. ¿Continuar?", "Only valid rows will be saved. Existing codes will keep their stock. Continue?");
        Agregar("CsvAplicado", "El catálogo se actualizó correctamente.", "The catalog was updated successfully.");
        Agregar("CsvInsertados", "Agregados", "Added");
        Agregar("CsvActualizados", "Actualizados", "Updated");
        Agregar("CsvVacio", "El archivo está vacío.", "The file is empty.");
        Agregar("CsvEncabezadoInvalido", "Usa los encabezados Codigo, Nombre, Precio, Existencia, Ubicacion, EsServicio.", "Use the headers Codigo, Nombre, Precio, Existencia, Ubicacion, EsServicio.");
        Agregar("CsvFormatoInvalido", "La fila tiene comillas sin cerrar o separadores fuera de lugar.", "The row contains unclosed quotes or misplaced separators.");
        Agregar("CsvColumnasInvalidas", "La fila debe contener seis columnas.", "The row must contain six columns.");
        Agregar("CsvCodigoRepetido", "El código se repite dentro del archivo.", "The code is repeated within the file.");
        Agregar("CsvTipoInvalido", "EsServicio debe indicar true o false.", "EsServicio must be true or false.");
        Agregar("CsvExistenciaServicio", "Los servicios deben tener existencia cero.", "Services must have zero stock.");
        Agregar("CsvNoLegible", "No se pudo leer el archivo seleccionado.", "The selected file could not be read.");
        Agregar("CsvCodificacionInvalida", "Guarda el archivo con codificación UTF-8.", "Save the file using UTF-8 encoding.");
        Agregar("CsvArticuloInactivo", "El código corresponde a un artículo dado de baja.", "The code belongs to a deactivated product.");
        Agregar("CsvTipoDistinto", "El tipo producto o servicio no coincide con el catálogo.", "The product or service type does not match the catalog.");
        Agregar("CsvSinFilas", "No hay filas válidas para guardar.", "There are no valid rows to save.");
        Agregar("ExportarCerradas", "Exportar finalizadas", "Export completed orders");
        Agregar("CsvSinOrdenes", "Todavía no hay órdenes finalizadas para exportar.", "There are no completed orders to export yet.");
        Agregar("CsvExportado", "El reporte se guardó en Archivos / Exportaciones, dentro de la carpeta de la aplicación.", "The report was saved in Archivos / Exportaciones inside the application folder.");
    }

    /// <summary>
    /// obtiene un texto en el idioma seleccionado
    /// </summary>
    public string Obtener(string clave)
    {
        if (!_textos.ContainsKey(clave))
            throw new ArgumentException("Falta la traducción: " + clave);
        int posicion = 0;
        if (Idioma == "en") posicion = 1;
        return _textos[clave][posicion];
    }

    /// <summary>
    /// cambia el idioma y notifica a todas las ventanas suscritas
    /// </summary>
    public void Cambiar(string idioma)
    {
        if (idioma != "es" && idioma != "en")
            throw new ArgumentException("IdiomaInvalido");
        if (Idioma == idioma) return;
        Idioma = idioma;
        IdiomaCambiado?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// registra un texto español y su equivalente inglés
    /// </summary>
    private void Agregar(string clave, string espanol, string ingles)
    {
        _textos.Add(clave, new string[] { espanol, ingles });
    }
}
