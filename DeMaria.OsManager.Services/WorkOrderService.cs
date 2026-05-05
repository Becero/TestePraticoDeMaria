using System;
using System.Linq;
using DeMaria.OsManager.Entities;
using DeMaria.OsManager.Infra;
using DeMaria.OsManager.Repositories;

namespace DeMaria.OsManager.Services
{
    public class WorkOrderService
    {
        private readonly WorkOrderRepository _repository;
        private readonly CustomerRepository _customerRepository;
        private readonly ServiceCatalogRepository _serviceRepository;

        public WorkOrderService(WorkOrderRepository repository, CustomerRepository customerRepository, ServiceCatalogRepository serviceRepository)
        {
            _repository = repository;
            _customerRepository = customerRepository;
            _serviceRepository = serviceRepository;
        }

        public PagedResult<WorkOrder> Search(WorkOrderFilter filter)
        {
            return _repository.Search(filter);
        }

        public WorkOrder GetById(int id)
        {
            return _repository.GetById(id);
        }

        public int Save(WorkOrder workOrder, string usuario)
        {
            if (_customerRepository.GetById(workOrder.ClienteId) == null)
            {
                throw new DomainValidationException("Cliente informado nao existe.");
            }

            var existing = workOrder.Id == 0 ? null : _repository.GetById(workOrder.Id);
            if (existing != null &&
                (existing.Status == WorkOrderStatus.Concluida || existing.Status == WorkOrderStatus.Cancelada) &&
                ItemsChanged(existing, workOrder))
            {
                throw new DomainValidationException("Itens nao podem ser alterados quando a OS estiver concluida ou cancelada.");
            }

            foreach (var item in workOrder.Itens)
            {
                var service = _serviceRepository.GetById(item.ServicoId);
                if (service == null)
                {
                    throw new DomainValidationException("Servico informado nao existe.");
                }

                item.ServicoNome = service.Nome;
            }

            WorkOrderRules.PrepareForSave(workOrder);

            return _repository.Save(workOrder, string.IsNullOrWhiteSpace(usuario) ? Environment.UserName : usuario.Trim());
        }

        public static decimal CalculateItemTotal(decimal quantidade, decimal valorUnitario, decimal percentualImposto)
        {
            return WorkOrderRules.CalculateItemTotal(quantidade, valorUnitario, percentualImposto);
        }

        private static bool ItemsChanged(WorkOrder original, WorkOrder current)
        {
            if (original.Itens.Count != current.Itens.Count)
            {
                return true;
            }

            foreach (var pair in original.Itens.Zip(current.Itens, (a, b) => new { Original = a, Current = b }))
            {
                if (pair.Original.ServicoId != pair.Current.ServicoId ||
                    pair.Original.Quantidade != pair.Current.Quantidade ||
                    pair.Original.ValorUnitario != pair.Current.ValorUnitario ||
                    pair.Original.PercentualImpostoAplicado != pair.Current.PercentualImpostoAplicado)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
