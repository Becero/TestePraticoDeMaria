using DeMaria.OsManager.Entities;
using DeMaria.OsManager.Infra;
using DeMaria.OsManager.Services;
using Xunit;

namespace DeMaria.OsManager.Tests
{
    public class ServiceCatalogRulesTests
    {
        [Fact]
        public void NormalizeAndValidate_ShouldTrimName()
        {
            var service = new ServiceCatalogItem
            {
                Nome = "  Instalacao  ",
                ValorBase = 150m,
                PercentualImposto = 12m
            };

            ServiceCatalogRules.NormalizeAndValidate(service);

            Assert.Equal("Instalacao", service.Nome);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void NormalizeAndValidate_ShouldThrow_WhenBaseValueIsInvalid(decimal valorBase)
        {
            var service = new ServiceCatalogItem
            {
                Nome = "Servico",
                ValorBase = valorBase,
                PercentualImposto = 10m
            };

            var exception = Assert.Throws<DomainValidationException>(() => ServiceCatalogRules.NormalizeAndValidate(service));

            Assert.Equal("Valor base deve ser maior que zero.", exception.Message);
        }
    }
}
