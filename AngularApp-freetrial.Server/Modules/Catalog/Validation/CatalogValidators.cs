using AngularApp_freetrial.Server.Modules.Catalog.Contracts;
using FluentValidation;

namespace AngularApp_freetrial.Server.Modules.Catalog.Validation;

internal static class CatalogValidationRules
{
    public static IRuleBuilderOptions<T, string> ValidCategoryName<T>(this IRuleBuilder<T, string> ruleBuilder) =>
        ruleBuilder
            .NotEmpty().WithMessage("Category name is required.")
            .MaximumLength(120).WithMessage("Category name must not exceed 120 characters.");

    public static IRuleBuilderOptions<T, string> ValidCategorySlug<T>(this IRuleBuilder<T, string> ruleBuilder) =>
        ruleBuilder
            .NotEmpty().WithMessage("Category slug is required.")
            .MaximumLength(120).WithMessage("Category slug must not exceed 120 characters.")
            .Matches("^[a-z0-9]+(?:-[a-z0-9]+)*$")
            .WithMessage("Slug must contain lowercase letters, numbers, and hyphens only (e.g. 'smart-phones').");
}

public sealed class CreateCategoryRequestValidator : AbstractValidator<CreateCategoryRequest>
{
    public CreateCategoryRequestValidator()
    {
        RuleFor(x => x.Name).ValidCategoryName();
        RuleFor(x => x.Slug).ValidCategorySlug();
    }
}

public sealed class RenameCategoryRequestValidator : AbstractValidator<RenameCategoryRequest>
{
    public RenameCategoryRequestValidator()
    {
        RuleFor(x => x.Name).ValidCategoryName();
        RuleFor(x => x.Slug).ValidCategorySlug();
    }
}

public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(x => x.CategoryId)
            .NotEmpty().WithMessage("CategoryId is required.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Product name is required.")
            .MaximumLength(200).WithMessage("Product name must not exceed 200 characters.");

        RuleFor(x => x.Sku)
            .NotEmpty().WithMessage("SKU is required.")
            .MaximumLength(64).WithMessage("SKU must not exceed 64 characters.")
            .Matches("^[A-Za-z0-9\\-_]+$")
            .WithMessage("SKU may only contain letters, numbers, hyphens, and underscores.");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Price must be greater than zero.");

        RuleFor(x => x.StockQuantity)
            .GreaterThanOrEqualTo(0).WithMessage("Stock quantity cannot be negative.");
    }
}

public sealed class UpdateProductPriceRequestValidator : AbstractValidator<UpdateProductPriceRequest>
{
    public UpdateProductPriceRequestValidator()
    {
        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Price must be greater than zero.");
    }
}
