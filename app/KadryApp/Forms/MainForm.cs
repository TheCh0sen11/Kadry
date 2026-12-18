using System.Data;
using System.Drawing.Printing;
using System.Text;
using KadryApp.Data;

namespace KadryApp.Forms;

/// <summary>Главная форма информационной системы.</summary>
public sealed class MainForm : Form
{
    private readonly TreeView _tree = new();
    private readonly DataGridView _grid = new();
    private readonly TextBox _search = new();
    private readonly ComboBox _searchColumn = new();
    private readonly ToolStrip _tools = new();
    private readonly StatusStrip _status = new();
    private readonly ToolStripStatusLabel _statusLeft = new();
    private readonly ToolStripStatusLabel _statusRight = new();
    private readonly ContextMenuStrip _gridMenu = new();

    private SplitContainer? _split;
    private DataTable? _table;
    private DataView? _view;
    private Entity? _entity;
    private string _filter = "";
    private string _sort = "";

    private static readonly Dictionary<string, string> Captions = new()
    {
        ["id_employee"] = "Код",
        ["tab_number"] = "Табельный номер",
        ["full_name"] = "ФИО",
        ["last_name"] = "Фамилия",
        ["first_name"] = "Имя",
        ["middle_name"] = "Отчество",
        ["gender"] = "Пол",
        ["birth_date"] = "Дата рождения",
        ["age_years"] = "Возраст",
        ["phone"] = "Телефон",
        ["email"] = "E-mail",
        ["marital_status"] = "Семейное положение",
        ["career_start_date"] = "Начало трудовой деятельности",
        ["total_experience_years"] = "Стаж, лет",
        ["employment_status"] = "Статус",
        ["department_name"] = "Отдел",
        ["position_name"] = "Должность",
        ["position_category"] = "Категория",
        ["current_salary"] = "Оклад",
        ["hire_date"] = "Дата приёма",
        ["education_count"] = "Образований",
        ["id_education"] = "Код",
        ["personnel_number"] = "Табельный номер",
        ["education_level"] = "Уровень образования",
        ["institution"] = "Учебное заведение",
        ["specialty"] = "Специальность",
        ["graduation_year"] = "Год окончания",
        ["document_series"] = "Серия документа",
        ["document_number"] = "Номер документа",
        ["id_vacation"] = "Код",
        ["id_vacation_type"] = "Вид отпуска",
        ["id_award_type"] = "Вид поощрения",
        ["id_vacancy_reason"] = "Причина открытия",
        ["id_dismissal_reason"] = "Причина увольнения",
        ["id_old_position"] = "Прежняя должность",
        ["id_new_position"] = "Новая должность",
        ["id_old_department"] = "Прежний отдел",
        ["id_new_department"] = "Новый отдел",
        ["vacation_type"] = "Вид отпуска",
        ["start_date"] = "Начало",
        ["end_date"] = "Окончание",
        ["days_count"] = "Дней",
        ["order_number"] = "№ приказа",
        ["order_date"] = "Дата приказа",
        ["current_state"] = "Состояние",
        ["id_trip"] = "Код",
        ["destination"] = "Место назначения",
        ["purpose"] = "Цель",
        ["id_award"] = "Код",
        ["award_type"] = "Вид поощрения",
        ["award_date"] = "Дата",
        ["basis"] = "Основание",
        ["id_department"] = "Код",
        ["address"] = "Адрес",
        ["note"] = "Примечание",
        ["head_full_name"] = "Руководитель",
        ["staff_count"] = "Численность",
        ["staff_places"] = "Штатных единиц",
        ["id_position"] = "Код",
        ["name"] = "Наименование",
        ["min_salary"] = "Мин. оклад",
        ["max_salary"] = "Макс. оклад",
        ["category"] = "Категория",
        ["used_in_staffing"] = "Позиций в штате",
        ["id_requirement"] = "Код",
        ["description"] = "Описание",
        ["id_staffing"] = "Код",
        ["headcount"] = "Штатных единиц",
        ["salary"] = "Оклад",
        ["approval_date"] = "Дата утверждения",
        ["filled_count"] = "Занято",
        ["vacant_count"] = "Вакантно",
        ["payroll_fund"] = "Фонд оплаты",
        ["occupied_fund"] = "Занято, руб.",
        ["id_vacancy"] = "Код",
        ["open_date"] = "Дата открытия",
        ["days_open"] = "Дней открыта",
        ["reason_name"] = "Причина",
        ["status"] = "Статус",
        ["id_hire"] = "Код",
        ["id_transfer"] = "Код",
        ["id_dismissal"] = "Код",
        ["transfer_date"] = "Дата перевода",
        ["dismissal_date"] = "Дата увольнения",
        ["reason"] = "Причина",
        ["event_date"] = "Дата",
        ["event_type"] = "Событие",
        ["order_info"] = "Приказ",
        ["id_user"] = "Код",
        ["login"] = "Логин",
        ["role_name"] = "Роль",
        ["employee_name"] = "Сотрудник",
        ["is_active"] = "Активен",
        ["created_at"] = "Создан",
        ["id_role"] = "Код",
        ["id_log"] = "Код",
        ["changed_at"] = "Время",
        ["db_user"] = "Пользователь БД",
        ["table_name"] = "Таблица",
        ["operation"] = "Операция",
        ["record_id"] = "Запись",
        ["client_addr"] = "Адрес клиента",
        ["payload"] = "Данные",
        ["employees_count"] = "Работает",
        ["men_count"] = "Мужчин",
        ["women_count"] = "Женщин",
        ["avg_age"] = "Средний возраст",
        ["avg_salary"] = "Средний оклад",
        ["salary_fund"] = "Фонд оплаты",
        ["id_employee "] = "Код",
    };

