using System;

namespace DeMaria.OsManager.Entities
{
    public class WorkOrderReportRow
    {
        public int OrdemServicoId { get; set; }
        public string ClienteNome { get; set; }
        public DateTime DataAbertura { get; set; }
        public string Status { get; set; }
        public decimal ValorTotal { get; set; }
        public decimal ValorImpostos { get; set; }
    }

    public class WorkOrderReportSummary
    {
        public int QuantidadeOs { get; set; }
        public decimal TotalGeral { get; set; }
        public decimal TotalImpostos { get; set; }
    }
}
