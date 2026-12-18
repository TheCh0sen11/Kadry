using System.Data;
using System.Drawing.Drawing2D;
using KadryApp.Data;

namespace KadryApp.Forms;

/// <summary>Главный экран «Кадровый пульс»: KPI и лента событий.</summary>
public sealed class DashboardForm : Form
{
    private readonly FlowLayoutPanel _cards = new();
    private readonly DataGridView _alerts = new();
    private readonly Label _summary = new();
    private readonly Action<string, string>? _openEntity;
    private DataTable? _alertTable;

    private static readonly Color CriticalBg = Color.FromArgb(253, 232, 232);
    private static readonly Color CriticalFg = Color.FromArgb(155, 28, 28);
    private static readonly Color WarningBg  = Color.FromArgb(255, 244, 224);
    private static readonly Color WarningFg  = Color.FromArgb(150, 84, 0);
    private static readonly Color NoticeBg   = Color.FromArgb(232, 241, 252);
    private static readonly Color NoticeFg   = Color.FromArgb(30, 78, 140);
    private static readonly Color InfoBg     = Color.FromArgb(240, 243, 246);
    private static readonly Color InfoFg     = Color.FromArgb(70, 80, 92);

    public DashboardForm(Action<string, string>? openEntity = null)
    {
        _openEntity = openEntity;
        Text = "Кадровый пульс — состояние кадровой службы";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1100, 720);
        MinimumSize = new Size(900, 560);
        Font = new Font("Segoe UI", 9.5f);
        BackColor = Color.FromArgb(245, 247, 250);

