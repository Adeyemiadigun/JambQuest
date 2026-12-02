using JamQuest.Application.Features.Mocks.Queries;

namespace JamQuest.Application.Features.Mocks.Validators;

public sealed class GetUtmeMockHistoryQueryValidator : AbstractValidator<GetUtmeMockHistoryQuery>
{
    public GetUtmeMockHistoryQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}
