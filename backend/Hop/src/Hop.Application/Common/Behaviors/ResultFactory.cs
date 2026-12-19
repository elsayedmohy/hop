using System.Collections.Concurrent;
using System.Reflection;
using Hop.Domain.Common;

namespace Hop.Application.Common.Behaviors;
internal static class ResultFactory
{
    private static readonly MethodInfo GenericFailure =
        typeof(Result).GetMethods(BindingFlags.Public | BindingFlags.Static)
                      .Single(m => m.Name == nameof(Result.Failure) && m.IsGenericMethodDefinition);

    private static readonly ConcurrentDictionary<Type, Func<Error, object>> Cache = new();

    public static TResponse Failure<TResponse>(Error error) where TResponse : Result
    {
        var factory = Cache.GetOrAdd(typeof(TResponse), static type =>
        {
            if (type == typeof(Result))
                return e => Result.Failure(e);

            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Result<>))
            {
                var method = GenericFailure.MakeGenericMethod(type.GetGenericArguments()[0]);
                return e => method.Invoke(null, [e])!;
            }

            throw new InvalidOperationException(
                $"{type.Name} must be Result or Result<T> to be returned from a pipeline behavior.");
        });

        return (TResponse)factory(error);
    }
}
