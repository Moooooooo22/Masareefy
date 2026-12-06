using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;
using Masareefy.Multithreading;
using Masareefy.Networking;
using Microsoft.Data.SqlClient;
using Masareefy.Controls;
using Masareefy.Forms;
using Masareefy.Helpers;
using Masareefy.Models;

namespace Masareefy.Views
{
    /// <summary>عرض المصروفات والبحث والتصفية وعمليات الإضافة والتعديل والحذف.</summary>
    public class ExpensesView : BaseView
    {
        private readonly DataGridView _grid = new DataGridView();
        private readonly TextBox _search = new TextBox();
        private readonly ComboBox _cat = new ComboBox();
        private readonly DateTimePicker _from = new DateTimePicker();
        private readonly DateTimePicker _to = new DateTimePicker();
        private readonly Label _summary;
        private List<Expense> _filtered = new List<Expense>();
        private bool _loading;
        private CancellationTokenSource _exportCts;
        private Task _exportTask;
        private readonly ProgressBar _progress = new ProgressBar { Width = 135, Height = 28 };
        private readonly Button _cancelExport = new Button { AutoSize = true, Enabled = false };
        private readonly Label _exportStatus = new Label { AutoSize = true };
        private static string T(string ar, string en) => UiText.IsArabic ? ar : en;
        private readonly System.Collections.Generic.Dictionary<string, Color> _categoryColors = new System.Collections.Generic.Dictionary<string, Color>();

        public ExpensesView()
        {
            var add = new RoundedButton { Text = UiText.T("إضافة مصروف جديد"), Size = new Size(210, 44), Location = new Point(0, 8) };
            add.Click += (s, e) => AddExpense();
            var addWrap = new Panel { Width = 210, BackColor = Color.Transparent };
            addWrap.Controls.Add(add);
            var header = Theme.Header(UiText.T("المصاريف"), addWrap);

            var body = new Panel { Padding = new Padding(28, 4, 28, 24), BackColor = Color.Transparent };
            var card = new RoundedPanel { Padding = new Padding(16) };
            body.Controls.Add(card); card.Dock = DockStyle.Fill;

            var filters = new Panel { Height = 112, BackColor = Color.Transparent };
            var flow = new FlowLayoutPanel { FlowDirection = UiText.IsArabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight, WrapContents = true, AutoScroll = true, BackColor = Color.Transparent };
            _search.PlaceholderText = UiText.T("بحث في الوصف...");
            _search.RightToLeft = UiText.Direction;
            _search.Font = Theme.F(11); _search.Width = 280; _search.Margin = new Padding(6, 12, 6, 0);
            _cat.DropDownStyle = ComboBoxStyle.DropDownList;
            _cat.RightToLeft = UiText.Direction; _cat.Font = Theme.F(11); _cat.Width = 170; _cat.Margin = new Padding(6, 12, 6, 0);
            _cat.Items.Add(UiText.T("كل التصنيفات"));
            foreach (var c in DatabaseService.GetCategories()) _cat.Items.Add(c.Name);
            _cat.SelectedIndex = 0;
            foreach (var dtp in new[] { _from, _to })
            {
                dtp.Format = DateTimePickerFormat.Custom; dtp.CustomFormat = "dd/MM/yyyy";
                dtp.Font = Theme.F(11); dtp.Width = 140; dtp.Margin = new Padding(6, 12, 6, 0);
            }
            _from.Value = new DateTime(DateTime.Today.Year, 1, 1);
            _to.Value = new DateTime(DateTime.Today.Year, 12, 31);
            var lblFrom = Theme.Lbl(UiText.T("من"), 10, false, Theme.Muted, Align.Center); lblFrom.Size = new Size(50, 36); lblFrom.Margin = new Padding(6, 10, 0, 0);
            var lblTo = Theme.Lbl(UiText.T("إلى"), 10, false, Theme.Muted, Align.Center); lblTo.Size = new Size(50, 36); lblTo.Margin = new Padding(6, 10, 0, 0);
            flow.Controls.Add(_search); flow.Controls.Add(_cat);
            foreach (var pair in new[] { new Control[] { lblFrom, _from }, new Control[] { lblTo, _to } })
            {
                var group = new FlowLayoutPanel { Width = 220, Height = 50, WrapContents = false, RightToLeft = RightToLeft.No, FlowDirection = UiText.IsArabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight, BackColor = Color.Transparent, Margin = Padding.Empty };
                group.Controls.AddRange(pair); flow.Controls.Add(group);
            }
            filters.Controls.Add(flow); flow.Dock = DockStyle.Fill;

            var footer = new FlowLayoutPanel { Height = 88, BackColor = Color.Transparent, AutoScroll = true,
                FlowDirection = UiText.IsArabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight, Padding = new Padding(0, 10, 0, 0) };
            var export = new RoundedButton { Text = UiText.T("تصدير إلى CSV"), Width = 170 };
            _cancelExport.Text = T("إلغاء التصدير", "Cancel export");
            _cancelExport.Click += (s, e) => _exportCts?.Cancel();
            export.Click += async (s, e) =>
            {
                if (_exportCts != null) return;
                using var dialog = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "Masareefy-Expenses.csv" };
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
                // Copy on the UI thread: CRUD/filter changes cannot race with the worker.
                var snapshot = _filtered.Select(x => new Expense { Id = x.Id, Date = x.Date, CategoryName = x.CategoryName,
                    Description = x.Description, Amount = x.Amount, Notes = x.Notes }).ToArray();
                _exportCts = new CancellationTokenSource();
                var cts = _exportCts;
                export.Enabled = false; _cancelExport.Enabled = true; _progress.Value = 0;
                _exportStatus.Text = T("جارٍ التصدير...", "Exporting...");
                // Progress<T> captures the WinForms UI synchronization context.
                var progress = new Progress<int>(value =>
                {
                    if (IsDisposed || cts != _exportCts) return;
                    _progress.Value = value; _exportStatus.Text = value + "%";
                });
                try
                {
                    _exportTask = CsvExportService.ExportAsync(snapshot, dialog.FileName, progress, cts.Token);
                    await _exportTask;
                    if (!IsDisposed) _exportStatus.Text = T("اكتمل التصدير", "Export completed");
                }
                catch (OperationCanceledException) { if (!IsDisposed) _exportStatus.Text = T("أُلغي التصدير", "Export cancelled"); }
                catch (Exception ex)
                {
                    ErrorLog.Write("CSV export", ex);
                    if (!IsDisposed) { _exportStatus.Text = T("تعذر التصدير", "Export failed"); MessageBox.Show(ex.Message); }
                }
                finally
                {
                    _exportCts = null; cts.Dispose();
                    if (!IsDisposed) { export.Enabled = true; _cancelExport.Enabled = false; }
                }
            };
            _summary = Theme.Lbl("", 10, false, Theme.Muted, Align.End);
            _summary.AutoSize = true;
            footer.Controls.AddRange(new Control[] { export, _cancelExport, _progress, _exportStatus, _summary });

