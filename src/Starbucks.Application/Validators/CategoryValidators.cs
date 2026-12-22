using FluentValidation;
using Starbucks.Application.Categories.Commands;
using Starbucks.Application.Categories.Queries;

namespace Starbucks.Application.Validators;

public sealed class CategoryCreateCommandValidator : AbstractValidator<CategoryCreate.Command>
{
    public CategoryCreateCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Description)
            .MaximumLength(500);
    }
}

public sealed class CategoryUpdateCommandValidator : AbstractValidator<CategoryUpdate.Command>
{
    public CategoryUpdateCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Description)
            .MaximumLength(500);
    }
}

public sealed class CategoryDeleteCommandValidator : AbstractValidator<CategoryDelete.Command>
{
    public CategoryDeleteCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}

public sealed class CategoryGetByIdQueryValidator : AbstractValidator<CategoryGetById.Query>
{
    public CategoryGetByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
