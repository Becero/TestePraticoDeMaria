using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using DeMaria.OsManager.Entities;
using DeMaria.OsManager.Infra;
using DeMaria.OsManager.Services;
using Microsoft.Reporting.WinForms;

namespace DeMaria.OsManager.WinForms
{
    public class MainForm : Form
    {
        private const int DefaultPageSize = 20;

        private readonly CustomerService _customerService;
        private readonly ServiceCatalogService _serviceCatalogService;
        private readonly WorkOrderService _workOrderService;
        private readonly ReportService _reportService;
        private readonly FileLogger _logger;

        private readonly DataGridView _customerGrid = UiHelpers.CreateReadOnlyGrid();
        private readonly DataGridView _serviceGrid = UiHelpers.CreateReadOnlyGrid();
        private readonly DataGridView _workOrderGrid = UiHelpers.CreateReadOnlyGrid();
        private readonly TextBox _txtCustomerNameFilter = new TextBox();
        private readonly TextBox _txtCustomerDocumentFilter = new TextBox();
        private readonly ComboBox _cmbCustomerActive = new ComboBox();
        private readonly TextBox _txtServiceNameFilter = new TextBox();
        private readonly ComboBox _cmbServiceActive = new ComboBox();
        private readonly ComboBox _cmbWorkOrderCustomer = new ComboBox();
        private readonly ComboBox _cmbWorkOrderStatus = new ComboBox();
        private readonly DateTimePicker _dtWorkOrderStart = new DateTimePicker();
        private readonly DateTimePicker _dtWorkOrderEnd = new DateTimePicker();
        private readonly ReportViewer _reportViewer = new ReportViewer();
        private readonly ComboBox _cmbReportCustomer = new ComboBox();
        private readonly ComboBox _cmbReportStatus = new ComboBox();
        private readonly DateTimePicker _dtReportStart = new DateTimePicker();
        private readonly DateTimePicker _dtReportEnd = new DateTimePicker();
        private readonly BindingSource _customerBinding = new BindingSource();
        private readonly BindingSource _serviceBinding = new BindingSource();
        private readonly BindingSource _workOrderBinding = new BindingSource();
        private readonly Label _lblCustomerPaging = new Label();
        private readonly Label _lblServicePaging = new Label();
        private readonly Label _lblWorkOrderPaging = new Label();
        private int _customerPage = 1;
        private int _servicePage = 1;
        private int _workOrderPage = 1;
        private int _customerTotalRecords;
        private int _serviceTotalRecords;
        private int _workOrderTotalRecords;

        public MainForm(CustomerService customerService, ServiceCatalogService serviceCatalogService, WorkOrderService workOrderService, ReportService reportService, FileLogger logger)
        {
            _customerService = customerService;
            _serviceCatalogService = serviceCatalogService;
            _workOrderService = workOrderService;
            _reportService = reportService;
            _logger = logger;

            Text = "Gestao de Ordens de Servico";
            Width = 1320;
            Height = 760;
            StartPosition = FormStartPosition.CenterScreen;
            _dtWorkOrderStart.ShowCheckBox = true;
            _dtWorkOrderEnd.ShowCheckBox = true;
            _dtReportStart.ShowCheckBox = true;
            _dtReportEnd.ShowCheckBox = true;
            _dtWorkOrderStart.Value = DateTime.Today.AddMonths(-1);
            _dtWorkOrderEnd.Value = DateTime.Today;
            _dtReportStart.Value = DateTime.Today.AddMonths(-1);
            _dtReportEnd.Value = DateTime.Today;
            _dtWorkOrderStart.Checked = false;
            _dtWorkOrderEnd.Checked = false;
            _dtReportStart.Checked = false;
            _dtReportEnd.Checked = false;

            var tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.TabPages.Add(CreateCustomersTab());
            tabs.TabPages.Add(CreateServicesTab());
            tabs.TabPages.Add(CreateWorkOrdersTab());
            tabs.TabPages.Add(CreateReportsTab());
            Controls.Add(tabs);

            LoadLookups();
            LoadCustomers();
            LoadServices();
            LoadWorkOrders();
            LoadReport();
        }

