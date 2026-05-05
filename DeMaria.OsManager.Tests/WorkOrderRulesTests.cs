using System;
using DeMaria.OsManager.Entities;
using DeMaria.OsManager.Infra;
using DeMaria.OsManager.Services;
using Xunit;

namespace DeMaria.OsManager.Tests
{
    public class WorkOrderRulesTests
    {
        [Fact]
        public void CalculateItemTotal_ShouldApplyTaxAndRound()
        {
            var total = WorkOrderRules.CalculateItemTotal(3m, 10.105m, 10m);

            Assert.Equal(33.35m, total);
        }

        [Fact]
        public void PrepareForSave_ShouldRecalculateItemsAndSetCompletionDate()
        {
            var workOrder = new WorkOrder
            {
                ClienteId = 1,
                Status = WorkOrderStatus.Concluida,
                Observacao = "  Teste  "
            };
            workOrder.Itens.Add(new WorkOrderItem
            {
                ServicoId = 1,
                Quantidade = 2m,
                ValorUnitario = 100m,
                PercentualImpostoAplicado = 15m
            });

            WorkOrderRules.PrepareForSave(workOrder);

            Assert.Equal(230m, workOrder.ValorTotal);
            Assert.Equal(230m, workOrder.Itens[0].ValorTotalItem);
            Assert.Equal("Teste", workOrder.Observacao);
            Assert.True(workOrder.DataConclusao.HasValue);
            Assert.Equal(DateTime.Today, workOrder.DataAbertura.Date);
        }

        [Fact]
        public void PrepareForSave_ShouldClearCompletionDate_WhenStatusIsNotFinal()
        {
            var workOrder = new WorkOrder
            {
                ClienteId = 1,
                Status = WorkOrderStatus.EmAndamento,
                DataConclusao = new DateTime(2024, 1, 10)
            };
            workOrder.Itens.Add(new WorkOrderItem
            {
                ServicoId = 1,
                Quantidade = 1m,
                ValorUnitario = 50m,
                PercentualImpostoAplicado = 0m
            });

            WorkOrderRules.PrepareForSave(workOrder);

            Assert.Null(workOrder.DataConclusao);
        }

        [Fact]
        public void PrepareForSave_ShouldThrow_WhenConcludingZeroValueWorkOrder()
        {
            var workOrder = new WorkOrder
            {
                ClienteId = 1,
                Status = WorkOrderStatus.Concluida
            };

            var exception = Assert.Throws<DomainValidationException>(() => WorkOrderRules.PrepareForSave(workOrder));

            Assert.Equal("Nao e permitido concluir OS com valor total zero.", exception.Message);
        }
    }
}
