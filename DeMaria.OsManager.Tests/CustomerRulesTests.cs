using DeMaria.OsManager.Entities;
using DeMaria.OsManager.Infra;
using DeMaria.OsManager.Services;
using Xunit;

namespace DeMaria.OsManager.Tests
{
    public class CustomerRulesTests
    {
        [Fact]
        public void NormalizeAndValidate_ShouldTrimAndNormalizeOptionalFields()
        {
            var customer = new Customer
            {
                Nome = "  Maria  ",
                Documento = "  12345678901  ",
                Email = "  maria@email.com  ",
                Telefone = "   "
            };

            CustomerRules.NormalizeAndValidate(customer);

            Assert.Equal("Maria", customer.Nome);
            Assert.Equal("12345678901", customer.Documento);
            Assert.Equal("maria@email.com", customer.Email);
            Assert.Null(customer.Telefone);
        }

        [Fact]
        public void NormalizeAndValidate_ShouldThrow_WhenNameIsMissing()
        {
            var customer = new Customer { Documento = "123" };

            var exception = Assert.Throws<DomainValidationException>(() => CustomerRules.NormalizeAndValidate(customer));

            Assert.Equal("Nome do cliente e obrigatorio.", exception.Message);
        }
    }
}
