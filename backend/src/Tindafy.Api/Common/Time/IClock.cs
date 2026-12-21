namespace Tindafy.Api.Common.Time;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}