    public MainForm()
    {
        Text = "Кадровый учёт — информационная система";
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1100, 680);
        Font = new Font("Segoe UI", 9.5f);

        BuildMenu();
        BuildTools();

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            SplitterDistance = 320,
            FixedPanel = FixedPanel.Panel1,
            BackColor = Color.FromArgb(238, 241, 245)
        };
        _split = split;

        BuildTree();
        split.Panel1.Controls.Add(_tree);

        BuildRightPanel(split.Panel2);

        BuildStatus();
        BuildGridMenu();

        Controls.Add(split);
        Controls.Add(_tools);
        Controls.Add(_menu);
        Controls.Add(_status);

        _statusRight.Text = $"Пользователь: {Session.Login}  ·  Роль: {Session.RoleName}";
        _statusLeft.Text = "Выберите объект в дереве слева";

        Load += (_, _) =>
        {
            FitTreeWidth();
            SelectFirstNode();
        };
        Resize += (_, _) => FitTreeWidth();
    }

    private readonly MenuStrip _menu = new();

    // ------------------------------------------------------------------
    private void BuildMenu()
    {
        _menu.Font = new Font("Segoe UI", 9.5f);

        var file = new ToolStripMenuItem("Файл");
        file.DropDownItems.Add("Экспорт в CSV…", null, (_, _) => ExportCsv());
        file.DropDownItems.Add("Печать…", null, (_, _) => PrintGrid());
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add("Выход", null, (_, _) => Close());

        var data = new ToolStripMenuItem("Данные");
        data.DropDownItems.Add("Добавить запись", null, (_, _) => AddRow());
        data.DropDownItems.Add("Изменить запись", null, (_, _) => EditRow());
        data.DropDownItems.Add("Удалить запись", null, (_, _) => DeleteRow());
        data.DropDownItems.Add(new ToolStripSeparator());
        data.DropDownItems.Add("Обновить", null, (_, _) => Reload());
        data.DropDownItems.Add(new ToolStripSeparator());
        data.DropDownItems.Add("История изменений…", null, (_, _) => ShowHistory());
        data.DropDownItems.Add("Сформировать приказ…", null, (_, _) => ShowOrder());

        var rep = new ToolStripMenuItem("Отчёты", null, (_, _) => ShowReports());

        var adm = new ToolStripMenuItem("Администрирование");
        adm.DropDownItems.Add("Пользователи системы", null, (_, _) => ShowUsers());
        adm.DropDownItems.Add("Журнал аудита", null, (_, _) => LoadEntity("v_audit_log"));

        var tools = new ToolStripMenuItem("Сервис");
        tools.DropDownItems.Add("Кадровый пульс", null, (_, _) => ShowDashboard());
        tools.DropDownItems.Add("Поиск по базе данных", null, (_, _) => ShowSearch());
        tools.DropDownItems.Add(new ToolStripSeparator());
        tools.DropDownItems.Add("История изменений записи", null, (_, _) => ShowHistory());
        tools.DropDownItems.Add("Сформировать приказ", null, (_, _) => ShowOrder());

        var help = new ToolStripMenuItem("Справка");
        help.DropDownItems.Add("О программе", null, (_, _) => ShowAbout());

        _menu.Items.AddRange(new ToolStripItem[] { file, data, rep, adm, help });
        _menu.Dock = DockStyle.Top;
    }

    private void BuildTools()
    {
        _tools.GripStyle = ToolStripGripStyle.Hidden;
        _tools.Padding = new Padding(6, 3, 6, 3);
        _tools.ImageScalingSize = new Size(16, 16);

        _tools.Items.Add(new ToolStripButton("Добавить", null, (_, _) => AddRow()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        _tools.Items.Add(new ToolStripButton("Изменить", null, (_, _) => EditRow()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        _tools.Items.Add(new ToolStripButton("Удалить", null, (_, _) => DeleteRow()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        _tools.Items.Add(new ToolStripSeparator());
        _tools.Items.Add(new ToolStripButton("Обновить", null, (_, _) => Reload()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        _tools.Items.Add(new ToolStripButton("Фильтр…", null, (_, _) => ApplyFilter()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        _tools.Items.Add(new ToolStripButton("Отменить фильтр", null, (_, _) => ClearFilter()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        _tools.Items.Add(new ToolStripSeparator());
        _tools.Items.Add(new ToolStripButton("Отчёты", null, (_, _) => ShowReports()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        _tools.Items.Add(new ToolStripButton("Пользователи", null, (_, _) => ShowUsers()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        _tools.Items.Add(new ToolStripSeparator());
        _tools.Items.Add(new ToolStripButton("Пульс", null, (_, _) => ShowDashboard()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        _tools.Items.Add(new ToolStripButton("Поиск", null, (_, _) => ShowSearch()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        _tools.Items.Add(new ToolStripButton("История", null, (_, _) => ShowHistory()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        _tools.Items.Add(new ToolStripButton("Приказ", null, (_, _) => ShowOrder()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        _tools.Items.Add(new ToolStripSeparator());
        _tools.Items.Add(new ToolStripButton("Экспорт CSV", null, (_, _) => ExportCsv()) { DisplayStyle = ToolStripItemDisplayStyle.Text });

        foreach (ToolStripItem it in _tools.Items)
            if (it is ToolStripButton b) b.Padding = new Padding(8, 2, 8, 2);
    }

    private void BuildTree()
    {
        _tree.Dock = DockStyle.Fill;
        _tree.BorderStyle = BorderStyle.None;
        _tree.Font = new Font("Segoe UI", 10f);
        _tree.ItemHeight = 26;
        _tree.ShowLines = true;
        _tree.FullRowSelect = true;
        _tree.BackColor = Color.FromArgb(247, 249, 251);
        _tree.HideSelection = false;

        foreach (var group in Entities.Groups)
        {
            var g = new TreeNode(group) { NodeFont = new Font("Segoe UI", 10f, FontStyle.Bold) };
            foreach (var e in Entities.All.Where(x => x.Group == group))
                g.Nodes.Add(new TreeNode(e.Title) { Tag = e.View, Name = e.View });
            _tree.Nodes.Add(g);
        }
        _tree.DrawMode = TreeViewDrawMode.OwnerDrawText;
        _tree.DrawNode += (_, e) =>
        {
            e.DrawDefault = false;
            var node = e.Node!;
            var font = node.NodeFont ?? _tree.Font;
            var g = e.Graphics!;
            int h = e.Bounds.Height;
            var textRect = new Rectangle(e.Bounds.X, e.Bounds.Y,
                                         Math.Max(40, _tree.ClientSize.Width - e.Bounds.X - 6), h);
            if (node.IsSelected)
                using (var b = new SolidBrush(Color.FromArgb(51, 122, 183)))
                    g.FillRectangle(b, textRect);
            TextRenderer.DrawText(g, node.Text, font, textRect,
                node.IsSelected ? Color.White : Color.FromArgb(32, 38, 46),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        };

        _tree.AfterSelect += (_, ev) =>
        {
            if (ev.Node.Tag is string view) LoadEntity(view);
        };
    }

    private void BuildRightPanel(Control host)
    {
        var top = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = Color.FromArgb(238, 241, 245) };
        top.Controls.Add(new Label
        {
            Text = "Поиск:",
            AutoSize = true,
            Location = new Point(12, 14),
            Font = new Font("Segoe UI", 9.5f)
        });

        _searchColumn.DropDownStyle = ComboBoxStyle.DropDownList;
        _searchColumn.Location = new Point(66, 10);
        _searchColumn.Size = new Size(190, 26);
        top.Controls.Add(_searchColumn);

        _search.Location = new Point(266, 10);
        _search.Size = new Size(280, 26);
        _search.PlaceholderText = "часть текста…";
        _search.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) DoSearch(); };
        top.Controls.Add(_search);

        var btn = new Button
        {
            Text = "Найти",
            Location = new Point(556, 9),
            Size = new Size(90, 28)
        };
        btn.Click += (_, _) => DoSearch();
        top.Controls.Add(btn);

        var reset = new Button
        {
            Text = "Сброс",
            Location = new Point(652, 9),
            Size = new Size(90, 28)
        };
        reset.Click += (_, _) => { _search.Clear(); Reload(); };
        top.Controls.Add(reset);

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
        _grid.RowHeadersWidth = 28;
        _grid.BackgroundColor = Color.White;
        _grid.BorderStyle = BorderStyle.None;
        _grid.Font = new Font("Segoe UI", 9.5f);
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(60, 84, 108);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersHeight = 34;
        _grid.RowTemplate.Height = 26;
        _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditRow(); };
        _grid.MouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Right)
            {
                var hit = _grid.HitTest(e.X, e.Y);
                if (hit.RowIndex >= 0) _grid.Rows[hit.RowIndex].Selected = true;
            }
        };

        host.Controls.Add(_grid);
        host.Controls.Add(top);
    }

    private void BuildStatus()
    {
        _status.Items.Add(_statusLeft);
        _statusLeft.Spring = true;
        _statusLeft.TextAlign = ContentAlignment.MiddleLeft;
        _status.Items.Add(new ToolStripStatusLabel("  "));
        _status.Items.Add(_statusRight);
        _status.Font = new Font("Segoe UI", 9f);
    }

    private void BuildGridMenu()
    {
        _gridMenu.Items.Add("Сортировка по возрастанию", null, (_, _) => SortGrid(true));
        _gridMenu.Items.Add("Сортировка по убыванию", null, (_, _) => SortGrid(false));
        _gridMenu.Items.Add(new ToolStripSeparator());
        _gridMenu.Items.Add("Фильтрация…", null, (_, _) => ApplyFilter());
        _gridMenu.Items.Add("Отменить фильтрацию", null, (_, _) => ClearFilter());
        _gridMenu.Items.Add(new ToolStripSeparator());
        _gridMenu.Items.Add("История изменений…", null, (_, _) => ShowHistory());
        _gridMenu.Items.Add("Сформировать приказ…", null, (_, _) => ShowOrder());
        _gridMenu.Items.Add(new ToolStripSeparator());
        _gridMenu.Items.Add("Экспорт в CSV…", null, (_, _) => ExportCsv());
        _grid.ContextMenuStrip = _gridMenu;
    }

    /// <summary>Подбор ширины панели дерева по фактической ширине подписей.</summary>
    private void FitTreeWidth()
    {
        if (_split == null || _split.Width < 500) return;
        int max = 0;
        int extra = SystemInformation.VerticalScrollBarWidth + 46;
        foreach (TreeNode g in _tree.Nodes)
        {
            max = Math.Max(max, TextRenderer.MeasureText(g.Text, g.NodeFont ?? _tree.Font).Width + extra);
            foreach (TreeNode n in g.Nodes)
                max = Math.Max(max, TextRenderer.MeasureText(n.Text, _tree.Font).Width + extra + 30);
        }
        if (max <= 0) return;
        _split.SplitterDistance = Math.Clamp(max, 240, Math.Max(260, _split.Width / 2));
    }

    private void SelectFirstNode()
    {
        if (_tree.Nodes.Count > 0 && _tree.Nodes[0].Nodes.Count > 0)
            _tree.SelectedNode = _tree.Nodes[0].Nodes[0];
    }

    // ------------------------------------------------------------------
    public void LoadEntity(string view)
    {
        var ent = Entities.ByView(view);
        if (ent == null) return;
        _entity = ent;
        _filter = "";
        _sort = "";

        var node = FindNode(_tree.Nodes, view);
        if (node != null && _tree.SelectedNode != node) _tree.SelectedNode = node;

        Reload();
    }

    private static TreeNode? FindNode(TreeNodeCollection nodes, string view)
    {
        foreach (TreeNode n in nodes)
        {
            if (n.Tag as string == view) return n;
            var c = FindNode(n.Nodes, view);
            if (c != null) return c;
        }
        return null;
    }

    public void Reload()
    {
        if (_entity == null) return;
        try
        {
            var sql = $"SELECT * FROM kurs.{_entity.View} ORDER BY {_entity.OrderBy}";
            _table = Db.Query(sql);
            _view = _table.DefaultView;
            _view.Sort = _sort;
            if (!string.IsNullOrEmpty(_filter)) _view.RowFilter = _filter;

            _grid.DataSource = _view;
            ApplyCaptions();
            HideTechnicalColumns();

            _searchColumn.Items.Clear();
            int firstText = -1;
            foreach (DataColumn c in _table.Columns)
            {
                if (c.ColumnName.StartsWith("id_")) continue;
                if (firstText < 0 && c.DataType == typeof(string)) firstText = _searchColumn.Items.Count;
                _searchColumn.Items.Add(Caption(c.ColumnName));
            }
            if (_searchColumn.Items.Count > 0)
                _searchColumn.SelectedIndex = firstText >= 0 ? firstText : 0;

            _statusLeft.Text = $"Объект: {_entity.Title}   ·   записей: {_view.Count}" +
                               (string.IsNullOrEmpty(_filter) ? "" : $"   ·   фильтр: {_filter}");
            Text = $"Кадровый учёт — {_entity.Title}";
            UpdateEditAvailability();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Не удалось загрузить данные:\n" + ex.Message,
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ApplyCaptions()
    {
        if (_table == null) return;
        foreach (DataColumn c in _table.Columns)
        {
            if (_grid.Columns.Contains(c.ColumnName))
                _grid.Columns[c.ColumnName]!.HeaderText = Caption(c.ColumnName);
        }
    }

    public static string Caption(string column) =>
        Captions.TryGetValue(column, out var v) ? v : column;

    private void HideTechnicalColumns()
    {
        foreach (DataGridViewColumn c in _grid.Columns)
        {
            if (c.Name.StartsWith("id_", StringComparison.OrdinalIgnoreCase) ||
                c.Name is "payload")
                c.Visible = false;
        }
    }

    private void DoSearch()
    {
        if (_entity == null || _table == null || _view == null) return;
        var text = _search.Text.Trim();
        if (text.Length == 0) { ClearFilter(); return; }

        var column = _entity.SearchCols.Length > 0
            ? _entity.SearchCols[0]
            : _table.Columns[0].ColumnName;
        if (_searchColumn.SelectedItem != null)
        {
            var wanted = _searchColumn.SelectedItem.ToString();
            foreach (DataColumn c in _table.Columns)
                if (Caption(c.ColumnName) == wanted) { column = c.ColumnName; break; }
        }

        var isText = _table.Columns[column]?.DataType == typeof(string);
        var expr = isText ? Quote(column) : $"Convert({Quote(column)}, 'System.String')";
        _filter = $"{expr} LIKE '%{text.Replace("'", "''")}%'";
        try
        {
            _view.RowFilter = _filter;
            _statusLeft.Text = $"Объект: {_entity.Title}   ·   найдено: {_view.Count}   ·   поиск: {text}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Некорректное условие поиска: " + ex.Message,
                "Поиск", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static string Quote(string column) =>
        "[" + column.Replace("]", "]]") + "]";

    private void ApplyFilter()
    {
        if (_table == null || _view == null) return;
        using var f = new FilterForm(_table, _filter);
        if (f.ShowDialog(this) != DialogResult.OK) return;
        _filter = f.FilterExpression;
        try
        {
            _view.RowFilter = _filter;
            _statusLeft.Text = $"Объект: {_entity!.Title}   ·   записей: {_view.Count}" +
                               (string.IsNullOrEmpty(_filter) ? "" : $"   ·   фильтр: {_filter}");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Некорректное условие фильтрации: " + ex.Message,
                "Фильтрация", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ClearFilter()
    {
        _filter = "";
        if (_view != null)
        {
            _view.RowFilter = "";
            _statusLeft.Text = $"Объект: {_entity?.Title}   ·   записей: {_view.Count}";
        }
    }

    private void SortGrid(bool ascending)
    {
        if (_grid.CurrentCell == null || _view == null) return;
        var col = _grid.Columns[_grid.CurrentCell.ColumnIndex].DataPropertyName;
        _sort = Quote(col) + (ascending ? " ASC" : " DESC");
        try { _view.Sort = _sort; }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Сортировка невозможна: " + ex.Message, "Сортировка",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // ------------------------------------------------------------------
    private int? SelectedId()
    {
        if (_grid.CurrentRow == null || _entity == null) return null;
        if (!_table!.Columns.Contains(_entity.Pk)) return null;
        var v = _grid.CurrentRow.Cells[_entity.Pk].Value;
        return v == null || v == DBNull.Value ? null : Convert.ToInt32(v);
    }

    private ToolStripButton? Tool(string caption) =>
        _tools.Items.OfType<ToolStripButton>().FirstOrDefault(b => b.Text == caption);

    /// <summary>Объект доступен только для чтения (журнал, сводка, объединение).</summary>
    private bool ReadOnlyNow() => _entity?.ReadOnly == true;

    private void ShowReadOnlyInfo()
    {
        MessageBox.Show(this,
            $"Объект «{_entity?.Title}» доступен только для просмотра: " +
            "он построен на представлении и не является таблицей хранения данных.",
            "Только чтение", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void UpdateEditAvailability()
    {
        var allowed = Session.CanEdit && !ReadOnlyNow();
        foreach (var caption in new[] { "Добавить", "Изменить", "Удалить" })
            if (Tool(caption) is { } b) b.Enabled = allowed;
    }

    private void AddRow()
    {
        if (_entity == null) return;
        if (ReadOnlyNow()) { ShowReadOnlyInfo(); return; }
        if (!Session.CanEdit)
        {
            MessageBox.Show(this, "Недостаточно прав: роль «" + Session.RoleName +
                "» не позволяет изменять данные.", "Доступ запрещён",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_entity.Table == "employees")
        {
            using var f = new EmployeeForm(null);
            if (f.ShowDialog(this) == DialogResult.OK) Reload();
            return;
        }

        using var dlg = new RowEditForm(_entity.Table, _entity.Pk, null);
        if (dlg.ShowDialog(this) == DialogResult.OK) Reload();
    }

    private void EditRow()
    {
        if (_entity == null) return;
        if (ReadOnlyNow()) { ShowReadOnlyInfo(); return; }
        if (!Session.CanEdit)
        {
            MessageBox.Show(this, "Недостаточно прав для изменения данных.",
                "Доступ запрещён", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var id = SelectedId();
        if (id == null) return;

        if (_entity.Table == "employees")
        {
            using var f = new EmployeeForm(id);
            if (f.ShowDialog(this) == DialogResult.OK) Reload();
            return;
        }

        using var dlg = new RowEditForm(_entity.Table, _entity.Pk, id);
        if (dlg.ShowDialog(this) == DialogResult.OK) Reload();
    }

    private void DeleteRow()
    {
        if (_entity == null) return;
        if (ReadOnlyNow()) { ShowReadOnlyInfo(); return; }
        if (!Session.CanEdit)
        {
            MessageBox.Show(this, "Недостаточно прав для удаления данных.",
                "Доступ запрещён", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var id = SelectedId();
        if (id == null) return;

        var answer = MessageBox.Show(this,
            "Удалить выбранную запись безвозвратно?\n\n" +
            "Действие фиксируется в журнале аудита.",
            "Подтверждение удаления", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return;

        try
        {
            Db.Execute($"DELETE FROM kurs.{_entity.Table} WHERE {_entity.Pk} = @id",
                ("id", id.Value));
            Reload();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Удаление невозможно:\n" + ex.Message,
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ShowReports()
    {
        using var f = new ReportForm();
        f.ShowDialog(this);
    }

    private void ShowUsers()
    {
        using var f = new UserForm();
        f.ShowDialog(this);
        Reload();
    }

    /// <summary>Открыть объект с заданным условием отбора (из дашборда/поиска).</summary>
    public void OpenWithFilter(string view, string filter)
    {
        if (string.IsNullOrWhiteSpace(view)) return;
        var node = FindNode(_tree.Nodes, view);
        if (node != null) _tree.SelectedNode = node;
        LoadEntity(view);
        if (!string.IsNullOrWhiteSpace(filter))
        {
            try { ShotFilter(filter); }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось применить отбор: " + ex.Message,
                    "Отбор", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    private void ShowDashboard()
    {
        using var f = new DashboardForm(OpenWithFilter);
        f.ShowDialog(this);
    }

    private void ShowSearch()
    {
        using var f = new SearchForm(OpenWithFilter);
        f.ShowDialog(this);
    }

    private void ShowHistory()
    {
        if (_entity == null) return;
        var id = SelectedId();
        if (id == null)
        {
            MessageBox.Show(this, "Выберите запись в таблице.", "История изменений",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var f = new HistoryForm(_entity.Table, id.Value, _entity.Title);
        if (f.ShowDialog(this) == DialogResult.OK) Reload();
    }

    private void ShowOrder()
    {
        if (_entity == null) return;
        int? emp = _entity.Table == "employees" ? SelectedId() : null;
        using var f = new OrderDialog(emp);
        f.ShowDialog(this);
    }

    private void ShowAbout()
    {
        using var f = new AboutForm();
        f.ShowDialog(this);
    }

    // ------------------------------------------------------------------
    private void ExportCsv()
    {
        if (_table == null) return;
        using var sfd = new SaveFileDialog
        {
            Filter = "CSV (разделитель ;)|*.csv|Все файлы|*.*",
            FileName = (_entity?.Title ?? "export") + ".csv"
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        var sb = new StringBuilder();
        var cols = _table.Columns.Cast<DataColumn>().Where(c => !c.ColumnName.StartsWith("id_")).ToList();
        sb.AppendLine(string.Join(";", cols.Select(c => Caption(c.ColumnName))));
        foreach (DataRowView row in _view!)
        {
            sb.AppendLine(string.Join(";", cols.Select(c =>
            {
                var s = row[c.ColumnName]?.ToString() ?? "";
                return s.Contains(';') ? "\"" + s + "\"" : s;
            })));
        }
        File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
        MessageBox.Show(this, "Данные сохранены в файл:\n" + sfd.FileName,
            "Экспорт", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void PrintGrid()
    {
        if (_table == null) return;
        var pd = new PrintDocument();
        pd.PrintPage += (_, e) =>
        {
            var g = e.Graphics!;
            var font = new Font("Segoe UI", 8f);
            var bold = new Font("Segoe UI", 9f, FontStyle.Bold);
            float y = e.MarginBounds.Top;
            g.DrawString(_entity?.Title ?? "Отчёт", bold, Brushes.Black, e.MarginBounds.Left, y);
            y += 26;

            var cols = _table.Columns.Cast<DataColumn>()
                .Where(c => !c.ColumnName.StartsWith("id_")).ToList();
            float x = e.MarginBounds.Left;
            foreach (var c in cols)
            {
                g.DrawString(Caption(c.ColumnName), bold, Brushes.Black, x, y);
                x += 120;
            }
            y += 18;
            foreach (DataRowView row in _view!)
            {
                x = e.MarginBounds.Left;
                foreach (var c in cols)
                {
                    var s = row[c.ColumnName]?.ToString() ?? "";
                    if (s.Length > 22) s = s[..22];
                    g.DrawString(s, font, Brushes.Black, x, y);
                    x += 120;
                }
                y += 15;
                if (y > e.MarginBounds.Bottom) break;
            }
        };

        using var pd2 = new PrintPreviewDialog { Document = pd, Width = 1000, Height = 700 };
        pd2.ShowDialog(this);
    }

    // ------------------------------------------------------------------
    // Хуки для формирования скриншотов
    // ------------------------------------------------------------------
    public void ShotSelect(string view) => LoadEntity(view);

    public void ShotSearch(string text)
    {
        _search.Text = text;
        if (_searchColumn.Items.Count > 0) _searchColumn.SelectedIndex = 0;
        DoSearch();
    }

    public void ShotFilter(string expression)
    {
        _filter = expression;
        if (_view != null)
        {
            _view.RowFilter = expression;
            _statusLeft.Text = $"Объект: {_entity?.Title}   ·   записей: {_view.Count}" +
                               (string.IsNullOrEmpty(expression) ? "" : $"   ·   фильтр: {expression}");
        }
    }

    public void ShotContextMenu()
    {
        if (_grid.Rows.Count == 0) return;
        _grid.CurrentCell = _grid.Rows[2].Cells[1];
        _grid.Rows[2].Selected = true;
        var cell = _grid.GetCellDisplayRectangle(1, 2, false);
        _gridMenu.Show(_grid, new Point(cell.Left + 40, cell.Bottom));
    }

    public void ShotSort(string column, bool asc)
    {
        if (_view == null) return;
        _view.Sort = Quote(column) + (asc ? " ASC" : " DESC");
    }
}
