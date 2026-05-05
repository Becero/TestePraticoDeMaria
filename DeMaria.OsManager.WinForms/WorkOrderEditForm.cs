using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;
using DeMaria.OsManager.Entities;
using DeMaria.OsManager.Infra;
using DeMaria.OsManager.Services;

namespace DeMaria.OsManager.WinForms
{
    public class WorkOrderEditForm : Form
    {
        private readonly WorkOrderService _workOrderService;
        private readonly Customer[] _customers;
        private readonly ServiceCatalogItem[] _services;
        private readonly string _usuario;
        private readonly FileLogger _logger;
        private readonly ComboBox _cmbCliente = new ComboBox();
        private readonly ComboBox _cmbStatus = new ComboBox();
        private readonly DateTimePicker _dtAbertura = new DateTimePicker();
        private readonly DateTimePicker _dtConclusao = new DateTimePicker();
        private readonly TextBox _txtObservacao = new TextBox();
        private readonly BindingList<WorkOrderItem> _itemsBinding;
        private readonly DataGridView _grid = UiHelpers.CreateReadOnlyGrid();
        private readonly Label _lblTotal = new Label();

        public WorkOrderEditForm(WorkOrder workOrder, WorkOrderService workOrderService, Customer[] customers, ServiceCatalogItem[] services, string usuario, FileLogger logger)
        {
            WorkOrder = workOrder;
            _workOrderService = workOrderService;
            _customers = customers;
            _services = services;
            _usuario = usuario;
            _logger = logger;
            _itemsBinding = new BindingList<WorkOrderItem>(workOrder.Itens.ToList());

            Text = workOrder.Id == 0 ? "Nova Ordem de Servico" : "Editar Ordem de Servico";
            Width = 920;
            Height = 620;
            StartPosition = FormStartPosition.CenterParent;

            _cmbCliente.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbCliente.DisplayMember = "Nome";
            _cmbCliente.ValueMember = "Id";
            _cmbCliente.DataSource = _customers;

            _cmbStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbStatus.DataSource = Enum.GetValues(typeof(WorkOrderStatus));

            _dtConclusao.Format = DateTimePickerFormat.Custom;
            _dtConclusao.CustomFormat = "dd/MM/yyyy HH:mm";
            _dtConclusao.ShowCheckBox = true;

            _txtObservacao.Multiline = true;
            _txtObservacao.Height = 70;

            ConfigureGrid();

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 5, Padding = new Padding(12) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

            AddField(layout, 0, 0, "Cliente", _cmbCliente);
            AddField(layout, 0, 2, "Status", _cmbStatus);
            AddField(layout, 1, 0, "Abertura", _dtAbertura);
            AddField(layout, 1, 2, "Conclusao", _dtConclusao);
            AddField(layout, 2, 0, "Observacao", _txtObservacao, 4);

            var itemPanel = new Panel { Dock = DockStyle.Fill };
            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36 };
            var btnAdd = new Button { Text = "Adicionar item" };
            var btnRemove = new Button { Text = "Remover item" };
            btnAdd.Click += (s, e) => AddItem();
            btnRemove.Click += (s, e) => RemoveSelectedItem();
            toolbar.Controls.Add(btnAdd);
            toolbar.Controls.Add(btnRemove);
            itemPanel.Controls.Add(_grid);
            itemPanel.Controls.Add(toolbar);
            layout.Controls.Add(itemPanel, 0, 3);
            layout.SetColumnSpan(itemPanel, 4);

            var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var btnSalvar = new Button { Text = "Salvar", Width = 100 };
            var btnCancelar = new Button { Text = "Cancelar", Width = 100 };
            btnSalvar.Click += (s, e) => UiHelpers.RunWithErrorHandling(this, Save, _logger);
            btnCancelar.Click += (s, e) => DialogResult = DialogResult.Cancel;
            _lblTotal.AutoSize = true;
            _lblTotal.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            footer.Controls.Add(btnSalvar);
            footer.Controls.Add(btnCancelar);
            footer.Controls.Add(_lblTotal);
            layout.Controls.Add(footer, 0, 4);
            layout.SetColumnSpan(footer, 4);

            Controls.Add(layout);
            LoadWorkOrder();
            UpdateTotal();
        }

        public WorkOrder WorkOrder { get; private set; }

