namespace ProyectoFinal_SGNS_Apache.Presentacion;

/// <summary>
/// colores compartidos por las ventanas
/// </summary>
internal static class EstiloVisual
{
    // azul de títulos y botones secundarios
    public static readonly Color Azul = Color.FromArgb(0, 59, 113);
    // rojo de las acciones principales
    public static readonly Color Rojo = Color.FromArgb(230, 0, 18);
    // fondo claro
    public static readonly Color Fondo = Color.White;

    /// <summary>
    /// aplica el estilo a los controles de una ventana
    /// </summary>
    public static void Aplicar(Control contenedor)
    {
        foreach (Control control in contenedor.Controls)
        {
            if (control is Button boton)
            {
                boton.BackColor = Azul;
                if (boton.Name == "btnGuardar" || boton.Name == "btnVentas" || boton.Name == "btnConfirmarVenta" || boton.Name == "btnGuardarOrden" || boton.Name == "btnAplicarCsv")
                    boton.BackColor = Rojo;
                boton.ForeColor = Color.White;
                boton.FlatStyle = FlatStyle.Flat;
                boton.FlatAppearance.BorderSize = 0;
                boton.Cursor = Cursors.Hand;
            }
            if (control is GroupBox || control is TabPage)
            {
                control.BackColor = Color.White;
                control.ForeColor = Azul;
            }
            Aplicar(control);
        }
    }
}
