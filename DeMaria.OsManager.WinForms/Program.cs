using System;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using DeMaria.OsManager.Infra;
using DeMaria.OsManager.Repositories;
using DeMaria.OsManager.Services;

namespace DeMaria.OsManager.WinForms
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            var culture = new CultureInfo("pt-BR");
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var connectionString = AppSettings.GetConnectionString();
            var logger = new FileLogger(AppSettings.GetLogDirectory());
            var dbFactory = new DbConnectionFactory(connectionString);

            var customerRepository = new CustomerRepository(dbFactory, logger);
            var serviceRepository = new ServiceCatalogRepository(dbFactory, logger);
            var workOrderRepository = new WorkOrderRepository(dbFactory, logger);
            var reportRepository = new ReportRepository(dbFactory, logger);

            var customerService = new CustomerService(customerRepository);
            var serviceCatalogService = new ServiceCatalogService(serviceRepository);
            var workOrderService = new WorkOrderService(workOrderRepository, customerRepository, serviceRepository);
            var reportService = new ReportService(reportRepository, customerRepository);

            Application.Run(new MainForm(
                customerService,
                serviceCatalogService,
                workOrderService,
                reportService,
                logger));
        }
    }
}