        var header = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.FromArgb(60, 84, 108) };
        header.Controls.Add(new Label
        {
            Text = "Кадровый пульс",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 16f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(20, 10)
        });
        header.Controls.Add(new Label
        {
            Text = "Ключевые показатели и события, требующие внимания кадровой службы",
            ForeColor = Color.FromArgb(190, 204, 216),
            AutoSize = true,
            Location = new Point(23, 40),
            Font = new Font("Segoe UI", 9f)
        });

        _cards.Dock = DockStyle.Top;
        _cards.Height = 236;
        _cards.Padding = new Padding(10, 8, 10, 4);
        _cards.BackColor = Color.FromArgb(245, 247, 250);
        _cards.AutoScroll = false;

        _summary.Dock = DockStyle.Top;
        _summary.Height = 36;
        _summary.TextAlign = ContentAlignment.MiddleLeft;
        _summary.Padding = new Padding(20, 0, 0, 0);
        _summary.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        _summary.ForeColor = Color.FromArgb(40, 52, 66);

        _alerts.Dock = DockStyle.Fill;
        _alerts.ReadOnly = true;
        _alerts.AllowUserToAddRows = false;
        _alerts.RowHeadersVisible = false;
        _alerts.BackgroundColor = Color.White;
        _alerts.BorderStyle = BorderStyle.None;
        _alerts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _alerts.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(60, 84, 108);
        _alerts.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _alerts.EnableHeadersVisualStyles = false;
        _alerts.ColumnHeadersHeight = 32;
        _alerts.RowTemplate.Height = 28;
        _alerts.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _alerts.MultiSelect = false;
        _alerts.CellDoubleClick += (_, e) => OpenSelected(e.RowIndex);

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 52, BackColor = Color.FromArgb(238, 241, 245) };
        var btnOpen = new Button { Text = "Открыть запись", Location = new Point(12, 10), Size = new Size(150, 32) };
        btnOpen.Click += (_, _) => OpenSelected(_alerts.CurrentRow?.Index ?? -1);
        var btnRefresh = new Button { Text = "Обновить", Location = new Point(170, 10), Size = new Size(110, 32) };
        btnRefresh.Click += (_, _) => LoadData();
        var btnClose = new Button { Text = "Закрыть", Location = new Point(986, 10), Size = new Size(100, 32), DialogResult = DialogResult.Cancel };
        bottom.Controls.Add(btnOpen);
        bottom.Controls.Add(btnRefresh);
        bottom.Controls.Add(btnClose);
        CancelButton = btnClose;

        Controls.Add(_alerts);
        Controls.Add(bottom);
        Controls.Add(_summary);
        Controls.Add(_cards);
        Controls.Add(header);

        Load += (_, _) => LoadData();
    }

    private void LoadData()
    {
        try
        {
            BuildCards();
            _alertTable = Db.Query("""
                SELECT severity::text AS severity,
                       alert_code       AS code,
                       subject          AS "Объект",
                       message          AS "Событие",
                       to_char(due_date, 'DD.MM.YYYY') AS "Срок",
                       target_view      AS vw,
                       target_filter    AS flt
                  FROM kurs.v_hr_alerts
                 ORDER BY CASE severity
                              WHEN 'critical' THEN 1
                              WHEN 'warning'  THEN 2
                              WHEN 'notice'   THEN 3
                              ELSE 4
                          END,
                          due_date NULLS LAST,
                          subject
                """);

            _alerts.DataSource = null;
            _alerts.DataSource = _alertTable.DefaultView;
            _alerts.Columns["severity"]!.Visible = false;
            _alerts.Columns["code"]!.Visible = false;
            _alerts.Columns["vw"]!.Visible = false;
            _alerts.Columns["flt"]!.Visible = false;
            _alerts.Columns["Объект"]!.FillWeight = 26;
            _alerts.Columns["Событие"]!.FillWeight = 48;
            _alerts.Columns["Срок"]!.FillWeight = 14;
            _alerts.Columns["Срок"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            foreach (DataGridViewRow row in _alerts.Rows)
                ApplySeverityStyle(row);

            int critical = _alertTable.Rows.Cast<DataRow>().Count(r => r["severity"].ToString() == "critical");
            int warning = _alertTable.Rows.Cast<DataRow>().Count(r => r["severity"].ToString() == "warning");
            _summary.Text = $"Требуют внимания: {_alertTable.Rows.Count} " +
                            $"(критичных — {critical}, предупреждений — {warning}). " +
                            "Двойной щелчок открывает соответствующую запись.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Не удалось загрузить показатели:\n" + ex.Message,
                "Кадровый пульс", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ApplySeverityStyle(DataGridViewRow row)
    {
        var sev = row.Cells["severity"].Value?.ToString() ?? "info";
        var (bg, fg) = sev switch
        {
            "critical" => (CriticalBg, CriticalFg),
            "warning" => (WarningBg, WarningFg),
            "notice" => (NoticeBg, NoticeFg),
            _ => (InfoBg, InfoFg)
        };
        row.DefaultCellStyle.BackColor = bg;
        row.DefaultCellStyle.ForeColor = fg;
        row.DefaultCellStyle.SelectionBackColor = ControlPaint.Dark(bg, 0.08f);
        row.DefaultCellStyle.SelectionForeColor = fg;
        row.Cells["Событие"].Style.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
    }

    private void OpenSelected(int rowIndex)
    {
        if (_alertTable == null || rowIndex < 0 || rowIndex >= _alertTable.Rows.Count) return;
        var r = _alertTable.Rows[rowIndex];
        var view = r["vw"]?.ToString() ?? "";
        var filter = r["flt"]?.ToString() ?? "";
        _openEntity?.Invoke(view, filter);
    }

    private void BuildCards()
    {
        _cards.Controls.Clear();
        var kpi = Db.Query("SELECT * FROM kurs.v_kpi");
        if (kpi.Rows.Count == 0) return;
        var r = kpi.Rows[0];

        void AddCard(string title, string value, string hint, Color accent)
        {
            var card = new Panel
            {
                Width = 348,
                Height = 106,
                Margin = new Padding(6),
                BackColor = Color.White,
                Padding = new Padding(14, 10, 14, 10)
            };
            card.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = new Pen(Color.FromArgb(224, 229, 234));
                e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                using var bar = new SolidBrush(accent);
                e.Graphics.FillRectangle(bar, 0, 0, 6, card.Height);
            };

            card.Controls.Add(new Label
            {
                Text = title,
                Location = new Point(18, 10),
                Size = new Size(210, 24),
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(110, 120, 132)
            });
            card.Controls.Add(new Label
            {
                Text = value,
                Location = new Point(18, 34),
                Size = new Size(176, 40),
                Font = new Font("Segoe UI", 17f, FontStyle.Bold),
                ForeColor = Color.FromArgb(38, 48, 60)
            });
            card.Controls.Add(new Label
            {
                Text = hint,
                Location = new Point(204, 38),
                Size = new Size(128, 58),
                Font = new Font("Segoe UI", 8f),
                ForeColor = Color.FromArgb(120, 130, 142)
            });
            _cards.Controls.Add(card);
        }

        AddCard("Работающих сотрудников", r["active_employees"].ToString(),
                $"уволенных: {r["dismissed_employees"]}\nподразделений: {r["departments"]}",
                Color.FromArgb(60, 110, 160));

        AddCard("Открытых вакансий", r["open_vacancies"].ToString(),
                $"вакантных ставок: {r["vacant_units"]}\nдолжностей: {r["positions"]}",
                Color.FromArgb(196, 132, 32));

        AddCard("Фонд оплаты труда", Convert.ToDecimal(r["payroll_fund"]).ToString("N0"),
                $"средний оклад:\n{Convert.ToDecimal(r["avg_salary"]).ToString("N0")} руб.",
                Color.FromArgb(46, 128, 96));

        AddCard("Средний возраст", r["avg_age"].ToString() + " лет",
                "работающих сотрудников",
                Color.FromArgb(94, 96, 174));

        AddCard("Уволено за год", r["dismissals_12m"].ToString(),
                $"принято за год: {r["hires_12m"]}",
                Color.FromArgb(96, 140, 176));

        AddCard("Текучесть кадров", r["turnover_pct"].ToString() + " %",
                "доля уволенных\nза последние 12 месяцев",
                Color.FromArgb(170, 74, 74));
    }

    public void ShotOpen(string sql)
    {
        // используется только для снимков экрана
    }
}
