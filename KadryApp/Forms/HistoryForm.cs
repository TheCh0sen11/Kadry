using System.Data;
using System.Text.Json;
using KadryApp.Data;

namespace KadryApp.Forms;

/// <summary>История изменений записи и восстановление прежней версии.</summary>
public sealed class HistoryForm : Form
{
    private readonly string _table;
    private readonly int _recordId;
    private readonly string _title;
    private readonly DataGridView _history = new();
    private readonly DataGridView _diff = new();
    private readonly Label _caption = new();
    private readonly Button _restore = new();
    private DataTable? _historyTable;

    private static readonly Dictionary<string, string> FieldNames = new()
    {
        ["last_name"] = "Фамилия", ["first_name"] = "Имя", ["middle_name"] = "Отчество",
        ["phone"] = "Телефон", ["email"] = "E-mail", ["salary"] = "Оклад",
        ["min_salary"] = "Мин. оклад", ["max_salary"] = "Макс. оклад",
        ["headcount"] = "Штатных единиц", ["position_name"] = "Должность",
        ["department_name"] = "Отдел", ["status"] = "Статус",
        ["current_position_id"] = "Текущая должность", ["current_department_id"] = "Текущий отдел",
        ["employment_status"] = "Статус занятости", ["is_active"] = "Активен",
        ["password_hash"] = "Хеш пароля", ["login"] = "Логин",
        ["order_number"] = "Номер приказа", ["hire_date"] = "Дата приёма",
        ["transfer_date"] = "Дата перевода", ["dismissal_date"] = "Дата увольнения",
        ["start_date"] = "Начало", ["end_date"] = "Окончание",
        ["days_count"] = "Дней", ["reason"] = "Причина", ["basis"] = "Основание",
        ["name"] = "Наименование", ["category"] = "Категория",
        ["birth_date"] = "Дата рождения", ["inn"] = "ИНН", ["snils"] = "СНИЛС",
        ["registration_address"] = "Адрес регистрации", ["phone "] = "Телефон",
        ["passport_series"] = "Серия паспорта", ["passport_number"] = "Номер паспорта",
        ["marital_status"] = "Семейное положение", ["rate"] = "Ставка",
        ["probation_months"] = "Испытательный срок", ["close_date"] = "Дата закрытия",
        ["open_date"] = "Дата открытия", ["award_date"] = "Дата награждения",
        ["destination"] = "Место назначения", ["purpose"] = "Цель",
        ["description"] = "Описание", ["address"] = "Адрес", ["note"] = "Примечание",
    };

    public HistoryForm(string table, int recordId, string title)
    {
        _table = table;
        _recordId = recordId;
        _title = title;

        Text = $"История изменений — {title}";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(980, 640);
        MinimumSize = new Size(820, 520);
        Font = new Font("Segoe UI", 9.5f);
        BackColor = Color.White;

        var header = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Color.FromArgb(60, 84, 108) };
        header.Controls.Add(new Label
        {
            Text = "История изменений записи",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 13f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(18, 8)
        });
        _caption.ForeColor = Color.FromArgb(200, 212, 224);
        _caption.AutoSize = true;
        _caption.Location = new Point(20, 34);
        _caption.Font = new Font("Segoe UI", 8.5f);
        header.Controls.Add(_caption);

        _history.Dock = DockStyle.Top;
        _history.Height = 250;
        _history.ReadOnly = true;
        _history.AllowUserToAddRows = false;
        _history.RowHeadersVisible = false;
        _history.BackgroundColor = Color.White;
        _history.BorderStyle = BorderStyle.None;
        _history.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _history.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(60, 84, 108);
        _history.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _history.EnableHeadersVisualStyles = false;
        _history.ColumnHeadersHeight = 30;
        _history.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _history.MultiSelect = false;
        _history.SelectionChanged += (_, _) => ShowDiff();

