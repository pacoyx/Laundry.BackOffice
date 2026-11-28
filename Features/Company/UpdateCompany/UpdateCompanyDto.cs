
public record UpdateCompanyDto(
int Id,
string NameComercial, string Description, string Address,
string City, string Country, string Email,
string Phone, string Website, int usuarioId,
string NameCompany, string DocumentType,
string NumberType, string Logo, string Facebook,
string Twitter, string Instagram, string Status,
string? TicketSchedule = null, string? TicketLegalText = null, string? TicketThanksMessage = null
);
