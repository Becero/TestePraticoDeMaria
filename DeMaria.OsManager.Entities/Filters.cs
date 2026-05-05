using System;

namespace DeMaria.OsManager.Entities
{
    public class CustomerFilter
    {
        public string Nome { get; set; }
        public string Documento { get; set; }
        public bool? Ativo { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class ServiceFilter
    {
        public string Nome { get; set; }
        public bool? Ativo { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class WorkOrderFilter
    {
        public DateTime? DataInicial { get; set; }
        public DateTime? DataFinal { get; set; }
        public int? ClienteId { get; set; }
        public WorkOrderStatus? Status { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class ReportFilter
    {
        public DateTime? DataInicial { get; set; }
        public DateTime? DataFinal { get; set; }
        public int? ClienteId { get; set; }
        public WorkOrderStatus? Status { get; set; }
    }
}
