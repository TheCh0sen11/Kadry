using System.Data;
using System.Drawing.Printing;
using System.Drawing.Drawing2D;
using KadryApp.Data;

namespace KadryApp.Forms;

/// <summary>Простая столбчатая диаграмма для отчётов.</summary>
public sealed class BarChartPanel : Panel
{
    private DataTable? _data;
    private SplitContainer? _split;
    private string _labelCol = "";
    private string _valueCol = "";
    [System.ComponentModel.DesignerSerializationVisibility(
        System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string Title { get; set; } = "";

    public void SetData(DataTable dt, string labelCol, string valueCol)
    {
        _data = dt;
        _labelCol = labelCol;
        _valueCol = valueCol;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.White);

        if (_data == null || _data.Rows.Count == 0) return;

        var values = _data.Rows.Cast<DataRow>()
            .Select(r => Convert.ToDouble(r[_valueCol] == DBNull.Value ? 0 : r[_valueCol]))
            .ToArray();
        var labels = _data.Rows.Cast<DataRow>()
            .Select(r => r[_labelCol]?.ToString() ?? "")
            .ToArray();

        var max = values.Length == 0 ? 1 : Math.Max(1, values.Max());
        var area = new Rectangle(60, 46, Width - 110, Height - 110);
        if (area.Width < 40 || area.Height < 40) return;

        using var titleFont = new Font("Segoe UI", 11f, FontStyle.Bold);
        using var font = new Font("Segoe UI", 8.5f);
        using var small = new Font("Segoe UI", 7.5f);
        using var axisPen = new Pen(Color.FromArgb(150, 160, 172), 1);
        using var barBrush = new SolidBrush(Color.FromArgb(60, 110, 160));
        using var barBrush2 = new SolidBrush(Color.FromArgb(96, 150, 196));

        g.DrawString(Title, titleFont, Brushes.Black, 14, 12);

        // горизонтальная сетка
        for (int i = 0; i <= 4; i++)
        {
            var yy = area.Bottom - area.Height * i / 4f;
            g.DrawLine(axisPen, area.Left, yy, area.Right, yy);
            var val = max * i / 4.0;
            g.DrawString(val.ToString("0"), small, Brushes.Gray, 6, yy - 7);
        }

        var slot = area.Width / (float)values.Length;
        var barW = Math.Min(64f, slot * 0.62f);

        for (int i = 0; i < values.Length; i++)
        {
            var h = (float)(values[i] / max * area.Height);
            var x = area.Left + slot * i + (slot - barW) / 2;
            var rect = new RectangleF(x, area.Bottom - h, barW, h);
            var br = i % 2 == 0 ? barBrush : barBrush2;
            g.FillRectangle(br, rect);

            var vs = values[i].ToString("0");
            var sz = g.MeasureString(vs, small);
            g.DrawString(vs, small, Brushes.Black, x + (barW - sz.Width) / 2, area.Bottom - h - 15);

            var lbl = labels[i];
            if (lbl.Length > 12) lbl = lbl[..12] + "…";
            var ls = g.MeasureString(lbl, font);
            var lx = x + (barW - ls.Width) / 2;
            g.DrawString(lbl, font, Brushes.Black, lx, area.Bottom + 6);
        }

        g.DrawLine(axisPen, area.Left, area.Bottom, area.Right, area.Bottom);
        g.DrawLine(axisPen, area.Left, area.Top, area.Left, area.Bottom);
    }
}

/// <summary>Форма просмотра отчётов с возможностью экспорта.</summary>
public sealed class ReportForm : Form
{
    private readonly ListBox _list = new();
    private readonly DataGridView _grid = new();
    private readonly BarChartPanel _chart = new();
    private readonly Label _caption = new();
    private DataTable? _data;
    private SplitContainer? _split;

    public ReportForm()
    {
        Text = "Отчёты информационной системы";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1120, 660);
        MinimumSize = new Size(900, 520);
        Font = new Font("Segoe UI", 9.5f);
        BackColor = Color.White;

        var header = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = Color.FromArgb(60, 84, 108) };
        header.Controls.Add(new Label
        {
            Text = "Отчёты и результирующие документы",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(16, 13)
        });

