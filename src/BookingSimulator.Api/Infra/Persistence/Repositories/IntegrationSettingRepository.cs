using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.UseCase.Ports;
using Microsoft.EntityFrameworkCore;

namespace BookingSimulator.Api.Infra.Persistence.Repositories;

public sealed class IntegrationSettingRepository(BookingSimulatorDbContext db) : IIntegrationSettingRepository
{
    public Task<IntegrationSetting?> GetAsync(CancellationToken cancellationToken = default) =>
        db.IntegrationSettings
            .OrderBy(setting => setting.IntegrationSettingId)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task AddAsync(IntegrationSetting setting, CancellationToken cancellationToken = default)
    {
        await db.IntegrationSettings.AddAsync(setting, cancellationToken);
    }
}