            BuildGrid();

            card.Controls.Add(_grid); _grid.Dock = DockStyle.Fill;
            card.Controls.Add(footer); footer.Dock = DockStyle.Bottom;
            card.Controls.Add(filters); filters.Dock = DockStyle.Top;

            Theme.DockStack(this, body, header);

            _search.TextChanged += (s, e) => LoadData();
            _cat.SelectedIndexChanged += (s, e) => LoadData();
            _from.ValueChanged += (s, e) => LoadData();
            _to.ValueChanged += (s, e) => LoadData();
            LoadData();
        }

        private void BuildGrid()
        {
            Theme.StyleGrid(_grid);
            AddCol("actions", UiText.T("إجراءات"), 14);
            AddCol("amount", UiText.T("المبلغ (EGP)"), 14);
            AddCol("category", UiText.T("التصنيف"), 20);
            AddCol("desc", UiText.T("الوصف"), 30);
            AddCol("date", UiText.T("التاريخ"), 14);
            AddCol("id", "#", 6);
            _grid.CellPainting += Grid_CellPainting;
            _grid.CellMouseClick += Grid_CellMouseClick;
            _grid.CellMouseMove += Grid_CellMouseMove;
            _grid.CellMouseLeave += (s, e) => _grid.Cursor = Cursors.Default;
        }

        private void AddCol(string name, string header, float weight)
        {
            var c = new DataGridViewTextBoxColumn { Name = name, HeaderText = header, FillWeight = weight, SortMode = DataGridViewColumnSortMode.NotSortable };
            c.MinimumWidth = name == "id" ? 40 : name == "desc" ? 140 : name == "date" ? 110 : 100;
            _grid.Columns.Add(c); c.DisplayIndex = 0;
        }