        private void ConfigureGrid()
        {
            _grid.DataSource = _itemsBinding;
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ServicoNome", HeaderText = "Servico", Width = 220 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Quantidade", HeaderText = "Qtd.", Width = 70 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ValorUnitario", HeaderText = "Vlr Unit.", Width = 110, DefaultCellStyle = UiHelpers.CreateCurrencyCellStyle() });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "PercentualImpostoAplicado", HeaderText = "% Imposto", Width = 90 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ValorTotalItem", HeaderText = "Total", Width = 110, DefaultCellStyle = UiHelpers.CreateCurrencyCellStyle() });
            _grid.DoubleClick += (s, e) => EditSelectedItem();
        }

        private void LoadWorkOrder()
        {
            if (WorkOrder.ClienteId > 0)
            {
                _cmbCliente.SelectedValue = WorkOrder.ClienteId;
            }

            _cmbStatus.SelectedItem = WorkOrder.Status == 0 ? WorkOrderStatus.Aberta : WorkOrder.Status;
            _dtAbertura.Value = WorkOrder.DataAbertura == DateTime.MinValue ? DateTime.Today : WorkOrder.DataAbertura;
            _dtConclusao.Checked = WorkOrder.DataConclusao.HasValue;
            _dtConclusao.Value = WorkOrder.DataConclusao ?? DateTime.Now;
            _txtObservacao.Text = WorkOrder.Observacao;
        }

        private void AddItem()
        {
            using (var form = new WorkOrderItemEditForm(new WorkOrderItem(), _services))
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    _itemsBinding.Add(form.Item);
                    UpdateTotal();
                }
            }
        }

        private void EditSelectedItem()
        {
            var item = GetSelectedItem();
            if (item == null)
            {
                return;
            }

            var clone = new WorkOrderItem
            {
                Id = item.Id,
                OrdemServicoId = item.OrdemServicoId,
                ServicoId = item.ServicoId,
                ServicoNome = item.ServicoNome,
                Quantidade = item.Quantidade,
                ValorUnitario = item.ValorUnitario,
                PercentualImpostoAplicado = item.PercentualImpostoAplicado,
                ValorTotalItem = item.ValorTotalItem
            };

            using (var form = new WorkOrderItemEditForm(clone, _services))
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    var index = _itemsBinding.IndexOf(item);
                    _itemsBinding[index] = form.Item;
                    _grid.Refresh();
                    UpdateTotal();
                }
            }
        }

        private void RemoveSelectedItem()
        {
            var item = GetSelectedItem();
            if (item == null)
            {
                return;
            }

            _itemsBinding.Remove(item);
            UpdateTotal();
        }

        private WorkOrderItem GetSelectedItem()
        {
            return _grid.CurrentRow == null ? null : _grid.CurrentRow.DataBoundItem as WorkOrderItem;
        }

        private void Save()
        {
            WorkOrder.ClienteId = (int)_cmbCliente.SelectedValue;
            WorkOrder.Status = (WorkOrderStatus)_cmbStatus.SelectedItem;
            WorkOrder.DataAbertura = _dtAbertura.Value;
            WorkOrder.DataConclusao = _dtConclusao.Checked ? (DateTime?)_dtConclusao.Value : null;
            WorkOrder.Observacao = _txtObservacao.Text;
            WorkOrder.Itens = new List<WorkOrderItem>(_itemsBinding);

            var id = _workOrderService.Save(WorkOrder, _usuario);
            WorkOrder = _workOrderService.GetById(id);
            DialogResult = DialogResult.OK;
        }

        private void UpdateTotal()
        {
            var total = _itemsBinding.Sum(i => WorkOrderService.CalculateItemTotal(i.Quantidade, i.ValorUnitario, i.PercentualImpostoAplicado));
            _lblTotal.Text = "Total estimado: " + total.ToString("C2", UiHelpers.PtBrCulture);
        }

        private static void AddField(TableLayoutPanel layout, int row, int column, string labelText, Control control, int columnSpan = 2)
        {
            layout.Controls.Add(new Label { Text = labelText, Dock = DockStyle.Fill, TextAlign = System.Drawing.ContentAlignment.MiddleLeft }, column, row);
            control.Dock = DockStyle.Fill;
            layout.Controls.Add(control, column + 1, row);
            layout.SetColumnSpan(control, columnSpan - 1);
        }
    }
}
