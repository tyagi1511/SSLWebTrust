namespace AuthSolution.Application.Common;

public interface IDateTimeProvider
{
    DateTimeOffset UtcNow { get; }
}
