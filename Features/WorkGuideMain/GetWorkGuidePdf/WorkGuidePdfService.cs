using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

public class WorkGuidePdfService : IWorkGuidePdfService
{
    // Lado mayor de las fotos: suficiente para el ancho de 80 mm del recibo sin inflar el PDF.
    private const int PhotoMaxSide = 800;
    private const int PhotoQuality = 75;
    // Resolucion del PNG: ~690 px de ancho para el rollo de 80 mm (legible en WhatsApp sin inflar el archivo).
    private const int PngDpi = 220;

    private readonly RecepcionDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly IImageCompressor _imageCompressor;
    private readonly ICompanyProfileService _companyProfileService;
    private readonly ILogger<WorkGuidePdfService> _logger;

    public WorkGuidePdfService(
        RecepcionDbContext db,
        IFileStorageService storage,
        IImageCompressor imageCompressor,
        ICompanyProfileService companyProfileService,
        ILogger<WorkGuidePdfService> logger)
    {
        _db = db;
        _storage = storage;
        _imageCompressor = imageCompressor;
        _companyProfileService = companyProfileService;
        _logger = logger;
    }

    public async Task<WorkGuidePdfResult?> GenerateAsync(int workGuideId, WorkGuideDocumentFormat format = WorkGuideDocumentFormat.Pdf, CancellationToken cancellationToken = default)
    {
        var workGuide = await _db.WorkGuideMains
            .AsNoTracking()
            .IncludeTicketData()
            .FirstOrDefaultAsync(x => x.Id == workGuideId, cancellationToken);

        if (workGuide is null)
        {
            return null;
        }

        // Mismos datos que recibe el worker para imprimir el ticket (sin copia de control).
        var ticket = PrintJobResponseMapper.Map(workGuide, printQueueId: 0, printerId: 0, imprimirCopia: false);

        var photos = await LoadPhotosAsync(workGuideId, cancellationToken);

        // Encabezado y pie desde la empresa activa; si no hay, el PDF sale sin encabezado.
        var header = WorkGuideTicketHeader.FromCompany(await _companyProfileService.GetCompanyAsync(cancellationToken));
        if (header is null)
        {
            _logger.LogWarning("No hay empresa activa: el PDF de la guia {WorkGuideId} sale sin encabezado", workGuideId);
        }

        var document = new WorkGuidePdfDocument(ticket, header, photos);
        var baseName = $"guia-{ticket.SerieGuia}-{ticket.NumeroGuia}";

        if (format == WorkGuideDocumentFormat.Png)
        {
            // La pagina es continua (un solo rollo de 80 mm), asi que sale una sola imagen.
            var png = document.GenerateImages(new ImageGenerationSettings
            {
                ImageFormat = ImageFormat.Png,
                RasterDpi = PngDpi
            }).First();

            return new WorkGuidePdfResult(png, $"{baseName}.png", "image/png");
        }

        return new WorkGuidePdfResult(document.GeneratePdf(), $"{baseName}.pdf", "application/pdf");
    }

    private async Task<List<WorkGuidePdfPhoto>> LoadPhotosAsync(int workGuideId, CancellationToken cancellationToken)
    {
        var itemPhotos = await _db.ItemPhotos
            .AsNoTracking()
            .Where(x => x.WorkGuideMainId == workGuideId)
            .OrderBy(x => x.Stage)
            .ThenBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

        var result = new List<WorkGuidePdfPhoto>();

        foreach (var photo in itemPhotos)
        {
            try
            {
                var original = await ReadAllBytesAsync(photo.BlobUrl, cancellationToken);

                // CreateThumbnail (con lado mayor amplio) en vez de CompressToJpeg: ademas de comprimir,
                // aplica la orientacion EXIF de las fotos de celular y devuelve null si no se puede decodificar.
                var image = _imageCompressor.CreateThumbnail(original, PhotoMaxSide, PhotoQuality);
                if (image is null)
                {
                    _logger.LogWarning(
                        "No se pudo decodificar la foto {PhotoId} de la guia {WorkGuideId}; se omite del PDF",
                        photo.Id, workGuideId);
                    continue;
                }

                result.Add(new WorkGuidePdfPhoto(photo.Stage, ToPeruTime(photo.CreatedAt), image));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex,
                    "No se pudo leer la foto {PhotoId} de la guia {WorkGuideId}; se omite del PDF",
                    photo.Id, workGuideId);
            }
        }

        return result;
    }

    private async Task<byte[]> ReadAllBytesAsync(string filePath, CancellationToken cancellationToken)
    {
        await using var stream = await _storage.OpenReadAsync(filePath, cancellationToken);
        using var memoryStream = new MemoryStream();
        await stream.CopyToAsync(memoryStream, cancellationToken);
        return memoryStream.ToArray();
    }

    // ItemPhoto.CreatedAt se guarda en UTC; en el PDF se muestra en hora de Peru (UTC-5, sin horario de verano).
    private static DateTime ToPeruTime(DateTime utc)
    {
        var value = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        try
        {
            return TimeZoneInfo.ConvertTimeFromUtc(value, TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"));
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return value.AddHours(-5);
        }
    }
}

public sealed record WorkGuidePdfPhoto(WorkGuideEvidenceStage Stage, DateTime TakenAt, byte[] ImageBytes);
