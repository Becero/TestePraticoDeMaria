using System;
using System.Linq;
using DeMaria.OsManager.Entities;
using DeMaria.OsManager.Infra;

namespace DeMaria.OsManager.Services
{
    public static class WorkOrderRules
    {
        public static void PrepareForSave(WorkOrder workOrder)
        {
            if (workOrder == null)
            {
                throw new ArgumentNullException("workOrder");
            }

            if (workOrder.ClienteId <= 0)
            {
                throw new DomainValidationException("Selecione um cliente.");
            }

            if (workOrder.DataAbertura == DateTime.MinValue)
            {
                workOrder.DataAbertura = DateTime.Today;
            }

            foreach (var item in workOrder.Itens)
            {
                ValidateItem(item);
                item.ValorTotalItem = CalculateItemTotal(item.Quantidade, item.ValorUnitario, item.PercentualImpostoAplicado);
            }

            workOrder.ValorTotal = workOrder.Itens.Sum(i => i.ValorTotalItem);
            workOrder.Observacao = CustomerRules.TrimToNull(workOrder.Observacao);

            if (workOrder.Status == WorkOrderStatus.Concluida)
            {
                if (workOrder.ValorTotal <= 0)
                {
                    throw new DomainValidationException("Nao e permitido concluir OS com valor total zero.");
                }

                if (!workOrder.DataConclusao.HasValue)
                {
                    workOrder.DataConclusao = DateTime.Now;
                }
            }
            else if (workOrder.Status != WorkOrderStatus.Cancelada)
            {
                workOrder.DataConclusao = null;
            }
        }

        public static decimal CalculateItemTotal(decimal quantidade, decimal valorUnitario, decimal percentualImposto)
        {
            var subtotal = quantidade * valorUnitario;
            var imposto = subtotal * (percentualImposto / 100m);
            return decimal.Round(subtotal + imposto, 2);
        }

        private static void ValidateItem(WorkOrderItem item)
        {
            if (item.Quantidade <= 0)
            {
                throw new DomainValidationException("Quantidade do item deve ser maior que zero.");
            }

            if (item.ValorUnitario <= 0)
            {
                throw new DomainValidationException("Valor unitario do item deve ser maior que zero.");
            }

            if (item.PercentualImpostoAplicado < 0 || item.PercentualImpostoAplicado > 100)
            {
                throw new DomainValidationException("Percentual de imposto aplicado invalido.");
            }
        }
    }
}
