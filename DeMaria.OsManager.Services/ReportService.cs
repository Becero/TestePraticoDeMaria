using System.Collections.Generic;
using System.Linq;
using DeMaria.OsManager.Entities;
using DeMaria.OsManager.Repositories;

namespace DeMaria.OsManager.Services
{
    public class ReportService
    {
        private readonly ReportRepository _repository;
        private readonly CustomerRepository _customerRepository;

        public ReportService(ReportRepository repository, CustomerRepository customerRepository)
        {
            _repository = repository;
            _customerRepository = customerRepository;
        }

        public List<WorkOrderReportRow> GetRows(ReportFilter filter)
        {
            return _repository.GetWorkOrdersByClient(filter);
        }

        public WorkOrderReportSummary GetSummary(IList<WorkOrderReportRow> rows)
        {
            return ReportSummaryBuilder.Build(rows);
        }

        public Customer[] GetActiveCustomers()
        {
            return _customerRepository.GetActiveCustomers();
        }
    }
}
