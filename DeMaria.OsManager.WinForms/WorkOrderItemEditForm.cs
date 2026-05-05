using System;
using System.Linq;
using System.Windows.Forms;
using DeMaria.OsManager.Entities;
using DeMaria.OsManager.Infra;
using DeMaria.OsManager.Services;

namespace DeMaria.OsManager.WinForms
{
    public class WorkOrderItemEditForm : Form
    {
        private readonly ServiceCatalogItem[] _services;
        private readonly ComboBox _cmbServico = new ComboBox();
        private readonly NumericUpDown _numQuantidade = new NumericUpDown();
        private readonly NumericUpDown _numValorUnitario = new NumericUpDown();
        private readonly NumericUpDown _numPercentualImposto = new NumericUpDown();

        public WorkOrderItemEditForm(WorkOrderItem item, ServiceCatalogItem[] services)
        {
            Item = item;
            _services = services;
            Text = "Item da OS";
            Width = 420;
            Height = 240;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            _cmbServico.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbServico.DisplayMember = "Nome";
            _cmbServico.ValueMember = "Id";
            _cmbServico.SelectedIndexChanged += (s, e) => FillValuesFromService();

            _numQuantidade.DecimalPlaces = 2;
            _numQuantidade.ThousandsSeparator = true;
            _numQuantidade.Maximum = 9999;
            _numQuantidade.Minimum = 1;
            _numValorUnitario.DecimalPlaces = 2;
            _numValorUnitario.ThousandsSeparator = true;
            _numValorUnitario.Maximum = 999999;
            _numPercentualImposto.DecimalPlaces = 2;
            _numPercentualImposto.Maximum = 100;

            var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5, Padding = new Padding(12) };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            AddRow(table, 0, "Servico", _cmbServico);
            AddRow(table, 1, "Quantidade", _numQuantidade);
            AddRow(table, 2, "Valor unitario (R$)", _numValorUnitario);
            AddRow(table, 3, "% imposto", _numPercentualImposto);

            var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var btnSalvar = new Button { Text = "Salvar", Width = 90 };
            var btnCancelar = new Button { Text = "Cancelar", Width = 90 };
            btnSalvar.Click += (s, e) => SaveAndClose();
            btnCancelar.Click += (s, e) => DialogResult = DialogResult.Cancel;
            footer.Controls.Add(btnSalvar);
            footer.Controls.Add(btnCancelar);
            table.Controls.Add(footer, 0, 4);
            table.SetColumnSpan(footer, 2);

            Controls.Add(table);
            LoadItem();
        }

        public WorkOrderItem Item { get; private set; }

        private void LoadItem()
        {
            if (_services == null || _services.Length == 0)
            {
                throw new DomainValidationException("Cadastre ao menos um servico ativo antes de adicionar itens na ordem de servico.");
            }

            _cmbServico.Items.Clear();
            _cmbServico.Items.AddRange(_services);

            if (Item.ServicoId > 0)
            {
                var selectedIndex = Array.FindIndex(_services, s => s.Id == Item.ServicoId);
                _cmbServico.SelectedIndex = selectedIndex >= 0 ? selectedIndex : 0;
            }
            else if (_cmbServico.Items.Count > 0)
            {
                _cmbServico.SelectedIndex = 0;
            }

            _numQuantidade.Value = Item.Quantidade > 0 ? Item.Quantidade : 1;
            _numValorUnitario.Value = Item.ValorUnitario > 0 ? Item.ValorUnitario : _numValorUnitario.Value;
            _numPercentualImposto.Value = Item.PercentualImpostoAplicado;
            FillValuesFromService();
        }

        private void FillValuesFromService()
        {
            var service = _cmbServico.SelectedItem as ServiceCatalogItem;
            if (service == null)
            {
                return;
            }

            if (Item.ServicoId == 0)
            {
                _numValorUnitario.Value = service.ValorBase;
                _numPercentualImposto.Value = service.PercentualImposto;
            }
        }

        private void SaveAndClose()
        {
            var service = _cmbServico.SelectedItem as ServiceCatalogItem;
            if (service == null)
            {
                throw new DomainValidationException("Selecione um servico valido para o item.");
            }

            Item.ServicoId = service.Id;
            Item.ServicoNome = service.Nome;
            Item.Quantidade = _numQuantidade.Value;
            Item.ValorUnitario = _numValorUnitario.Value;
            Item.PercentualImpostoAplicado = _numPercentualImposto.Value;
            Item.ValorTotalItem = WorkOrderService.CalculateItemTotal(Item.Quantidade, Item.ValorUnitario, Item.PercentualImpostoAplicado);
            DialogResult = DialogResult.OK;
        }

        private static void AddRow(TableLayoutPanel table, int rowIndex, string label, Control control)
        {
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            table.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = System.Drawing.ContentAlignment.MiddleLeft }, 0, rowIndex);
            control.Dock = DockStyle.Fill;
            table.Controls.Add(control, 1, rowIndex);
        }
    }
}