        private TabPage CreateCustomersTab()
        {
            ConfigureCustomerGrid();
            var tab = new TabPage("Clientes");
            tab.Controls.Add(CreateGridSection(_customerGrid,
                CreatePager(_lblCustomerPaging, PreviousCustomerPage, NextCustomerPage),
                new GridAction("Novo", CreateCustomer),
                new GridAction("Editar", EditCustomer),
                new GridAction("Excluir", DeleteCustomer)));
            tab.Controls.Add(CreateCustomerFilterPanel());
            return tab;
        }

        private TabPage CreateServicesTab()
        {
            ConfigureServiceGrid();
            var tab = new TabPage("Servicos");
            tab.Controls.Add(CreateGridSection(_serviceGrid,
                CreatePager(_lblServicePaging, PreviousServicePage, NextServicePage),
                new GridAction("Novo", CreateService),
                new GridAction("Editar", EditService)));
            tab.Controls.Add(CreateServiceFilterPanel());
            return tab;
        }

        private TabPage CreateWorkOrdersTab()
        {
            ConfigureWorkOrderGrid();
            var tab = new TabPage("Ordens de Servico");
            tab.Controls.Add(CreateGridSection(_workOrderGrid,
                CreatePager(_lblWorkOrderPaging, PreviousWorkOrderPage, NextWorkOrderPage),
                new GridAction("Nova", CreateWorkOrder),
                new GridAction("Editar", EditWorkOrder),
                new GridAction("Atualizar", LoadWorkOrders)));
            tab.Controls.Add(CreateWorkOrderFilterPanel());
            return tab;
        }

        private TabPage CreateReportsTab()
        {
            var tab = new TabPage("Relatorios");
            var panelFilters = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(8) };
            _cmbReportCustomer.Width = 200;
            _cmbReportStatus.Width = 150;
            panelFilters.Controls.Add(new Label { Text = "Periodo", Width = 50, TextAlign = System.Drawing.ContentAlignment.MiddleLeft });
            panelFilters.Controls.Add(_dtReportStart);
            panelFilters.Controls.Add(_dtReportEnd);
            panelFilters.Controls.Add(new Label { Text = "Cliente", Width = 50, TextAlign = System.Drawing.ContentAlignment.MiddleLeft });
            panelFilters.Controls.Add(_cmbReportCustomer);
            panelFilters.Controls.Add(new Label { Text = "Status", Width = 50, TextAlign = System.Drawing.ContentAlignment.MiddleLeft });
            panelFilters.Controls.Add(_cmbReportStatus);
            var btnGenerate = new Button { Text = "Gerar" };
            btnGenerate.Click += (s, e) => UiHelpers.RunWithErrorHandling(this, LoadReport, _logger);
            panelFilters.Controls.Add(btnGenerate);

            _reportViewer.Dock = DockStyle.Fill;
            _reportViewer.ProcessingMode = ProcessingMode.Local;

            tab.Controls.Add(_reportViewer);
            tab.Controls.Add(panelFilters);
            return tab;
        }

