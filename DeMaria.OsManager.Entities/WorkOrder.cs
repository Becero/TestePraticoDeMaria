using System;
using System.Collections.Generic;

namespace DeMaria.OsManager.Entities
{
    public class WorkOrder
    {
        public WorkOrder()
        {
            Itens = new List<WorkOrderItem>();
        }

        public int Id { get; set; }
        public int ClienteId { get; set; }
        public string ClienteNome { get; set; }
        public DateTime DataAbertura { get; set; }
        public DateTime? DataConclusao { get; set; }
        public WorkOrderStatus Status { get; set; }
        public string Observacao { get; set; }
        public decimal ValorTotal { get; set; }
        public int Versao { get; set; }
        public List<WorkOrderItem> Itens { get; set; }
    }
}