        var tools = new Panel { Dock = DockStyle.Bottom, Height = 52, BackColor = Color.FromArgb(244, 246, 248) };
        var csv = new Button { Text = "Сохранить в CSV", Location = new Point(700, 10), Size = new Size(140, 32) };
        csv.Click += (_, _) => ExportCsv();
        var print = new Button { Text = "Печать", Location = new Point(848, 10), Size = new Size(100, 32) };
        print.Click += (_, _) => PrintReport();
        var close = new Button { Text = "Закрыть", Location = new Point(956, 10), Size = new Size(100, 32), DialogResult = DialogResult.Cancel };
        tools.Controls.Add(csv);
        tools.Controls.Add(print);
        tools.Controls.Add(close);
        CancelButton = close;

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            SplitterDistance = 310,
            FixedPanel = FixedPanel.Panel1
        };
        _split = split;

        _list.Dock = DockStyle.Fill;
        _list.BorderStyle = BorderStyle.None;
        _list.Font = new Font("Segoe UI", 10f);
        _list.ItemHeight = 26;
        _list.BackColor = Color.FromArgb(247, 249, 251);
        foreach (var r in Reports.All) _list.Items.Add(r.Title);
        _list.SelectedIndexChanged += (_, _) => LoadReport();
        split.Panel1.Controls.Add(_list);

        _caption.Dock = DockStyle.Top;
        _caption.Height = 34;
        _caption.TextAlign = ContentAlignment.MiddleLeft;
        _caption.Padding = new Padding(8, 0, 0, 0);
        _caption.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
        _caption.BackColor = Color.FromArgb(233, 238, 243);

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.RowHeadersVisible = false;
        _grid.BackgroundColor = Color.White;
        _grid.BorderStyle = BorderStyle.None;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(60, 84, 108);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersHeight = 32;
        _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
        _grid.Font = new Font("Segoe UI", 9f);

        _chart.Dock = DockStyle.Bottom;
        _chart.Height = 270;
        _chart.Visible = false;

        split.Panel2.Controls.Add(_grid);
        split.Panel2.Controls.Add(_chart);
        split.Panel2.Controls.Add(_caption);

        Controls.Add(split);
        Controls.Add(tools);
        Controls.Add(header);

        Load += (_, _) =>
        {
            FitListWidth();
            _list.SelectedIndex = 0;
        };
        Resize += (_, _) => FitListWidth();
    }

    private void FitListWidth()
    {
        if (_split == null || _split.Width < 500) return;
        int max = 0;
        int extra = SystemInformation.VerticalScrollBarWidth + 40;
        foreach (var item in _list.Items)
            max = Math.Max(max, TextRenderer.MeasureText(item.ToString()!, _list.Font).Width + extra);
        if (max <= 0) return;
        _split.SplitterDistance = Math.Clamp(max, 240, 330);
    }

    private void LoadReport()
    {
        if (_list.SelectedIndex < 0) return;
        var def = Reports.All[_list.SelectedIndex];
        try
        {
            _data = Db.Query(def.Sql);
            _grid.DataSource = _data;
            _caption.Text = $"{def.Title}   ·   строк: {_data.Rows.Count}   ·   " +
                            $"сформирован {DateTime.Now:dd.MM.yyyy HH:mm}";

            if (def.ChartLabel != null && def.ChartValue != null)
            {
                _chart.Visible = true;
                _chart.Title = "Численность работающих сотрудников по отделам";
                _chart.SetData(_data, def.ChartLabel, def.ChartValue);
            }
            else
            {
                _chart.Visible = false;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Не удалось построить отчёт:\n" + ex.Message,
                "Отчёт", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ExportCsv()
    {
        if (_data == null) return;
        using var sfd = new SaveFileDialog
        {
            Filter = "CSV|*.csv",
            FileName = Reports.All[_list.SelectedIndex].Title + ".csv"
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        var sb = new System.Text.StringBuilder();
        sb.AppendLine(string.Join(";", _data.Columns.Cast<DataColumn>().Select(c => c.ColumnName)));
        foreach (DataRow r in _data.Rows)
            sb.AppendLine(string.Join(";", _data.Columns.Cast<DataColumn>()
                .Select(c => (r[c]?.ToString() ?? "").Replace(";", ","))));
        File.WriteAllText(sfd.FileName, sb.ToString(), System.Text.Encoding.UTF8);
        MessageBox.Show(this, "Отчёт сохранён:\n" + sfd.FileName, "Экспорт",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void PrintReport()
    {
        if (_data == null) return;
        var pd = new PrintDocument();
        pd.PrintPage += (_, e) =>
        {
            var g = e.Graphics!;
            using var bold = new Font("Segoe UI", 11f, FontStyle.Bold);
            using var font = new Font("Segoe UI", 8f);
            float y = e.MarginBounds.Top;
            g.DrawString(Reports.All[_list.SelectedIndex].Title, bold, Brushes.Black,
                e.MarginBounds.Left, y);
            y += 30;
            var cols = _data.Columns.Cast<DataColumn>().ToList();
            float x = e.MarginBounds.Left;
            foreach (var c in cols) { g.DrawString(c.ColumnName, bold, Brushes.Black, x, y); x += 130; }
            y += 20;
            foreach (DataRow r in _data.Rows)
            {
                x = e.MarginBounds.Left;
                foreach (var c in cols)
                {
                    var s = r[c]?.ToString() ?? "";
                    if (s.Length > 24) s = s[..24];
                    g.DrawString(s, font, Brushes.Black, x, y);
                    x += 130;
                }
                y += 15;
                if (y > e.MarginBounds.Bottom) break;
            }
        };
        using var preview = new PrintPreviewDialog { Document = pd, Width = 1000, Height = 700 };
        preview.ShowDialog(this);
    }

    public void ShotSelect(int index)
    {
        if (index >= 0 && index < _list.Items.Count) _list.SelectedIndex = index;
    }
}
