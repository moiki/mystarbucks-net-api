using FluentValidation;
using Starbucks.Application.Coffees.Commands;
using Starbucks.Application.Coffees.Queries;

namespace Starbucks.Application.Validators;

public sealed class CoffeeCreateCommandValidator : AbstractValidator<CoffeeCreate.Command>
{
    public CoffeeCreateCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Description)
            .MaximumLength(500);

        RuleFor(x => x.Price)
            .GreaterThan(0)
            .LessThanOrEqualTo(99999999.99m)
            .PrecisionScale(10, 2, ignoreTrailingZeros: true);

        RuleFor(x => x.Image)
            .MaximumLength(500);

        RuleFor(x => x.CategoryId)
            .NotEmpty();
    }
}

public sealed class CoffeeUpdateCommandValidator : AbstractValidator<CoffeeUpdate.Command>
{
    public CoffeeUpdateCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Description)
            .MaximumLength(500);

        RuleFor(x => x.Price)
            .GreaterThan(0)
            .LessThanOrEqualTo(99999999.99m)
            .PrecisionScale(10, 2, ignoreTrailingZeros: true);

        RuleFor(x => x.Image)
            .MaximumLength(500);

        RuleFor(x => x.CategoryId)
            .NotEmpty();
    }
}

public sealed class CoffeeDeleteCommandValidator : AbstractValidator<CoffeeDelete.Command>
{
    public CoffeeDeleteCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}

public sealed class CoffeeGetByIdQueryValidator : AbstractValidator<CoffeeGetById.Query>
{
    public CoffeeGetByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}

public sealed class CoffeeIngredientsGetQueryValidator : AbstractValidator<CoffeeIngredientsGet.Query>
{
    public CoffeeIngredientsGetQueryValidator()
    {
        RuleFor(x => x.CoffeeId)
            .NotEmpty();
    }
}

public sealed class CoffeeIngredientAddCommandValidator : AbstractValidator<CoffeeIngredientAdd.Command>
{
    public CoffeeIngredientAddCommandValidator()
    {
        RuleFor(x => x.CoffeeId)
            .NotEmpty();

        RuleFor(x => x.IngredientId)
            .NotEmpty();
    }
}

public sealed class CoffeeIngredientRemoveCommandValidator : AbstractValidator<CoffeeIngredientRemove.Command>
{
    public CoffeeIngredientRemoveCommandValidator()
    {
        RuleFor(x => x.CoffeeId)
            .NotEmpty();

        RuleFor(x => x.IngredientId)
            .NotEmpty();
    }
}
