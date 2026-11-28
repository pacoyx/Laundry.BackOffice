public record GetCompaniesDto(
    int Id, 
    string NameComercial,
    string Description, string Address,
    string Email, string Phone,
    string Website, int UsuarioId,
    string NameCompany, string DocumentType,
    string NumberType, string Logo, string Facebook,
    string Twitter, string Instagram,
    string TicketSchedule, string TicketLegalText, string TicketThanksMessage
);