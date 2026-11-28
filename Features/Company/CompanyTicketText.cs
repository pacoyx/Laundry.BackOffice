/// <summary>
/// Normaliza los textos del ticket de la empresa (horario, texto legal, agradecimiento): recorta
/// espacios, unifica saltos de linea a \n y guarda null cuando queda vacio.
/// </summary>
public static class CompanyTicketText
{
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Replace("\r\n", "\n").Replace('\r', '\n').Trim();
    }

    /// <summary>Renglones no vacios de un texto multilinea (p. ej. una linea legal por renglon).</summary>
    public static List<string> SplitLines(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? []
            : value.Replace("\r\n", "\n").Split('\n')
                .Select(x => x.Trim())
                .Where(x => x.Length > 0)
                .ToList();
}
