using FluentValidation;

public class UpdateFixedAssetMaintenanceValidator : AbstractValidator<UpdateFixedAssetMaintenanceRequest>
{
    public UpdateFixedAssetMaintenanceValidator()
    {
        RuleFor(x => x.Date).NotEqual(default(DateTime));
        RuleFor(x => x.Type).IsInEnum().WithMessage("El tipo de mantenimiento no es válido.");
        RuleFor(x => x.Description).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Cost).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Observations).MaximumLength(500);
        RuleFor(x => x.ServiceProvider).MaximumLength(150);
    }
}
