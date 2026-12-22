using FluentValidation;
using Starbucks.Application.Ingredients.Commands;
using Starbucks.Application.Ingredients.Queries;

namespace Starbucks.Application.Validators;

public sealed class IngredientCreateCommandValidator : AbstractValidator<IngredientCreate.Command>
{
    public IngredientCreateCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(100);
    }
}

public sealed class IngredientUpdateCommandValidator : AbstractValidator<IngredientUpdate.Command>
{
    public IngredientUpdateCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(100);
    }
}

public sealed class IngredientDeleteCommandValidator : AbstractValidator<IngredientDelete.Command>
{
    public IngredientDeleteCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}

public sealed class IngredientGetByIdQueryValidator : AbstractValidator<IngredientGetById.Query>
{
    public IngredientGetByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
