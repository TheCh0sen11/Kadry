using System.Data;
using KadryApp.Data;

namespace KadryApp.Forms;

/// <summary>Карточка сотрудника: добавление, редактирование, удаление.</summary>
public sealed class EmployeeForm : Form
{
    private readonly int? _id;

    private readonly TextBox _tabNumber = new();
    private readonly TextBox _lastName = new();
    private readonly TextBox _firstName = new();
    private readonly TextBox _middleName = new();
    private readonly ComboBox _gender = new();
    private readonly DateTimePicker _birthDate = new();
    private readonly TextBox _phone = new();
    private readonly TextBox _email = new();
    private readonly ComboBox _marital = new();

    private readonly TextBox _passportSeries = new();
    private readonly TextBox _passportNumber = new();
    private readonly TextBox _passportIssued = new();
    private readonly DateTimePicker _passportDate = new();
    private readonly TextBox _inn = new();
    private readonly TextBox _snils = new();
    private readonly TextBox _address = new();
    private readonly DateTimePicker _careerStart = new();

    private readonly ComboBox _department = new();
    private readonly ComboBox _position = new();
    private readonly DateTimePicker _hireDate = new();
    private readonly ComboBox _rate = new();
    private readonly TextBox _probation = new();
    private readonly Label _statusInfo = new();
    private readonly DataGridView _educations = new();

    private DataTable? _eduTable;
    private bool _loading;
    private TabControl? _tabs;

