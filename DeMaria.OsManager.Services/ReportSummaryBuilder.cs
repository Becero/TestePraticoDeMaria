using System;
using System.Collections.Generic;
using System.Linq;
using DeMaria.OsManager.Entities;

namespace DeMaria.OsManager.Services
{
    public static class ReportSummaryBuilder
    {
        public static WorkOrderReportSummary Build(IList<WorkOrderReportRow> rows)
        {
            if (rows == null)
            {
                throw new ArgumentNullException("rows");
            }

            return new WorkOrderReportSummary
            {
                QuantidadeOs = rows.Count,
                TotalGeral = rows.Sum(r => r.ValorTotal),
                TotalImpostos = rows.Sum(r => r.ValorImpostos)
            };
        }
    }
}
