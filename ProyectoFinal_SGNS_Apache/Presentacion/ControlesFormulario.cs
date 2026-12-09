using SGNS.Servicios;

namespace ProyectoFinal_SGNS_Apache.Presentacion;

/// <summary>
/// reúne los detalles visuales que comparten las pantallas de captura
/// </summary>
internal static class ControlesFormulario
{
    /// <summary>
    /// traduce los datos de la operación
    /// </summary>
    public static void Traducir(Control contenedor, IdiomaServicio idiomas)
    {
        foreach (Control control in contenedor.Controls)
        {
            if (control.Tag is string clave) control.Text = idiomas.Obtener(clave);
            if (control is DataGridView tabla)
            {
                foreach (DataGridViewColumn columna in tabla.Columns)
                    columna.HeaderText = idiomas.Obtener((string)columna.Tag!);
            }
            Traducir(control, idiomas);
        }
    }

    /// <summary>
    /// atiende la operación de avisar
    /// </summary>
    public static void Avisar(Form ventana, IdiomaServicio idiomas, string clave, bool error = false)
    {
        MessageBox.Show(ventana, idiomas.Obtener(clave), idiomas.Obtener(error ? "Error" : "Aplicacion"), MessageBoxButtons.OK, error ? MessageBoxIcon.Error : MessageBoxIcon.Information);
    }

    /// <summary>
    /// confirma los datos de la operación
    /// </summary>
    public static bool Confirmar(Form ventana, IdiomaServicio idiomas, string clave, bool baja = false)
    {
        return MessageBox.Show(ventana, idiomas.Obtener(clave), idiomas.Obtener("Aplicacion"), MessageBoxButtons.OKCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.OK;
    }
}
