using System;
using System.Globalization;
using System.Windows.Forms;
using DeMaria.OsManager.Infra;

namespace DeMaria.OsManager.WinForms
{
    internal static class UiHelpers
    {
        public static readonly CultureInfo PtBrCulture = new CultureInfo("pt-BR");

        public static void RunWithErrorHandling(IWin32Window owner, Action action, FileLogger logger)
        {
            try
            {
                action();
            }
            catch (DomainValidationException ex)
            {
                MessageBox.Show(owner, ex.Message, "Validacao", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (ConcurrencyConflictException ex)
            {
                MessageBox.Show(owner, ex.Message, "Concorrencia", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (FriendlyDatabaseException ex)
            {
                MessageBox.Show(owner, ex.Message, "Banco de dados", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                logger.LogError("Erro nao tratado na UI.", ex);
                MessageBox.Show(owner, "Ocorreu um erro inesperado. Consulte o log tecnico.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public static DataGridView CreateReadOnlyGrid()
        {
            return new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoGenerateColumns = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };
        }

        public static DataGridViewCellStyle CreateCurrencyCellStyle()
        {
            return new DataGridViewCellStyle
            {
                Format = "C2",
                FormatProvider = PtBrCulture,
                Alignment = DataGridViewContentAlignment.MiddleRight
            };
        }
    }
}
