using ServiceHub.Web.Models.ViewModels;

namespace ServiceHub.Web.Data.Repositories.Interfaces;

public interface IServiceRepository
{
    Task<ServiceCatalogPageViewModel> SearchServicesAsync(
        ServiceSearchCriteria criteria,
        CancellationToken cancellationToken = default);

    Task<ServiceCatalogItemViewModel?> GetServiceDetailsAsync(
        long id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ServiceCatalogItemViewModel>> GetServicesByProviderAsync(
        string providerUserId,
        bool activeOnly,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ServiceCatalogItemViewModel>> GetServicesByCategoryAsync(
        string category,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetActiveCategoriesAsync(
        CancellationToken cancellationToken = default);

    Task<int> CountActiveAsync(CancellationToken cancellationToken = default);

    Task<bool> SetActiveStatusAsync(
        long id,
        bool isActive,
        CancellationToken cancellationToken = default);
}