    public EmployeeForm(int? id)
    {
        _id = id;
        Text = id == null ? "Добавление сотрудника" : "Карточка сотрудника";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(920, 680);
        MinimumSize = new Size(760, 560);
        Font = new Font("Segoe UI", 9.5f);
        BackColor = Color.White;

        var header = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Color.FromArgb(60, 84, 108) };
        var title = new Label
        {
            Text = id == null ? "Новый сотрудник" : "Сотрудник",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 13f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(18, 8)
        };
        _statusInfo.ForeColor = Color.FromArgb(200, 212, 224);
        _statusInfo.AutoSize = true;
        _statusInfo.Location = new Point(20, 34);
        _statusInfo.Font = new Font("Segoe UI", 8.5f);
        header.Controls.Add(title);
        header.Controls.Add(_statusInfo);

        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(16, 6) };
        _tabs = tabs;
        tabs.TabPages.Add(BuildPersonalTab());
        tabs.TabPages.Add(BuildDocumentsTab());
        tabs.TabPages.Add(BuildEmploymentTab());

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 58, BackColor = Color.FromArgb(244, 246, 248) };
        var save = new Button
        {
            Text = "Сохранить",
            Location = new Point(600, 12),
            Size = new Size(120, 34),
            BackColor = Color.FromArgb(60, 110, 160),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        save.FlatAppearance.BorderSize = 0;
        save.Click += (_, _) => Save();
        var cancel = new Button
        {
            Text = "Отмена",
            Location = new Point(730, 12),
            Size = new Size(120, 34),
            DialogResult = DialogResult.Cancel
        };
        bottom.Controls.Add(save);
        bottom.Controls.Add(cancel);

        Controls.Add(tabs);
        Controls.Add(header);
        Controls.Add(bottom);
        CancelButton = cancel;

        LoadDictionaries();
        if (id != null)
        {
            LoadEmployee();
            Load += (_, _) =>
            {
                if (!_loading) LoadEmployee();
            };
        }
    }

    // ------------------------------------------------------------------
    private static Label Lbl(string text, int x, int y, int w = 200) => new()
    {
        Text = text,
        Location = new Point(x, y + 4),
        Size = new Size(w, 22),
        TextAlign = ContentAlignment.MiddleRight,
        Font = new Font("Segoe UI", 9f),
        AutoEllipsis = true
    };

    private static void Place(Control parent, Control c, int x, int y, int w = 250, int h = 26)
    {
        c.Location = new Point(x, y);
        c.Size = new Size(w, h);
        parent.Controls.Add(c);
    }

    private TabPage BuildPersonalTab()
    {
        var p = new TabPage("Личные данные") { BackColor = Color.White, Padding = new Padding(10) };
        int y = 22;

        p.Controls.Add(Lbl("Табельный номер *", 10, y));
        Place(p, _tabNumber, 218, y, 250);
        p.Controls.Add(Lbl("Пол *", 496, y, 110));
        _gender.DropDownStyle = ComboBoxStyle.DropDownList;
        Place(p, _gender, 612, y, 230);
        y += 40;

        p.Controls.Add(Lbl("Фамилия *", 10, y));
        Place(p, _lastName, 218, y, 250);
        p.Controls.Add(Lbl("Имя *", 496, y, 110));
        Place(p, _firstName, 612, y, 230);
        y += 40;

        p.Controls.Add(Lbl("Отчество", 10, y));
        Place(p, _middleName, 218, y, 250);
        y += 40;

        p.Controls.Add(Lbl("Дата рождения *", 10, y));
        _birthDate.Format = DateTimePickerFormat.Custom;
        _birthDate.CustomFormat = "dd.MM.yyyy";
        Place(p, _birthDate, 218, y, 160);
        y += 40;

        p.Controls.Add(Lbl("Телефон", 10, y));
        Place(p, _phone, 218, y, 250);
        p.Controls.Add(Lbl("E-mail", 496, y, 110));
        Place(p, _email, 612, y, 230);
        y += 40;

        p.Controls.Add(Lbl("Семейное положение", 10, y));
        _marital.DropDownStyle = ComboBoxStyle.DropDownList;
        Place(p, _marital, 218, y, 250);
        y += 40;

        p.Controls.Add(Lbl("Адрес регистрации", 10, y));
        Place(p, _address, 218, y, 624);
        y += 44;

        p.Controls.Add(Lbl("Начало труд. деятельности", 10, y));
        _careerStart.Format = DateTimePickerFormat.Custom;
        _careerStart.CustomFormat = "dd.MM.yyyy";
        _careerStart.ShowCheckBox = true;
        Place(p, _careerStart, 218, y, 160);

        return p;
    }

    private TabPage BuildDocumentsTab()
    {
        var p = new TabPage("Документы") { BackColor = Color.White, Padding = new Padding(10) };
        int y = 22;

        p.Controls.Add(Lbl("Паспорт: серия", 10, y));
        Place(p, _passportSeries, 218, y, 90);
        p.Controls.Add(Lbl("номер", 320, y, 80));
        Place(p, _passportNumber, 408, y, 120);
        y += 40;

        p.Controls.Add(Lbl("Кем выдан", 10, y));
        Place(p, _passportIssued, 218, y, 624);
        y += 40;

        p.Controls.Add(Lbl("Дата выдачи", 10, y));
        _passportDate.Format = DateTimePickerFormat.Custom;
        _passportDate.CustomFormat = "dd.MM.yyyy";
        _passportDate.ShowCheckBox = true;
        Place(p, _passportDate, 218, y, 160);
        y += 40;

        p.Controls.Add(Lbl("ИНН", 10, y));
        Place(p, _inn, 218, y, 180);
        p.Controls.Add(Lbl("СНИЛС", 420, y, 90));
        Place(p, _snils, 518, y, 180);
        y += 48;

        p.Controls.Add(new Label
        {
            Text = "Персональные данные доступны только роли «Модератор» и «Администратор»;\n" +
                   "в представлении v_employees_public для роли «Пользователь» они маскируются.",
            Location = new Point(12, y + 6),
            Size = new Size(700, 50),
            ForeColor = Color.Gray,
            Font = new Font("Segoe UI", 8.5f)
        });

        return p;
    }

    private TabPage BuildEmploymentTab()
    {
        var p = new TabPage("Трудовая деятельность") { BackColor = Color.White, Padding = new Padding(10) };
        int y = 22;

        p.Controls.Add(Lbl("Отдел", 10, y));
        _department.DropDownStyle = ComboBoxStyle.DropDownList;
        Place(p, _department, 218, y, 340);
        y += 40;

        p.Controls.Add(Lbl("Должность", 10, y));
        _position.DropDownStyle = ComboBoxStyle.DropDownList;
        Place(p, _position, 218, y, 340);
        y += 40;

        p.Controls.Add(Lbl("Дата приёма", 10, y));
        _hireDate.Format = DateTimePickerFormat.Custom;
        _hireDate.CustomFormat = "dd.MM.yyyy";
        Place(p, _hireDate, 218, y, 160);
        p.Controls.Add(Lbl("Ставка", 420, y, 90));
        _rate.DropDownStyle = ComboBoxStyle.DropDownList;
        Place(p, _rate, 518, y, 180);
        y += 40;

        p.Controls.Add(Lbl("Испытательный срок", 10, y));
        Place(p, _probation, 218, y, 90);
        y += 44;

        p.Controls.Add(new Label
        {
            Text = "Образование:",
            Location = new Point(12, y),
            AutoSize = true,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold)
        });

        _educations.Location = new Point(12, y + 26);
        _educations.Size = new Size(846, 190);
        _educations.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        _educations.ReadOnly = true;
        _educations.AllowUserToAddRows = false;
        _educations.RowHeadersVisible = false;
        _educations.BackgroundColor = Color.White;
        _educations.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _educations.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(60, 84, 108);
        _educations.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _educations.EnableHeadersVisualStyles = false;
        _educations.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
        p.Controls.Add(_educations);

        return p;
    }

    // ------------------------------------------------------------------
    private void LoadDictionaries()
    {
        _gender.Items.AddRange(Db.EnumValues("gender_enum").ToArray());
        _marital.Items.AddRange(Db.EnumValues("marital_status_enum").ToArray());
        _rate.Items.AddRange(Db.EnumValues("employment_rate_enum").ToArray());
        _rate.SelectedIndex = 0;
        _gender.SelectedIndex = 0;
        _probation.Text = "3";
        _hireDate.Value = DateTime.Today;
        _birthDate.Value = new DateTime(1990, 1, 1);

        _department.DisplayMember = "name";
        _department.ValueMember = "id_department";
        _department.DataSource = Db.Query("SELECT id_department, name FROM kurs.departments ORDER BY name");
        _department.SelectedIndex = -1;

        _position.DisplayMember = "name";
        _position.ValueMember = "id_position";
        ReloadPositions();

        _department.SelectedIndexChanged += (_, _) =>
        {
            if (_loading) return;
            ReloadPositions();
        };
    }

    /// <summary>Должности, утверждённые в штатном расписании выбранного отдела.</summary>
    private void ReloadPositions(int? keep = null)
    {
        try
        {
            var dep = _department.SelectedValue;
            var dt = dep == null
                ? Db.Query("SELECT id_position, name FROM kurs.positions ORDER BY name")
                : Db.Query("""
                    SELECT s.id_position, p.name
                      FROM kurs.staffing s
                      JOIN kurs.positions p ON p.id_position = s.id_position
                     WHERE s.id_department = @d
                     ORDER BY p.name
                    """, ("d", dep));

            _position.DataSource = dt;
            _position.DisplayMember = "name";
            _position.ValueMember = "id_position";
            _position.SelectedIndex = -1;
            if (keep.HasValue) ComboHelper.Select(_position, "id_position", keep.Value);
        }
        catch
        {
            // список будет пуст — пользователь увидит сообщение при сохранении
        }
    }

    private void LoadEmployee()
    {
        var dt = Db.Query("""
            SELECT e.*, h.hire_date, h.rate, h.probation_months
              FROM kurs.employees e
              LEFT JOIN LATERAL (SELECT hi.hire_date, hi.rate, hi.probation_months
                                   FROM kurs.hires hi WHERE hi.id_employee = e.id_employee
                                  ORDER BY hi.hire_date LIMIT 1) h ON TRUE
             WHERE e.id_employee = @id
            """, ("id", _id));

        if (dt.Rows.Count == 0) return;
        var r = dt.Rows[0];

        _tabNumber.Text = r["personnel_number"].ToString();
        _tabNumber.ReadOnly = true;
        _lastName.Text = r["last_name"].ToString();
        _firstName.Text = r["first_name"].ToString();
        _middleName.Text = r["middle_name"] == DBNull.Value ? "" : r["middle_name"].ToString();
        _gender.SelectedItem = r["gender"].ToString();
        _birthDate.Value = Db.ToDate(r["birth_date"]);
        _phone.Text = r["phone"] == DBNull.Value ? "" : r["phone"].ToString();
        _email.Text = r["email"] == DBNull.Value ? "" : r["email"].ToString();
        if (r["marital_status"] != DBNull.Value)
            _marital.SelectedItem = r["marital_status"].ToString();

        _passportSeries.Text = r["passport_series"] == DBNull.Value ? "" : r["passport_series"].ToString();
        _passportNumber.Text = r["passport_number"] == DBNull.Value ? "" : r["passport_number"].ToString();
        _passportIssued.Text = r["passport_issued_by"] == DBNull.Value ? "" : r["passport_issued_by"].ToString();
        if (r["passport_issue_date"] != DBNull.Value)
        {
            _passportDate.Value = Db.ToDate(r["passport_issue_date"]);
            _passportDate.Checked = true;
        }
        _inn.Text = r["inn"] == DBNull.Value ? "" : r["inn"].ToString();
        _snils.Text = r["snils"] == DBNull.Value ? "" : r["snils"].ToString();
        _address.Text = r["registration_address"] == DBNull.Value ? "" : r["registration_address"].ToString();
        if (r["career_start_date"] != DBNull.Value)
        {
            _careerStart.Value = Db.ToDate(r["career_start_date"]);
            _careerStart.Checked = true;
        }

        _loading = true;
        if (r["current_department_id"] != DBNull.Value)
        {
            ComboHelper.Select(_department, "id_department",
                               Convert.ToInt32(r["current_department_id"]));
            ReloadPositions(r["current_position_id"] == DBNull.Value
                ? null : Convert.ToInt32(r["current_position_id"]));
        }
        _loading = false;
        if (r["hire_date"] != DBNull.Value)
        {
            _hireDate.Value = Db.ToDate(r["hire_date"]);
            _hireDate.Enabled = false;
        }
        if (r["rate"] != DBNull.Value) _rate.SelectedItem = r["rate"].ToString();
        _probation.Text = r["probation_months"] == DBNull.Value ? "0" : r["probation_months"].ToString();
        _probation.ReadOnly = true;

        _statusInfo.Text = $"Табельный номер {r["personnel_number"]}  ·  статус: {r["employment_status"]}" +
                           $"  ·  код записи: {r["id_employee"]}";
        LoadEducations();
    }

    private void LoadEducations()
    {
        _eduTable = Db.Query("""
            SELECT education_level, institution, specialty, graduation_year,
                   document_series || ' ' || document_number AS document
              FROM kurs.educations WHERE id_employee = @id ORDER BY graduation_year DESC
            """, ("id", _id));
        _educations.DataSource = _eduTable;
        if (_educations.Columns.Count >= 5)
        {
            _educations.Columns[0].HeaderText = "Уровень";
            _educations.Columns[1].HeaderText = "Учебное заведение";
            _educations.Columns[2].HeaderText = "Специальность";
            _educations.Columns[3].HeaderText = "Год";
            _educations.Columns[4].HeaderText = "Документ";
        }
    }

    // ------------------------------------------------------------------
    private void Save()
    {
        if (_lastName.Text.Trim().Length == 0 || _firstName.Text.Trim().Length == 0)
        {
            MessageBox.Show(this, "Фамилия и имя обязательны для заполнения.",
                "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            if (_id == null)
            {
                var tabNumber = int.TryParse(_tabNumber.Text.Trim(), out var tn)
                    ? tn
                    : Convert.ToInt32(Db.Scalar(
                        "SELECT coalesce(max(personnel_number), 1000) + 1 FROM kurs.employees"));

                Db.Call("""
                    CALL kurs.p_add_employee(
                        @pn, @ln, @fn, @mn, @g, @bd, @ph, @em,
                        @ps, @pnum, @inn, @snils, @addr, @ms,
                        @pos, @dep, @hd, @rate, @prob)
                    """,
                    ("pn", tabNumber),
                    ("ln", _lastName.Text.Trim()),
                    ("fn", _firstName.Text.Trim()),
                    ("mn", NullIfEmpty(_middleName.Text)),
                    ("g", _gender.SelectedItem?.ToString() ?? "М"),
                    ("bd", _birthDate.Value.Date),
                    ("ph", NullIfEmpty(_phone.Text)),
                    ("em", NullIfEmpty(_email.Text)),
                    ("ps", NullIfEmpty(_passportSeries.Text)),
                    ("pnum", NullIfEmpty(_passportNumber.Text)),
                    ("inn", NullIfEmpty(_inn.Text)),
                    ("snils", NullIfEmpty(_snils.Text)),
                    ("addr", NullIfEmpty(_address.Text)),
                    ("ms", _marital.SelectedItem?.ToString()),
                    ("pos", ComboHelper.Selected(_position, "id_position")),
                    ("dep", ComboHelper.Selected(_department, "id_department")),
                    ("hd", _hireDate.Value.Date),
                    ("rate", _rate.SelectedItem?.ToString() ?? "полная"),
                    ("prob", int.TryParse(_probation.Text, out var pr) ? pr : 0));
            }
            else
            {
                Db.Execute("""
                    UPDATE kurs.employees SET
                        last_name = @ln, first_name = @fn, middle_name = @mn,
                        gender = @g::kurs.gender_enum, birth_date = @bd,
                        phone = @ph, email = @em,
                        passport_series = @ps, passport_number = @pnum,
                        passport_issued_by = @pi,
                        passport_issue_date = @pid,
                        inn = @inn, snils = @snils,
                        registration_address = @addr,
                        marital_status = @ms::kurs.marital_status_enum,
                        career_start_date = @cs
                    WHERE id_employee = @id
                    """,
                    ("ln", _lastName.Text.Trim()),
                    ("fn", _firstName.Text.Trim()),
                    ("mn", NullIfEmpty(_middleName.Text)),
                    ("g", _gender.SelectedItem?.ToString() ?? "М"),
                    ("bd", _birthDate.Value.Date),
                    ("ph", NullIfEmpty(_phone.Text)),
                    ("em", NullIfEmpty(_email.Text)),
                    ("ps", NullIfEmpty(_passportSeries.Text)),
                    ("pnum", NullIfEmpty(_passportNumber.Text)),
                    ("pi", NullIfEmpty(_passportIssued.Text)),
                    ("pid", _passportDate.Checked ? _passportDate.Value.Date : null),
                    ("inn", NullIfEmpty(_inn.Text)),
                    ("snils", NullIfEmpty(_snils.Text)),
                    ("addr", NullIfEmpty(_address.Text)),
                    ("ms", _marital.SelectedItem?.ToString()),
                    ("cs", _careerStart.Checked ? _careerStart.Value.Date : null),
                    ("id", _id.Value));

                // изменение должности/отдела оформляется приказом о переводе
                var current = Db.Query(
                    "SELECT current_position_id, current_department_id FROM kurs.employees WHERE id_employee = @id",
                    ("id", _id));
                if (current.Rows.Count > 0)
                {
                    var oldPos = current.Rows[0]["current_position_id"];
                    var oldDep = current.Rows[0]["current_department_id"];
                    var newPos = ComboHelper.Selected(_position, "id_position");
                    var newDep = ComboHelper.Selected(_department, "id_department");

                    var changed = (newPos != null && !Equals(oldPos, newPos)) ||
                                  (newDep != null && !Equals(oldDep, newDep));
                    if (changed && newPos != null && newDep != null)
                    {
                        Db.Call("CALL kurs.p_transfer_employee(@e, @p, @d, @dt, @r)",
                            ("e", _id.Value), ("p", newPos), ("d", newDep),
                            ("dt", DateTime.Today), ("r", "Изменение в карточке сотрудника"));
                    }
                }
            }

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Не удалось сохранить данные сотрудника:\n\n" + ex.Message,
                "Ошибка сохранения", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static object? NullIfEmpty(string s) =>
        string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    public void ShotTab(int index)
    {
        if (_tabs != null && index >= 0 && index < _tabs.TabPages.Count)
            _tabs.SelectedIndex = index;
    }

    public void ShotFill()
    {
        // используется только при формировании скриншотов
        _tabNumber.Text = "1041";
        _lastName.Text = "Куличков";
        _firstName.Text = "Александр";
        _middleName.Text = "Андреевич";
        _phone.Text = "+7 (925) 123-45-67";
        _email.Text = "a.kulichkov@kadry.ru";
        _address.Text = "г. Москва, ул. Профсоюзная, д. 15, кв. 42";
    }
}
