public record CustomerAreaDto(long Id, string Name, bool IsActive);

public record CustomerSiteDto(long Id, string Name, string? Address, bool IsActive, List<CustomerAreaDto> Areas);

public record CreateCustomerSiteRequest(int CustomerId, string Name, string? Address);

public record UpdateCustomerSiteRequest(string Name, string? Address, bool IsActive);

public record CreateCustomerAreaRequest(string Name);

public record UpdateCustomerAreaRequest(string Name, bool IsActive);
