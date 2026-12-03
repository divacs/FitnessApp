using FitnessApp.Application.Features.Memberships.DTOs;
using FluentValidation;

namespace FitnessApp.Application.Features.Memberships.Validators;

public class CreatePackage8RequestValidator : AbstractValidator<CreatePackage8Request>
{
    public CreatePackage8RequestValidator()
    {
        RuleFor(x => x.StartDate)
            .NotEmpty()
            .WithMessage("Datum početka je obavezan.");
    }
}
