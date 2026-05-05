using System;
using DeMaria.OsManager.Entities;
using DeMaria.OsManager.Infra;

namespace DeMaria.OsManager.Services
{
    public static class CustomerRules
    {
        public static void NormalizeAndValidate(Customer customer)
        {
            if (customer == null)
            {
                throw new ArgumentNullException("customer");
            }

            if (string.IsNullOrWhiteSpace(customer.Nome))
            {
                throw new DomainValidationException("Nome do cliente e obrigatorio.");
            }

            if (string.IsNullOrWhiteSpace(customer.Documento))
            {
                throw new DomainValidationException("Documento do cliente e obrigatorio.");
            }

            customer.Nome = customer.Nome.Trim();
            customer.Documento = customer.Documento.Trim();
            customer.Email = TrimToNull(customer.Email);
            customer.Telefone = TrimToNull(customer.Telefone);
        }

        public static string TrimToNull(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
