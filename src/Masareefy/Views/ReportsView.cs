using System.Drawing;
using System.Windows.Forms;
using Masareefy.Controls;
using Masareefy.Helpers;

namespace Masareefy.Views
{
    /// <summary>صفحة التقارير وملخصها ورسومها التجريبية.</summary>
    public class ReportsView : BaseView
    {

        private readonly ComboBox _month = new ComboBox();
        private readonly ComboBox _year = new ComboBox();
        private readonly Label _period;
        private readonly Panel _chartsHost = new Panel();

        // بنجهز فلاتر الفترة وشبكة الرسوم.
        public ReportsView()
        {
            var header = Theme.Header(UiText.T("التقارير"));

            // فلاتر نوع التقرير والشهر والسنة.
            var filterWrap = new Panel { Height = 184, Padding = new Padding(28, 4, 28, 8), BackColor = Color.Transparent, RightToLeft = UiText.Direction };
            var filterCard = new RoundedPanel { Padding = new Padding(12, 10, 12, 10) };
            var flow = new FlowLayoutPanel { FlowDirection = UiText.IsArabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight, WrapContents = true, AutoScroll = true, BackColor = Color.Transparent, RightToLeft = UiText.Direction };

            for (int i = 0; i < 12; i++) _month.Items.Add(UiText.MonthNames[i]);
            _month.SelectedIndex = System.DateTime.Today.Month - 1;
            for (int y = System.DateTime.Today.Year - 5; y <= System.DateTime.Today.Year + 1; y++) _year.Items.Add(y.ToString());
            _year.SelectedIndex = 5;

            flow.Controls.Add(Field(UiText.T("الشهر"), _month, 150));
            flow.Controls.Add(Field(UiText.T("السنة"), _year, 110));
            _period = Theme.Lbl("", 9.5f, false, Theme.Muted, Align.Center);
            _period.Size = new Size(160, 44);
            _period.Margin = new Padding(8, 26, 8, 0);
            flow.Controls.Add(_period);
            var show = new RoundedButton { Text = UiText.T("عرض التقرير"), Size = new Size(170, 44), Margin = new Padding(8, 26, 8, 0) };
            show.Click += (s, e) => RefreshReport();
            flow.Controls.Add(show);
            // زر العرض بيتضاف آخر واحد عشان يظهر في الطرف الشمال.

            filterCard.Controls.Add(flow); flow.Dock = DockStyle.Fill;
            filterWrap.Controls.Add(filterCard); filterCard.Dock = DockStyle.Fill;

            _chartsHost.BackColor = Color.Transparent;
            Theme.DockStack(this, _chartsHost, header, filterWrap);
            RefreshReport();
        }

        // بيحدث عنوان الفترة المختارة.
        private void UpdatePeriod()
        {
            _period.Text = UiText.T("شهر ") + _month.SelectedItem + " " + _year.SelectedItem;
        }

        private void RefreshReport()
        {
            UpdatePeriod();
            int year = int.Parse((string)_year.SelectedItem);
            int month = _month.SelectedIndex + 1;
            var charts = FinanceChartGrid.Create(true, year, month);
            foreach (Control old in _chartsHost.Controls) old.Dispose();
            _chartsHost.Controls.Clear();
            _chartsHost.Controls.Add(charts);
            charts.Dock = DockStyle.Fill;
        }

        // بيجهز عنوان وقائمة اختيار جوه كارت الفلاتر.
        private static Panel Field(string label, ComboBox combo, int width)
        {
            var p = new Panel { Size = new Size(width + 16, 76), Margin = new Padding(4, 0, 4, 0), BackColor = Color.Transparent };
            var l = Theme.Lbl(label, 9.5f, false, Theme.Muted, Align.Start);
            l.Location = new Point(8, 0); l.Size = new Size(width, 24);
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.RightToLeft = UiText.Direction;
            combo.Font = Theme.F(11);
            combo.Location = new Point(8, 28);
            combo.Width = width;
            p.Controls.Add(l); p.Controls.Add(combo);
            return p;
        }

    }
}
