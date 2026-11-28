using Microsoft.EntityFrameworkCore;

/// <summary>
/// Arma los datos del ticket de una guia de trabajo (lo que imprime el worker termico). Lo usan el
/// endpoint que consulta el worker (a partir de un PrintQueue) y el PDF de la guia (a partir del id
/// de la guia), para que ambos muestren exactamente la misma informacion.
/// </summary>
public static class PrintJobResponseMapper
{
    public static IQueryable<WorkGuideMain> IncludeTicketData(this IQueryable<WorkGuideMain> query) =>
        query
            .Include(w => w.Customer)
            .Include(w => w.WorkGuideDetails)
                .ThenInclude(d => d.Product)
            .Include(w => w.User);

    public static PrintJobResponse Map(
        WorkGuideMain workGuide,
        long printQueueId,
        int printerId,
        bool imprimirCopia)
    {
        return new PrintJobResponse(
            printQueueId,
            workGuide.Id,
            workGuide.SerieGuia,
            workGuide.NumeroGuia,
            workGuide.FechaOperacion,
            workGuide.FechaHoraEntrega,
            workGuide.Customer != null
                ? $"{workGuide.Customer.FirtsName} {workGuide.Customer.LastName}"
                : string.Empty,
            workGuide.Customer!.Phone!,
            workGuide.Customer!.Address!,
            workGuide.TipoPago,
            workGuide.DescripcionPago,
            workGuide.Total,
            workGuide.Acuenta,
            workGuide.Saldo,
            workGuide.Observaciones,
            workGuide.MensajeAlertas,
            printerId,
            workGuide.User != null ? workGuide.User.UserName : string.Empty,
            workGuide.TipoRecepcion == "D",
            imprimirCopia,
            workGuide.WorkGuideDetails.Select(d => new PrintJobDetailResponse(
                d.ProductId,
                d.Product != null ? d.Product.Name : string.Empty,
                d.Cant,
                d.Precio,
                d.Total,
                d.Observaciones,
                d.Ubicacion,
                d.Identificador
            )).ToList()
        );
    }
}
