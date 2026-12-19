using FluentValidation;
using Hop.Application.Common.Errors;
using Hop.Domain.Common;
using MediatR;

namespace Hop.Application.Common.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Result
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var validatorList = validators as IValidator<TRequest>[] ?? validators.ToArray();
        if (validatorList.Length == 0)
            return await next();

        var context = new ValidationContext<TRequest>(request);

        var results = await Task.WhenAll(
            validatorList.Select(v => v.ValidateAsync(context, cancellationToken)));

        var errors = results
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .Select(f => new FieldError(f.PropertyName, f.ErrorMessage, f.ErrorCode))
            .Distinct()
            .ToList();

        return errors.Count == 0
            ? await next()
            : ResultFactory.Failure<TResponse>(new ValidationError(errors));
    }
}
