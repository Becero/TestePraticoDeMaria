using System;

namespace DeMaria.OsManager.Entities
{
    public class StatusHistoryEntry
    {
        public int Id { get; set; }
        public int OrdemServicoId { get; set; }
        public WorkOrderStatus StatusAnterior { get; set; }
        public WorkOrderStatus StatusNovo { get; set; }
        public DateTime DataHora { get; set; }
        public string Usuario { get; set; }
    }
}