        private void Grid_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            string col = _grid.Columns[e.ColumnIndex].Name;
            if (col == "actions") { ActionCell.Paint(e); return; }
            if (col == "category")
            {
                e.Paint(e.ClipBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.ContentForeground);
                string name = Convert.ToString(e.Value);
                var b = e.CellBounds;
                int dotSize = 12;
                int gap = 8;
                int maxTextWidth = Math.Max(0, b.Width - dotSize - gap - 12);
                int textWidth = Math.Min(maxTextWidth, TextRenderer.MeasureText(name, e.CellStyle.Font, new Size(maxTextWidth, b.Height),
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width);
                int groupWidth = textWidth + gap + dotSize;
                int groupX = b.X + (b.Width - groupWidth) / 2;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var br = new SolidBrush(_categoryColors.TryGetValue(name, out var categoryColor) ? categoryColor : Theme.Gray))
                    e.Graphics.FillEllipse(br, groupX + textWidth + gap, b.Y + (b.Height - dotSize) / 2, dotSize, dotSize);
                TextRenderer.DrawText(e.Graphics, name, e.CellStyle.Font, new Rectangle(groupX, b.Y, textWidth, b.Height), Theme.Ink,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.RightToLeft | TextFormatFlags.NoPadding);
                e.Handled = true;
            }
        }

        private string HitAction(DataGridViewCellMouseEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || _grid.Columns[e.ColumnIndex].Name != "actions") return null;
            var cell = _grid.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, false);
            return ActionCell.HitTest(cell, new Point(cell.X + e.X, cell.Y + e.Y));
        }

        private void Grid_CellMouseMove(object sender, DataGridViewCellMouseEventArgs e)
        {
            _grid.Cursor = HitAction(e) != null ? Cursors.Hand : Cursors.Default;
        }

        private void Grid_CellMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            string action = HitAction(e);
            if (action == null) return;
            var expense = _grid.Rows[e.RowIndex].Tag as Expense;
            if (expense == null) return;
            if (action == "edit") EditExpense(expense); else DeleteExpense(expense);
        }

        private void LoadData()
        {
            if (_loading) return;
            if (_from.Value.Date > _to.Value.Date)
            {
                _filtered = new List<Expense>(); _grid.Rows.Clear();
                _summary.Text = T("تاريخ البداية يجب ألا يتجاوز تاريخ النهاية.", "Start date must not be after end date.");
                return;
            }
            _loading = true;

            try
            {
                _categoryColors.Clear();
                foreach (var category in DatabaseService.GetCategories()) _categoryColors[category.Name] = category.ColorValue;
                _filtered = DatabaseService.GetExpenses(_from.Value, _to.Value,
                    _cat.SelectedIndex <= 0 ? string.Empty : (string)_cat.SelectedItem, _search.Text.Trim());
            }
            catch (Exception exception) when (exception is SqlException || exception is InvalidOperationException || exception is ArgumentException)
            { ErrorLog.Write("ExpensesView", exception);
                MessageBox.Show(UiText.T("خطأ في قراءة المصاريف من قاعدة البيانات:\n") + exception.Message, "Masareefy", MessageBoxButtons.OK, MessageBoxIcon.Error);
                _filtered = new List<Expense>();
            }

            _grid.Rows.Clear();
            foreach (var x in _filtered)
            {
                int i = _grid.Rows.Add("", x.Amount.ToString("N2"), x.CategoryName, x.Description, x.Date.ToString("dd/MM/yyyy"), x.Id);
                _grid.Rows[i].Tag = x;
            }

            _summary.Text = UiText.T("عدد النتائج: ") + _filtered.Count + " | " + T("الإجمالي: ", "Total: ") + _filtered.Sum(x => x.Amount).ToString("N2") + " EGP";
            _loading = false;
        }

        public void RefreshData()
        {
            var selected = _cat.SelectedItem as string;
            _loading = true;
            _cat.Items.Clear();
            _cat.Items.Add(UiText.T("كل التصنيفات"));
            foreach (var category in DatabaseService.GetCategories()) _cat.Items.Add(category.Name);
            _cat.SelectedItem = selected;
            if (_cat.SelectedIndex < 0) _cat.SelectedIndex = 0;
            _loading = false;
            LoadData();
        }

        private async void AddExpense()
        {
            using (var dlg = new ExpenseDialog())
            {
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
                var r = dlg.Result;
                try { DatabaseService.AddExpense(r); LoadData(); await AppNetwork.NotifyExpenseAddedAsync(Session.UserName); }
                catch (Exception exception) when (exception is SqlException || exception is InvalidOperationException || exception is ArgumentException) { ErrorLog.Write("ExpensesView", exception); MessageBox.Show(UiText.T("تعذر إضافة المصروف:\n") + exception.Message); }
            }
        }

        private void EditExpense(Expense x)
        {
            using (var dlg = new ExpenseDialog(x))
            {
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
                var r = dlg.Result;
                r.Id = x.Id;
                try { DatabaseService.UpdateExpense(r); LoadData(); }
                catch (Exception exception) when (exception is SqlException || exception is InvalidOperationException || exception is ArgumentException) { ErrorLog.Write("ExpensesView", exception); MessageBox.Show(UiText.T("تعذر تعديل المصروف:\n") + exception.Message); }
            }
        }

        public async Task CancelExportAsync()
        {
            _exportCts?.Cancel();
            if (_exportTask != null)
            {
                try { await _exportTask; }
                catch (OperationCanceledException) { }
                catch (Exception ex) { ErrorLog.Write("CSV shutdown", ex); }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _exportCts?.Cancel();
            base.Dispose(disposing);
        }

        private void DeleteExpense(Expense x)
        {
            var answer = MessageBox.Show(UiText.T("متأكد إنك عايز تحذف المصروف ده؟\n") + x.Description, UiText.T("حذف مصروف"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2,
                MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
            if (answer != DialogResult.Yes) return;
            try { DatabaseService.DeleteExpense(x.Id); LoadData(); }
            catch (Exception exception) when (exception is SqlException || exception is InvalidOperationException || exception is ArgumentException) { ErrorLog.Write("ExpensesView", exception); MessageBox.Show(UiText.T("تعذر حذف المصروف:\n") + exception.Message); }
        }
    }
}
