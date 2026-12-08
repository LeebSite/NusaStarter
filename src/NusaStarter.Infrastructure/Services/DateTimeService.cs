using NusaStarter.Application.Common.Interfaces;

namespace NusaStarter.Infrastructure.Services;

public class DateTimeService : IDateTimeService
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
