/// <summary>
/// Textos de encabezado y pie del ticket/PDF de la guia, tomados de la empresa activa (tabla Companies).
/// Cualquier valor vacio hace que esa linea o seccion no se muestre.
/// </summary>
public sealed record WorkGuideTicketHeader(
    string CompanyName,
    string Address,
    string Phone,
    string Schedule,
    string Website,
    List<string> LegalLines,
    string ThanksMessage)
{
    public static WorkGuideTicketHeader? FromCompany(Company? company)
    {
        if (company is null)
        {
            return null;
        }

        var name = string.IsNullOrWhiteSpace(company.NameComercial) ? company.NameCompany : company.NameComercial;

        return new WorkGuideTicketHeader(
            (name ?? string.Empty).Trim(),
            company.Address?.Trim() ?? string.Empty,
            company.Phone?.Trim() ?? string.Empty,
            company.TicketSchedule?.Trim() ?? string.Empty,
            company.WebSite?.Trim() ?? string.Empty,
            CompanyTicketText.SplitLines(company.TicketLegalText),
            company.TicketThanksMessage?.Trim() ?? string.Empty);
    }
}
