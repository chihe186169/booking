using BookingSimulator.Api.Domain.Entities;

namespace BookingSimulator.Api.UseCase.Ports;

public interface IIntegrationSettingRepository
{
    Task<IntegrationSetting?> GetAsync(CancellationToken cancellationToken = default);

    Task AddAsync(IntegrationSetting setting, CancellationToken cancellationToken = default);
}
