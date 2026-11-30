using ServiceHub.Web.Models.ViewModels;

namespace ServiceHub.Web.Data.Repositories.Interfaces;

public interface IProviderRepository
{
    Task<ProviderDetailsViewModel?> GetProviderProfileAsync(
        string providerUserId,
        CancellationToken cancellationToken = default);

    Task<ProviderDetailsViewModel?> GetProviderDetailsAsync(
        string providerUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProviderOptionViewModel>> GetActiveProvidersAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProviderOptionViewModel>> GetAllProvidersAsync(
        CancellationToken cancellationToken = default);
}
