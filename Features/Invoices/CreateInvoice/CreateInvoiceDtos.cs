public record CreateInvoiceRequest(
    int CustomerId,
    int BranchId,
    int DocumentTypeId,
    string Serie,
    string Numero,
    string CurrencyId,
    decimal ExchangeRate,
    DateTime IssueDate,
    DateTime DueDate,
    string PaymentMethod,
    string TypePayment,
    int DaysCredit,
    string? Notes,
    List<CreateInvoiceDetailRequest> Details,
    bool IsIgvUnaffected = false
);

public record CreateInvoiceDetailRequest(
    int ProductId,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal Discount
);

public record CreateInvoiceResponse(
    long Id,
    string Serie,
    string Numero,
    string CurrencyId,
    decimal ExchangeRate,
    decimal SubTotal,
    decimal Igv,
    decimal Total,
    string PaymentMethod,
    string TypePayment,
    int DaysCredit,
    InvoiceStatus Status,
    bool IsIgvUnaffected
);
