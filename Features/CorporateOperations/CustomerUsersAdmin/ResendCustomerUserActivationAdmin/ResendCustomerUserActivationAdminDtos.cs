public record ResendCustomerUserActivationAdminResponse(
    long Id,
    string UserName,
    string Email,
    string ActivationUrl,
    bool EmailSent
);
