using System;
using DeMaria.OsManager.Entities;
using DeMaria.OsManager.Infra;

namespace DeMaria.OsManager.Services
{
    public static class ServiceCatalogRules
    {
        public static void NormalizeAndValidate(ServiceCatalogItem service)
        {
            if (service == null)
            {
                throw new ArgumentNullException("service");
            }

            if (string.IsNullOrWhiteSpace(service.Nome))
            {
                throw new DomainValidationException("Nome do servico e obrigatorio.");
            }

            if (service.ValorBase <= 0)
            {
                throw new DomainValidationException("Valor base deve ser maior que zero.");
            }

            if (service.PercentualImposto < 0 || service.PercentualImposto > 100)
            {
                throw new DomainValidationException("Percentual de imposto deve estar entre 0 e 100.");
            }

            service.Nome = service.Nome.Trim();
        }
    }
}
