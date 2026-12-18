using System.Data;
using KadryApp.Data;

namespace KadryApp.Forms;

/// <summary>Единый (полнотекстовый) поиск по всем объектам базы данных.</summary>
public sealed class SearchForm : Form
{
    private readonly TextBox _query = new();
    private readonly DataGridView _results = new();
    private readonly Label _status = new();
    private readonly Action<string, string>? _openEntity;
    private DataTable? _table;

    public SearchForm(Action<string, string>? openEntity = null)
    {
        _openEntity = openEntity;
        Text = "Поиск по базе данных";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(980, 600);
        MinimumSize = new Size(760, 460);
        Font = new Font("Segoe UI", 9.5f);
        BackColor = Color.White;

        var header = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.FromArgb(60, 84, 108) };
        header.Controls.Add(new Label
        {
            Text = "Единый поиск по базе данных",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 13f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(18, 12)
        });

        var top = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.FromArgb(238, 241, 245) };
        top.Controls.Add(new Label
        {
            Text = "Найти:",
            AutoSize = true,
            Location = new Point(14, 16),
            Font = new Font("Segoe UI", 9.5f)
        });
        _query.Location = new Point(72, 12);
        _query.Size = new Size(420, 28);
        _query.PlaceholderText = "ФИО, телефон, e-mail, табельный №, должность, отдел, номер приказа…";
        _query.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) DoSearch(); };
        top.Controls.Add(_query);

        var go = new Button { Text = "Найти", Location = new Point(500, 11), Size = new Size(96, 30) };
        go.Click += (_, _) => DoSearch();
        top.Controls.Add(go);

        var reset = new Button { Text = "Очистить", Location = new Point(604, 11), Size = new Size(96, 30) };
        reset.Click += (_, _) => { _query.Clear(); _results.DataSource = null; _status.Text = ""; };
        top.Controls.Add(reset);

        _results.Dock = DockStyle.Fill;
        _results.ReadOnly = true;
        _results.AllowUserToAddRows = false;
        _results.RowHeadersVisible = false;
        _results.BackgroundColor = Color.White;
        _results.BorderStyle = BorderStyle.None;
        _results.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _results.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(60, 84, 108);
        _results.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _results.EnableHeadersVisualStyles = false;
        _results.ColumnHeadersHeight = 30;
        _results.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
        _results.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _results.MultiSelect = false;
        _results.CellDoubleClick += (_, e) => OpenSelected(e.RowIndex);

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 50, BackColor = Color.FromArgb(238, 241, 245) };
        var open = new Button { Text = "Открыть", Location = new Point(12, 9), Size = new Size(120, 32) };
        open.Click += (_, _) => OpenSelected(_results.CurrentRow?.Index ?? -1);
        var close = new Button { Text = "Закрыть", Location = new Point(866, 9), Size = new Size(100, 32), DialogResult = DialogResult.Cancel };
        bottom.Controls.Add(open);
        bottom.Controls.Add(close);
        CancelButton = close;

        _status.Dock = DockStyle.Bottom;
        _status.Height = 26;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        _status.Padding = new Padding(14, 0, 0, 0);
        _status.ForeColor = Color.FromArgb(90, 100, 112);
        _status.Font = new Font("Segoe UI", 8.5f);

        Controls.Add(_results);
        Controls.Add(bottom);
        Controls.Add(_status);
        Controls.Add(top);
        Controls.Add(header);
        AcceptButton = go;
    }

    public void DoSearch()
    {
        var text = _query.Text.Trim();
        if (text.Length < 2)
        {
            _status.Text = "Введите не менее двух символов.";
            return;
        }
        try
        {
            _table = Db.Query("""
                SELECT entity      AS "Тип",
                       title       AS "Наименование",
                       detail      AS "Реквизиты",
                       round(rank_score::numeric, 3) AS "Релевантность",
                       record_id   AS rid,
                       open_view   AS vw
                  FROM kurs.f_global_search(@q)
                """, ("q", text));

            _results.DataSource = _table.DefaultView;
            _results.Columns["rid"]!.Visible = false;
            _results.Columns["vw"]!.Visible = false;
            _results.Columns["Тип"]!.FillWeight = 16;
            _results.Columns["Наименование"]!.FillWeight = 30;
            _results.Columns["Реквизиты"]!.FillWeight = 44;
            _results.Columns["Релевантность"]!.FillWeight = 11;
            _results.Columns["Релевантность"]!.HeaderText = "Ранг";
            _results.Columns["Релевантность"]!.DefaultCellStyle.Alignment =
                DataGridViewContentAlignment.MiddleCenter;

            _status.Text = _table.Rows.Count == 0
                ? $"По запросу «{text}» ничего не найдено."
                : $"Найдено записей: {_table.Rows.Count}. Двойной щелчок открывает запись.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Ошибка поиска:\n" + ex.Message, "Поиск",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OpenSelected(int rowIndex)
    {
        if (_table == null || rowIndex < 0 || rowIndex >= _table.Rows.Count) return;
        var r = _table.Rows[rowIndex];
        var view = r["vw"]?.ToString() ?? "";
        var id = r["rid"]?.ToString() ?? "";
        var ent = Entities.ByView(view);
        var pk = ent?.Pk ?? "id";
        _openEntity?.Invoke(view, $"{pk} = {id}");
    }

    public void ShotQuery(string text)
    {
        _query.Text = text;
        DoSearch();
    }
}
