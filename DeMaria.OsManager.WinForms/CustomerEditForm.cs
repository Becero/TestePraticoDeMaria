using System;
using System.Windows.Forms;
using DeMaria.OsManager.Entities;

namespace DeMaria.OsManager.WinForms
{
    public class CustomerEditForm : Form
    {
        private readonly TextBox _txtNome = new TextBox();
        private readonly MaskedTextBox _txtDocumento = new MaskedTextBox();
        private readonly ComboBox _cmbTipo = new ComboBox();
        private readonly TextBox _txtEmail = new TextBox();
        private readonly MaskedTextBox _txtTelefone = new MaskedTextBox();
        private readonly CheckBox _chkAtivo = new CheckBox();

        public CustomerEditForm(Customer customer)
        {
            Customer = customer;
            Text = customer.Id == 0 ? "Novo Cliente" : "Editar Cliente";
            Width = 420;
            Height = 300;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 7, Padding = new Padding(12) };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            _cmbTipo.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbTipo.DataSource = Enum.GetValues(typeof(CustomerType));
            _cmbTipo.SelectedIndexChanged += (s, e) => ApplyDocumentMask();
            _txtDocumento.TextMaskFormat = MaskFormat.ExcludePromptAndLiterals;
            _txtTelefone.Mask = "(00) 00000-0000";
            _txtTelefone.TextMaskFormat = MaskFormat.ExcludePromptAndLiterals;
            _chkAtivo.Text = "Ativo";

            AddRow(table, 0, "Nome", _txtNome);
            AddRow(table, 1, "Documento", _txtDocumento);
            AddRow(table, 2, "Tipo", _cmbTipo);
            AddRow(table, 3, "E-mail", _txtEmail);
            AddRow(table, 4, "Telefone", _txtTelefone);
            AddRow(table, 5, string.Empty, _chkAtivo);

            var panelButtons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var btnSalvar = new Button { Text = "Salvar", Width = 90 };
            var btnCancelar = new Button { Text = "Cancelar", Width = 90 };
            btnSalvar.Click += (s, e) => SaveAndClose();
            btnCancelar.Click += (s, e) => DialogResult = DialogResult.Cancel;
            panelButtons.Controls.Add(btnSalvar);
            panelButtons.Controls.Add(btnCancelar);
            table.Controls.Add(panelButtons, 0, 6);
            table.SetColumnSpan(panelButtons, 2);

            Controls.Add(table);
            LoadCustomer();
        }

        public Customer Customer { get; private set; }

        private void LoadCustomer()
        {
            _txtNome.Text = Customer.Nome;
            _cmbTipo.SelectedItem = Customer.Tipo;
            ApplyDocumentMask();
            _txtDocumento.Text = Customer.Documento;
            _txtEmail.Text = Customer.Email;
            _txtTelefone.Text = Customer.Telefone;
            _chkAtivo.Checked = Customer.Ativo || Customer.Id == 0;
        }

        private void SaveAndClose()
        {
            Customer.Nome = _txtNome.Text;
            Customer.Documento = _txtDocumento.Text;
            Customer.Tipo = (CustomerType)_cmbTipo.SelectedItem;
            Customer.Email = _txtEmail.Text;
            Customer.Telefone = _txtTelefone.Text;
            Customer.Ativo = _chkAtivo.Checked;
            DialogResult = DialogResult.OK;
        }

        private void ApplyDocumentMask()
        {
            var selectedType = _cmbTipo.SelectedItem is CustomerType customerType ? customerType : CustomerType.PessoaFisica;
            var rawValue = _txtDocumento.Text;
            _txtDocumento.Mask = selectedType == CustomerType.PessoaJuridica ? "00,000,000/0000-00" : "000,000,000-00";
            _txtDocumento.Text = rawValue;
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