        private Control CreateCustomerFilterPanel()
        {
            _cmbCustomerActive.Width = 100;
            _cmbCustomerActive.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbCustomerActive.Items.AddRange(new object[] { "Todos", "Ativos", "Inativos" });
            _cmbCustomerActive.SelectedIndex = 0;
            var panel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(8) };
            panel.Controls.Add(new Label { Text = "Nome", Width = 40, TextAlign = System.Drawing.ContentAlignment.MiddleLeft });
            panel.Controls.Add(_txtCustomerNameFilter);
            panel.Controls.Add(new Label { Text = "Documento", Width = 80, TextAlign = System.Drawing.ContentAlignment.MiddleLeft });
            panel.Controls.Add(_txtCustomerDocumentFilter);
            panel.Controls.Add(_cmbCustomerActive);
            var btnSearch = new Button { Text = "Pesquisar" };
            btnSearch.Click += (s, e) => UiHelpers.RunWithErrorHandling(this, () =>
            {
                _customerPage = 1;
                LoadCustomers();
            }, _logger);
            panel.Controls.Add(btnSearch);
            return panel;
        }

        private Control CreateServiceFilterPanel()
        {
            _cmbServiceActive.Width = 100;
            _cmbServiceActive.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbServiceActive.Items.AddRange(new object[] { "Todos", "Ativos", "Inativos" });
            _cmbServiceActive.SelectedIndex = 0;
            var panel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(8) };
            panel.Controls.Add(new Label { Text = "Nome", Width = 40, TextAlign = System.Drawing.ContentAlignment.MiddleLeft });
            panel.Controls.Add(_txtServiceNameFilter);
            panel.Controls.Add(_cmbServiceActive);
            var btnSearch = new Button { Text = "Pesquisar" };
            btnSearch.Click += (s, e) => UiHelpers.RunWithErrorHandling(this, () =>
            {
                _servicePage = 1;
                LoadServices();
            }, _logger);
            panel.Controls.Add(btnSearch);
            return panel;
        }

        private Control CreateWorkOrderFilterPanel()
        {
            _cmbWorkOrderCustomer.Width = 220;
            _cmbWorkOrderStatus.Width = 150;
            var panel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(8) };
            panel.Controls.Add(new Label { Text = "Periodo", Width = 50, TextAlign = System.Drawing.ContentAlignment.MiddleLeft });
            panel.Controls.Add(_dtWorkOrderStart);
            panel.Controls.Add(_dtWorkOrderEnd);
            panel.Controls.Add(new Label { Text = "Cliente", Width = 50, TextAlign = System.Drawing.ContentAlignment.MiddleLeft });
            panel.Controls.Add(_cmbWorkOrderCustomer);
            panel.Controls.Add(new Label { Text = "Status", Width = 50, TextAlign = System.Drawing.ContentAlignment.MiddleLeft });
            panel.Controls.Add(_cmbWorkOrderStatus);
            var btnSearch = new Button { Text = "Pesquisar" };
            btnSearch.Click += (s, e) => UiHelpers.RunWithErrorHandling(this, () =>
            {
                _workOrderPage = 1;
                LoadWorkOrders();
            }, _logger);
            panel.Controls.Add(btnSearch);
            return panel;
        }

        private static Control CreateGridSection(DataGridView grid, Control pager, params GridAction[] actions)
        {
            var panel = new Panel { Dock = DockStyle.Fill };
            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(8) };
            foreach (var action in actions)
            {
                var button = new Button { Text = action.Title, Width = 95 };
                button.Click += (s, e) => action.Handler();
                toolbar.Controls.Add(button);
            }

            panel.Controls.Add(grid);
            panel.Controls.Add(pager);
            panel.Controls.Add(toolbar);
            return panel;
        }

        private static Control CreatePager(Label label, Action previousAction, Action nextAction)
        {
            var panel = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 38, Padding = new Padding(8), FlowDirection = FlowDirection.LeftToRight };
            var btnPrevious = new Button { Text = "Anterior", Width = 90 };
            var btnNext = new Button { Text = "Proxima", Width = 90 };
            label.AutoSize = true;
            label.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            btnPrevious.Click += (s, e) => previousAction();
            btnNext.Click += (s, e) => nextAction();
            panel.Controls.Add(btnPrevious);
            panel.Controls.Add(btnNext);
            panel.Controls.Add(label);
            return panel;
        }

        private void LoadLookups()
        {
            var customers = _customerService.GetActiveCustomers().ToList();
            customers.Insert(0, new Customer { Id = 0, Nome = "Todos" });

            _cmbWorkOrderCustomer.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbWorkOrderCustomer.DisplayMember = "Nome";
            _cmbWorkOrderCustomer.ValueMember = "Id";
            _cmbWorkOrderCustomer.DataSource = customers.ToList();

            _cmbReportCustomer.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbReportCustomer.DisplayMember = "Nome";
            _cmbReportCustomer.ValueMember = "Id";
            _cmbReportCustomer.DataSource = customers.ToList();

            var statuses = new List<object> { "Todos" };
            statuses.AddRange(Enum.GetValues(typeof(WorkOrderStatus)).Cast<object>());
            _cmbWorkOrderStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbWorkOrderStatus.DataSource = statuses.ToList();

            _cmbReportStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbReportStatus.DataSource = statuses.ToList();
        }

        private void LoadCustomers()
        {
            var result = _customerService.Search(new CustomerFilter
            {
                Nome = _txtCustomerNameFilter.Text,
                Documento = _txtCustomerDocumentFilter.Text,
                Ativo = GetActiveFilter(_cmbCustomerActive),
                Page = _customerPage,
                PageSize = DefaultPageSize
            });
            _customerBinding.DataSource = result.Items;
            _customerTotalRecords = result.TotalRecords;
            NormalizePageAfterLoad(ref _customerPage, result.TotalRecords);
            UpdatePagingLabel(_lblCustomerPaging, _customerPage, result.TotalRecords, DefaultPageSize);
        }

        private void LoadServices()
        {
            var result = _serviceCatalogService.Search(new ServiceFilter
            {
                Nome = _txtServiceNameFilter.Text,
                Ativo = GetActiveFilter(_cmbServiceActive),
                Page = _servicePage,
                PageSize = DefaultPageSize
            });
            _serviceBinding.DataSource = result.Items;
            _serviceTotalRecords = result.TotalRecords;
            NormalizePageAfterLoad(ref _servicePage, result.TotalRecords);
            UpdatePagingLabel(_lblServicePaging, _servicePage, result.TotalRecords, DefaultPageSize);
        }

        private void LoadWorkOrders()
        {
            var result = _workOrderService.Search(new WorkOrderFilter
            {
                DataInicial = _dtWorkOrderStart.Checked ? (DateTime?)_dtWorkOrderStart.Value.Date : null,
                DataFinal = _dtWorkOrderEnd.Checked ? (DateTime?)_dtWorkOrderEnd.Value.Date : null,
                ClienteId = (int)_cmbWorkOrderCustomer.SelectedValue == 0 ? (int?)null : (int)_cmbWorkOrderCustomer.SelectedValue,
                Status = _cmbWorkOrderStatus.SelectedItem is WorkOrderStatus status ? status : (WorkOrderStatus?)null,
                Page = _workOrderPage,
                PageSize = DefaultPageSize
            });
            _workOrderBinding.DataSource = result.Items;
            _workOrderTotalRecords = result.TotalRecords;
            NormalizePageAfterLoad(ref _workOrderPage, result.TotalRecords);
            UpdatePagingLabel(_lblWorkOrderPaging, _workOrderPage, result.TotalRecords, DefaultPageSize);
        }

        private void LoadReport()
        {
            var rows = _reportService.GetRows(new ReportFilter
            {
                DataInicial = _dtReportStart.Checked ? (DateTime?)_dtReportStart.Value.Date : null,
                DataFinal = _dtReportEnd.Checked ? (DateTime?)_dtReportEnd.Value.Date : null,
                ClienteId = (int)_cmbReportCustomer.SelectedValue == 0 ? (int?)null : (int)_cmbReportCustomer.SelectedValue,
                Status = _cmbReportStatus.SelectedItem is WorkOrderStatus status ? status : (WorkOrderStatus?)null
            });
            var summary = _reportService.GetSummary(rows);

            _reportViewer.Reset();
            _reportViewer.LocalReport.ReportEmbeddedResource = "DeMaria.OsManager.WinForms.Reports.WorkOrdersByClient.rdlc";
            _reportViewer.LocalReport.DataSources.Clear();
            _reportViewer.LocalReport.DataSources.Add(new ReportDataSource("WorkOrderReportDataSet", rows));
            _reportViewer.LocalReport.SetParameters(new[]
            {
                new ReportParameter("TotalGeral", summary.TotalGeral.ToString("C2", UiHelpers.PtBrCulture)),
                new ReportParameter("TotalImpostos", summary.TotalImpostos.ToString("C2", UiHelpers.PtBrCulture)),
                new ReportParameter("QuantidadeOs", summary.QuantidadeOs.ToString()),
                new ReportParameter("FiltroPeriodo", BuildReportPeriodLabel())
            });
            _reportViewer.RefreshReport();
        }

        private string BuildReportPeriodLabel()
        {
            if (_dtReportStart.Checked && _dtReportEnd.Checked)
            {
                return string.Format("Periodo: {0} a {1}", _dtReportStart.Value.ToString("dd/MM/yyyy"), _dtReportEnd.Value.ToString("dd/MM/yyyy"));
            }

            if (_dtReportStart.Checked)
            {
                return string.Format("Periodo: a partir de {0}", _dtReportStart.Value.ToString("dd/MM/yyyy"));
            }

            if (_dtReportEnd.Checked)
            {
                return string.Format("Periodo: ate {0}", _dtReportEnd.Value.ToString("dd/MM/yyyy"));
            }

            return "Periodo: todos";
        }

        private void CreateCustomer()
        {
            UiHelpers.RunWithErrorHandling(this, () =>
            {
                using (var form = new CustomerEditForm(new Customer { Tipo = CustomerType.PessoaFisica, Ativo = true }))
                {
                    if (form.ShowDialog(this) == DialogResult.OK)
                    {
                        _customerService.Save(form.Customer);
                        LoadLookups();
                        LoadCustomers();
                    }
                }
            }, _logger);
        }

        private void EditCustomer()
        {
            var customer = _customerBinding.Current as Customer;
            if (customer == null)
            {
                return;
            }

            UiHelpers.RunWithErrorHandling(this, () =>
            {
                using (var form = new CustomerEditForm(_customerService.GetById(customer.Id)))
                {
                    if (form.ShowDialog(this) == DialogResult.OK)
                    {
                        _customerService.Save(form.Customer);
                        LoadLookups();
                        LoadCustomers();
                    }
                }
            }, _logger);
        }

        private void DeleteCustomer()
        {
            var customer = _customerBinding.Current as Customer;
            if (customer == null || MessageBox.Show(this, "Excluir cliente selecionado?", "Confirmacao", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            UiHelpers.RunWithErrorHandling(this, () =>
            {
                _customerService.Delete(customer.Id);
                LoadLookups();
                LoadCustomers();
            }, _logger);
        }

        private void CreateService()
        {
            UiHelpers.RunWithErrorHandling(this, () =>
            {
                using (var form = new ServiceEditForm(new ServiceCatalogItem { Ativo = true }))
                {
                    if (form.ShowDialog(this) == DialogResult.OK)
                    {
                        _serviceCatalogService.Save(form.Service);
                        LoadServices();
                    }
                }
            }, _logger);
        }

        private void EditService()
        {
            var service = _serviceBinding.Current as ServiceCatalogItem;
            if (service == null)
            {
                return;
            }

            UiHelpers.RunWithErrorHandling(this, () =>
            {
                using (var form = new ServiceEditForm(_serviceCatalogService.GetById(service.Id)))
                {
                    if (form.ShowDialog(this) == DialogResult.OK)
                    {
                        _serviceCatalogService.Save(form.Service);
                        LoadServices();
                    }
                }
            }, _logger);
        }

        private void CreateWorkOrder()
        {
            UiHelpers.RunWithErrorHandling(this, () =>
            {
                using (var form = new WorkOrderEditForm(
                    new WorkOrder { DataAbertura = DateTime.Today, Status = WorkOrderStatus.Aberta },
                    _workOrderService,
                    _customerService.GetActiveCustomers(),
                    _serviceCatalogService.GetActiveServices(),
                    Environment.UserName,
                    _logger))
                {
                    if (form.ShowDialog(this) == DialogResult.OK)
                    {
                        LoadWorkOrders();
                    }
                }
            }, _logger);
        }

        private void EditWorkOrder()
        {
            var workOrder = _workOrderBinding.Current as WorkOrder;
            if (workOrder == null)
            {
                return;
            }

            UiHelpers.RunWithErrorHandling(this, () =>
            {
                using (var form = new WorkOrderEditForm(
                    _workOrderService.GetById(workOrder.Id),
                    _workOrderService,
                    GetCustomersForWorkOrder(workOrder),
                    GetServicesForWorkOrder(workOrder.Id),
                    Environment.UserName,
                    _logger))
                {
                    if (form.ShowDialog(this) == DialogResult.OK)
                    {
                        LoadWorkOrders();
                    }
                }
            }, _logger);
        }

        private void ConfigureCustomerGrid()
        {
            _customerGrid.DataSource = _customerBinding;
            _customerGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Id", HeaderText = "Id", Width = 60 });
            _customerGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Nome", HeaderText = "Nome", Width = 260 });
            _customerGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Documento", HeaderText = "Documento", Width = 160 });
            _customerGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Tipo", HeaderText = "Tipo", Width = 120 });
            _customerGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Email", HeaderText = "E-mail", Width = 220 });
            _customerGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Telefone", HeaderText = "Telefone", Width = 140 });
            _customerGrid.Columns.Add(new DataGridViewCheckBoxColumn { DataPropertyName = "Ativo", HeaderText = "Ativo", Width = 60 });
            _customerGrid.CellFormatting += CustomerGrid_CellFormatting;
        }

        private void CustomerGrid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            var grid = sender as DataGridView;
            if (grid == null || e.RowIndex < 0)
            {
                return;
            }

            var customer = grid.Rows[e.RowIndex].DataBoundItem as Customer;
            if (customer == null)
            {
                return;
            }

            var columnName = grid.Columns[e.ColumnIndex].DataPropertyName;
            if (columnName == "Documento")
            {
                e.Value = FormatDocument(customer.Documento, customer.Tipo);
                e.FormattingApplied = true;
            }
            else if (columnName == "Telefone")
            {
                e.Value = FormatPhone(customer.Telefone);
                e.FormattingApplied = true;
            }
        }

        private static string FormatDocument(string document, CustomerType type)
        {
            var digits = OnlyDigits(document);
            if (type == CustomerType.PessoaJuridica && digits.Length == 14)
            {
                return string.Format("{0}.{1}.{2}/{3}-{4}",
                    digits.Substring(0, 2),
                    digits.Substring(2, 3),
                    digits.Substring(5, 3),
                    digits.Substring(8, 4),
                    digits.Substring(12, 2));
            }

            if (digits.Length == 11)
            {
                return string.Format("{0}.{1}.{2}-{3}",
                    digits.Substring(0, 3),
                    digits.Substring(3, 3),
                    digits.Substring(6, 3),
                    digits.Substring(9, 2));
            }

            return document;
        }

        private static string FormatPhone(string phone)
        {
            var digits = OnlyDigits(phone);
            if (digits.Length == 11)
            {
                return string.Format("({0}) {1}-{2}",
                    digits.Substring(0, 2),
                    digits.Substring(2, 5),
                    digits.Substring(7, 4));
            }

            if (digits.Length == 10)
            {
                return string.Format("({0}) {1}-{2}",
                    digits.Substring(0, 2),
                    digits.Substring(2, 4),
                    digits.Substring(6, 4));
            }

            return phone;
        }

        private static string OnlyDigits(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : new string(value.Where(char.IsDigit).ToArray());
        }

        private void ConfigureServiceGrid()
        {
            _serviceGrid.DataSource = _serviceBinding;
            _serviceGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Id", HeaderText = "Id", Width = 60 });
            _serviceGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Nome", HeaderText = "Nome", Width = 260 });
            _serviceGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ValorBase", HeaderText = "Valor Base", Width = 120, DefaultCellStyle = UiHelpers.CreateCurrencyCellStyle() });
            _serviceGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "PercentualImposto", HeaderText = "% Imposto", Width = 120 });
            _serviceGrid.Columns.Add(new DataGridViewCheckBoxColumn { DataPropertyName = "Ativo", HeaderText = "Ativo", Width = 60 });
        }

        private void ConfigureWorkOrderGrid()
        {
            _workOrderGrid.DataSource = _workOrderBinding;
            _workOrderGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Id", HeaderText = "Id", Width = 60 });
            _workOrderGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ClienteNome", HeaderText = "Cliente", Width = 260 });
            _workOrderGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "DataAbertura", HeaderText = "Abertura", Width = 120, DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy" } });
            _workOrderGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "DataConclusao", HeaderText = "Conclusao", Width = 120, DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy" } });
            _workOrderGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Status", HeaderText = "Status", Width = 120 });
            _workOrderGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ValorTotal", HeaderText = "Valor Total", Width = 120, DefaultCellStyle = UiHelpers.CreateCurrencyCellStyle() });
            _workOrderGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Versao", HeaderText = "Versao", Width = 70 });
        }

        private static bool? GetActiveFilter(ComboBox comboBox)
        {
            switch (comboBox.SelectedIndex)
            {
                case 1:
                    return true;
                case 2:
                    return false;
                default:
                    return null;
            }
        }

        private static void UpdatePagingLabel(Label label, int page, int totalRecords, int pageSize)
        {
            var totalPages = Math.Max((int)Math.Ceiling(totalRecords / (double)pageSize), 1);
            label.Text = string.Format("Pagina {0} de {1} | {2} registro(s)", page, totalPages, totalRecords);
        }

        private static void NormalizePageAfterLoad(ref int page, int totalRecords)
        {
            var totalPages = Math.Max((int)Math.Ceiling(totalRecords / (double)DefaultPageSize), 1);
            if (page > totalPages)
            {
                page = totalPages;
            }
        }

        private Customer[] GetCustomersForWorkOrder(WorkOrder workOrder)
        {
            var customers = _customerService.GetActiveCustomers().ToList();
            if (customers.All(c => c.Id != workOrder.ClienteId))
            {
                var currentCustomer = _customerService.GetById(workOrder.ClienteId);
                if (currentCustomer != null)
                {
                    customers.Add(currentCustomer);
                }
            }

            return customers.OrderBy(c => c.Nome).ToArray();
        }

        private ServiceCatalogItem[] GetServicesForWorkOrder(int workOrderId)
        {
            var services = _serviceCatalogService.GetActiveServices().ToList();
            var workOrder = _workOrderService.GetById(workOrderId);
            foreach (var item in workOrder.Itens)
            {
                if (services.All(s => s.Id != item.ServicoId))
                {
                    var currentService = _serviceCatalogService.GetById(item.ServicoId);
                    if (currentService != null)
                    {
                        services.Add(currentService);
                    }
                }
            }

            return services.OrderBy(s => s.Nome).ToArray();
        }

        private void PreviousCustomerPage()
        {
            UiHelpers.RunWithErrorHandling(this, () =>
            {
                if (_customerPage > 1)
                {
                    _customerPage--;
                    LoadCustomers();
                }
            }, _logger);
        }

        private void NextCustomerPage()
        {
            UiHelpers.RunWithErrorHandling(this, () =>
            {
                if (_customerPage < Math.Max((int)Math.Ceiling(_customerTotalRecords / (double)DefaultPageSize), 1))
                {
                    _customerPage++;
                    LoadCustomers();
                }
            }, _logger);
        }

        private void PreviousServicePage()
        {
            UiHelpers.RunWithErrorHandling(this, () =>
            {
                if (_servicePage > 1)
                {
                    _servicePage--;
                    LoadServices();
                }
            }, _logger);
        }

        private void NextServicePage()
        {
            UiHelpers.RunWithErrorHandling(this, () =>
            {
                if (_servicePage < Math.Max((int)Math.Ceiling(_serviceTotalRecords / (double)DefaultPageSize), 1))
                {
                    _servicePage++;
                    LoadServices();
                }
            }, _logger);
        }

        private void PreviousWorkOrderPage()
        {
            UiHelpers.RunWithErrorHandling(this, () =>
            {
                if (_workOrderPage > 1)
                {
                    _workOrderPage--;
                    LoadWorkOrders();
                }
            }, _logger);
        }

        private void NextWorkOrderPage()
        {
            UiHelpers.RunWithErrorHandling(this, () =>
            {
                if (_workOrderPage < Math.Max((int)Math.Ceiling(_workOrderTotalRecords / (double)DefaultPageSize), 1))
                {
                    _workOrderPage++;
                    LoadWorkOrders();
                }
            }, _logger);
        }

        private sealed class GridAction
        {
            public GridAction(string title, Action handler)
            {
                Title = title;
                Handler = handler;
            }

            public string Title { get; private set; }

            public Action Handler { get; private set; }
        }
    }
}
