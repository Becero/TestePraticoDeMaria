using System;
using System.Windows.Forms;
using DeMaria.OsManager.Entities;

namespace DeMaria.OsManager.WinForms
{
    public class ServiceEditForm : Form
    {
        private readonly TextBox _txtNome = new TextBox();
        private readonly NumericUpDown _numValorBase = new NumericUpDown();
        private readonly NumericUpDown _numPercentualImposto = new NumericUpDown();
        private readonly CheckBox _chkAtivo = new CheckBox();

        public ServiceEditForm(ServiceCatalogItem service)
        {
            Service = service;
            Text = service.Id == 0 ? "Novo Servico" : "Editar Servico";
            Width = 420;
            Height = 240;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            _numValorBase.DecimalPlaces = 2;
            _numValorBase.Maximum = 999999;
            _numValorBase.ThousandsSeparator = true;
            _numPercentualImposto.DecimalPlaces = 2;
            _numPercentualImposto.Maximum = 100;
            _chkAtivo.Text = "Ativo";

            var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5, Padding = new Padding(12) };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            AddRow(table, 0, "Nome", _txtNome);
            AddRow(table, 1, "Valor base (R$)", _numValorBase);
            AddRow(table, 2, "% imposto", _numPercentualImposto);
            AddRow(table, 3, string.Empty, _chkAtivo);

            var panelButtons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var btnSalvar = new Button { Text = "Salvar", Width = 90 };
            var btnCancelar = new Button { Text = "Cancelar", Width = 90 };
            btnSalvar.Click += (s, e) => SaveAndClose();
            btnCancelar.Click += (s, e) => DialogResult = DialogResult.Cancel;
            panelButtons.Controls.Add(btnSalvar);
            panelButtons.Controls.Add(btnCancelar);
            table.Controls.Add(panelButtons, 0, 4);
            table.SetColumnSpan(panelButtons, 2);

            Controls.Add(table);
            LoadService();
        }

        public ServiceCatalogItem Service { get; private set; }

        private void LoadService()
        {
            _txtNome.Text = Service.Nome;
            _numValorBase.Value = Service.ValorBase > 0 ? Service.ValorBase : 1;
            _numPercentualImposto.Value = Service.PercentualImposto;
            _chkAtivo.Checked = Service.Ativo || Service.Id == 0;
        }

        private void SaveAndClose()
        {
            Service.Nome = _txtNome.Text;
            Service.ValorBase = _numValorBase.Value;
            Service.PercentualImposto = _numPercentualImposto.Value;
            Service.Ativo = _chkAtivo.Checked;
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
