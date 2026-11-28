using Microsoft.EntityFrameworkCore;

public static class GetPrintJobEndpoint
{
    public static void MapGetPrintJob(
        this IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/printjobs/{id:long}",
            async (
                long id,
                RecepcionDbContext db) =>
            {
                var printJob =
                    await db.PrintQueues
                        .Include(x => x.WorkGuideMain)
                            .ThenInclude(w => w.Customer)
                        .Include(x => x.WorkGuideMain)
                            .ThenInclude(w => w.WorkGuideDetails)
                                .ThenInclude(d => d.Product)
                        .Include(x => x.WorkGuideMain)
                            .ThenInclude(w => w.User)
                        .FirstOrDefaultAsync(x =>
                            x.Id == id);

                if (printJob is null)
                {
                    return Results.NotFound();
                }

                var response = PrintJobResponseMapper.Map(
                    printJob.WorkGuideMain,
                    printJob.Id,
                    printJob.PrinterId,
                    printJob.PrintCopy > 0);

                return Results.Ok(response);
            });
    }
}
