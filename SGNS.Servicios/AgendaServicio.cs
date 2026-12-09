using SGNS.Dominio;

namespace SGNS.Servicios;

/// <summary>
/// revisa los intervalos sin rechazar citas que empiezan al terminar otra
/// </summary>
public static class AgendaServicio
{
    /// <summary>
    /// detecta intervalos que coinciden para el mismo empleado y permite citas consecutivas
    /// </summary>
    public static bool HaySolapamiento(IntervaloAgenda nueva, List<IntervaloAgenda> existentes)
    {
        foreach (IntervaloAgenda cita in existentes)
        {
            if (cita.Id != nueva.Id && cita.EmpleadoId == nueva.EmpleadoId && nueva.Inicio < cita.Fin && nueva.Fin > cita.Inicio)
                return true;
        }
        return false;
    }

    /// <summary>
    /// comprueba que la atención termine después de iniciar y quede dentro del horario del negocio
    /// </summary>
    public static string ValidarHorario(DateTime inicio, DateTime fin, ConfiguracionNegocio configuracion)
    {
        if (inicio >= fin || inicio.Date != fin.Date) return "IntervaloInvalido";
        TimeOnly apertura = TimeOnly.ParseExact(configuracion.HoraApertura, "HH:mm");
        TimeOnly cierre = TimeOnly.ParseExact(configuracion.HoraCierre, "HH:mm");
        if (TimeOnly.FromDateTime(inicio) < apertura || TimeOnly.FromDateTime(fin) > cierre) return "FueraHorario";
        return "";
    }
}
