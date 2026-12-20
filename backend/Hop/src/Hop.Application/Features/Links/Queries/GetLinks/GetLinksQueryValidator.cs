using FluentValidation;

namespace Hop.Application.Features.Links.Queries.GetLinks;

public sealed class GetLinksQueryValidator : AbstractValidator<GetLinksQuery>
{
    public GetLinksQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithErrorCode("Page.Invalid").WithMessage("Page starts at 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, GetLinksQuery.MaxPageSize).WithErrorCode("PageSize.Invalid")
            .WithMessage($"Page size must be between 1 and {GetLinksQuery.MaxPageSize}.");

        RuleFor(x => x.Search!)
            .MaximumLength(GetLinksQuery.MaxSearchLength).WithErrorCode("Search.TooLong")
            .WithMessage($"Search can be at most {GetLinksQuery.MaxSearchLength} characters.")
            .When(x => x.Search is not null);
    }
}