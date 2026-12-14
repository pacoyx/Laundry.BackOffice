// Fuente única de la fecha de entrega de una guía: 2 días después de la operación,
// nunca en domingo (se pasa al lunes) y siempre a partir de las 12:00 del mediodía.
// El worker de impresión y el PDF imprimen este valor tal cual viene.
public static class DeliveryDateCalculator
{
    private const int DiasEntrega = 2;
    private static readonly TimeSpan HoraEntrega = new(12, 0, 0);

    public static DateTime Calcular(DateTime fechaOperacion)
    {
        var dia = fechaOperacion.Date.AddDays(DiasEntrega);
        if (dia.DayOfWeek == DayOfWeek.Sunday)
            dia = dia.AddDays(1);
        return dia + HoraEntrega;
    }
}
