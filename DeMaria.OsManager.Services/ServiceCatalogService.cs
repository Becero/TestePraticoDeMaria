using DeMaria.OsManager.Entities;
using DeMaria.OsManager.Repositories;

namespace DeMaria.OsManager.Services
{
    public class ServiceCatalogService
    {
        private readonly ServiceCatalogRepository _repository;

        public ServiceCatalogService(ServiceCatalogRepository repository)
        {
            _repository = repository;
        }

        public PagedResult<ServiceCatalogItem> Search(ServiceFilter filter)
        {
            return _repository.Search(filter);
        }

        public ServiceCatalogItem GetById(int id)
        {
            return _repository.GetById(id);
        }

        public ServiceCatalogItem[] GetActiveServices()
        {
            return _repository.GetActiveServices();
        }

        public int Save(ServiceCatalogItem service)
        {
            ServiceCatalogRules.NormalizeAndValidate(service);
            return _repository.Save(service);
        }
    }
}