        var splitCaption = new Label
        {
            Text = "Изменённые поля",
            Dock = DockStyle.Top,
            Height = 28,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 0, 0),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            BackColor = Color.FromArgb(238, 241, 245)
        };

        _diff.Dock = DockStyle.Fill;
        _diff.ReadOnly = true;
        _diff.AllowUserToAddRows = false;
        _diff.RowHeadersVisible = false;
        _diff.BackgroundColor = Color.White;
        _diff.BorderStyle = BorderStyle.None;
        _diff.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _diff.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(80, 104, 128);
        _diff.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _diff.EnableHeadersVisualStyles = false;
        _diff.ColumnHeadersHeight = 28;
        _diff.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(246, 248, 250);

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 56, BackColor = Color.FromArgb(238, 241, 245) };
        _restore.Text = "Вернуть версию";
        _restore.Location = new Point(12, 11);
        _restore.Size = new Size(170, 34);
        _restore.BackColor = Color.FromArgb(176, 84, 48);
        _restore.ForeColor = Color.White;
        _restore.FlatStyle = FlatStyle.Flat;
        _restore.FlatAppearance.BorderSize = 0;
        _restore.Click += (_, _) => Restore();
        var refresh = new Button { Text = "Обновить", Location = new Point(190, 11), Size = new Size(110, 34) };
        refresh.Click += (_, _) => LoadHistory();
        var close = new Button { Text = "Закрыть", Location = new Point(866, 11), Size = new Size(100, 34), DialogResult = DialogResult.Cancel };
        bottom.Controls.Add(_restore);
        bottom.Controls.Add(refresh);
        bottom.Controls.Add(close);
        CancelButton = close;

        Controls.Add(_diff);
        Controls.Add(splitCaption);
        Controls.Add(_history);
        Controls.Add(bottom);
        Controls.Add(header);

        Load += (_, _) => LoadHistory();
    }

    private void LoadHistory()
    {
        try
        {
            _historyTable = Db.Query("""
                SELECT id_log AS "Код",
                       to_char(changed_at, 'DD.MM.YYYY HH24:MI:SS') AS "Когда",
                       operation_label AS "Операция",
                       changed_fields AS "Изменённые поля",
                       db_user AS "Пользователь БД",
                       id_log AS log_id,
                       operation::text AS op
                  FROM kurs.v_record_history
                 WHERE table_name = @t AND record_id = @id
                 ORDER BY id_log DESC
                """, ("t", _table), ("id", _recordId));

            _history.DataSource = _historyTable.DefaultView;
            _history.Columns["log_id"]!.Visible = false;
            _history.Columns["op"]!.Visible = false;
            _history.Columns["Код"]!.FillWeight = 8;
            _history.Columns["Когда"]!.FillWeight = 22;
            _history.Columns["Операция"]!.FillWeight = 16;
            _history.Columns["Изменённые поля"]!.FillWeight = 34;
            _history.Columns["Пользователь БД"]!.FillWeight = 20;

            _caption.Text = $"Объект: {_title}   ·   таблица {_table}, запись {_recordId}   ·   " +
                            $"изменений: {_historyTable.Rows.Count}";

            _restore.Enabled = _historyTable.Rows.Count > 0;
            if (_historyTable.Rows.Count > 0)
                _history.CurrentCell = _history.Rows[0].Cells["Когда"];

            ShowDiff();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Не удалось загрузить историю:\n" + ex.Message,
                "История", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ShowDiff()
    {
        var dt = new DataTable();
        dt.Columns.Add("Поле");
        dt.Columns.Add("Было");
        dt.Columns.Add("Стало");

        if (_history.CurrentRow == null || _historyTable == null) { _diff.DataSource = dt; return; }

        var idx = _history.CurrentRow.Index;
        if (idx < 0 || idx >= _historyTable.Rows.Count) { _diff.DataSource = dt; return; }
        var row = _historyTable.Rows[idx];

        var oldJson = Db.Query(
            "SELECT old_data::text AS o, new_data::text AS n FROM kurs.audit_log WHERE id_log = @id",
            ("id", row["log_id"])).Rows[0];

        using var oldDoc = ParseOrNull(oldJson["o"]?.ToString());
        using var newDoc = ParseOrNull(oldJson["n"]?.ToString());

        var keys = new SortedSet<string>(StringComparer.Ordinal);
        if (oldDoc != null) foreach (var p in oldDoc.RootElement.EnumerateObject()) keys.Add(p.Name);
        if (newDoc != null) foreach (var p in newDoc.RootElement.EnumerateObject()) keys.Add(p.Name);

        foreach (var key in keys)
        {
            var before = GetString(oldDoc, key);
            var after = GetString(newDoc, key);
            if (before == after) continue;
            if (key is "id_employee" or "id_department" or "id_position") continue;

            var name = FieldNames.TryGetValue(key, out var ru) ? ru : key;
            dt.Rows.Add(name, Truncate(before), Truncate(after));
        }

        _diff.DataSource = dt;
        if (dt.Rows.Count == 0) dt.Rows.Add("—", "нет изменённых полей", "—");
    }

    private static JsonDocument? ParseOrNull(string? json)
    {
        if (string.IsNullOrWhiteSpace(json) || json == "null") return null;
        try { return JsonDocument.Parse(json); }
        catch { return null; }
    }

    private static string GetString(JsonDocument? doc, string key)
    {
        if (doc == null) return "—";
        if (!doc.RootElement.TryGetProperty(key, out var el)) return "—";
        return el.ValueKind switch
        {
            JsonValueKind.Null => "NULL",
            JsonValueKind.String => el.GetString() ?? "",
            _ => el.ToString()
        };
    }

    private static string Truncate(string s) => s.Length <= 120 ? s : s[..117] + "…";

    private void Restore()
    {
        if (_history.CurrentRow == null || _historyTable == null) return;
        var idx = _history.CurrentRow.Index;
        var row = _historyTable.Rows[idx];
        var logId = Convert.ToInt64(row["log_id"]);
        var op = row["op"].ToString();
        var when = row["Когда"].ToString();

        var question = op switch
        {
            "INSERT" => $"Отменить добавление записи от {when}?\n\nЗапись будет удалена.",
            "DELETE" => $"Восстановить удалённую запись по состоянию на {when}?",
            _ => $"Вернуть значения полей, которые были до изменения {when}?"
        };

        if (MessageBox.Show(this, question + "\n\nДействие будет зафиксировано в журнале аудита.",
                "Восстановление версии", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes) return;

        try
        {
            Db.Call("CALL kurs.p_restore_record(@t, @id)", ("t", _table), ("id", logId));
            MessageBox.Show(this, "Версия восстановлена.", "Машина времени",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadHistory();
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Восстановление невозможно:\n" + ex.Message,
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
