using System.Collections.Generic;
using DeMaria.OsManager.Entities;
using DeMaria.OsManager.Services;
using Xunit;

namespace DeMaria.OsManager.Tests
{
    public class ReportSummaryBuilderTests
    {
        [Fact]
        public void Build_ShouldAggregateTotals()
        {
            var rows = new List<WorkOrderReportRow>
            {
                new WorkOrderReportRow { OrdemServicoId = 1, ValorTotal = 120m, ValorImpostos = 20m },
                new WorkOrderReportRow { OrdemServicoId = 2, ValorTotal = 80m, ValorImpostos = 8m }
            };

            var summary = ReportSummaryBuilder.Build(rows);

            Assert.Equal(2, summary.QuantidadeOs);
            Assert.Equal(200m, summary.TotalGeral);
            Assert.Equal(28m, summary.TotalImpostos);
        }
    }
}
