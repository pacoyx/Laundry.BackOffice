using FluentValidation;

public class CreateCustomerSiteValidator : AbstractValidator<CreateCustomerSiteRequest>
{
    public CreateCustomerSiteValidator()
    {
        RuleFor(x => x.CustomerId).GreaterThan(0).WithMessage("Debe indicar el cliente.");
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre de la sede es obligatorio.")
            .Must(n => n == null || n.Trim().Length <= 150).WithMessage("El nombre de la sede no puede superar 150 caracteres.");
        RuleFor(x => x.Address)
            .Must(a => a == null || a.Trim().Length <= 300).WithMessage("La dirección no puede superar 300 caracteres.");
    }
}

public class UpdateCustomerSiteValidator : AbstractValidator<UpdateCustomerSiteRequest>
{
    public UpdateCustomerSiteValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre de la sede es obligatorio.")
            .Must(n => n == null || n.Trim().Length <= 150).WithMessage("El nombre de la sede no puede superar 150 caracteres.");
        RuleFor(x => x.Address)
            .Must(a => a == null || a.Trim().Length <= 300).WithMessage("La dirección no puede superar 300 caracteres.");
    }
}

public class CreateCustomerAreaValidator : AbstractValidator<CreateCustomerAreaRequest>
{
    public CreateCustomerAreaValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre del área es obligatorio.")
            .Must(n => n == null || n.Trim().Length <= 150).WithMessage("El nombre del área no puede superar 150 caracteres.");
    }
}

public class UpdateCustomerAreaValidator : AbstractValidator<UpdateCustomerAreaRequest>
{
    public UpdateCustomerAreaValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre del área es obligatorio.")
            .Must(n => n == null || n.Trim().Length <= 150).WithMessage("El nombre del área no puede superar 150 caracteres.");
    }
}
