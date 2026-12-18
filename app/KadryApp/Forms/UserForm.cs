using System.Data;
using KadryApp.Data;

namespace KadryApp.Forms;

/// <summary>Простой диалог ввода набора значений.</summary>
public sealed class InputDialog : Form
{
    private readonly List<TextBox> _boxes = new();

    public InputDialog(string title, string caption, params (string Label, string Value, bool Password)[] fields)
    {
        Text = title;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(460, 90 + fields.Length * 38);
        Font = new Font("Segoe UI", 9.5f);
        BackColor = Color.White;

        Controls.Add(new Label
        {
            Text = caption,
            Location = new Point(18, 14),
            Size = new Size(420, 34),
            Font = new Font("Segoe UI", 9.5f)
        });

        int y = 54;
        foreach (var (label, value, password) in fields)
        {
            Controls.Add(new Label
            {
                Text = label,
                Location = new Point(18, y + 4),
                Size = new Size(150, 22),
                TextAlign = ContentAlignment.MiddleRight
            });
            var tb = new TextBox
            {
                Location = new Point(176, y),
                Size = new Size(262, 26),
                Text = value,
                UseSystemPasswordChar = password
            };
            Controls.Add(tb);
            _boxes.Add(tb);
            y += 38;
        }

        var ok = new Button
        {
            Text = "OK",
            Location = new Point(232, y + 10),
            Size = new Size(100, 32),
            DialogResult = DialogResult.OK
        };
        var cancel = new Button
        {
            Text = "Отмена",
            Location = new Point(340, y + 10),
            Size = new Size(100, 32),
            DialogResult = DialogResult.Cancel
        };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public string this[int index] => _boxes[index].Text;
}

/// <summary>Управление учётными записями пользователей системы.</summary>
public sealed class UserForm : Form
{
    private readonly DataGridView _grid = new();
    private DataTable? _data;

    public UserForm()
    {
        Text = "Пользователи системы";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(880, 480);
        MinimumSize = new Size(720, 400);
        Font = new Font("Segoe UI", 9.5f);
        BackColor = Color.White;

        var header = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = Color.FromArgb(60, 84, 108) };
        header.Controls.Add(new Label
        {
            Text = "Учётные записи и права доступа",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(16, 12)
        });

        var tools = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = Color.FromArgb(244, 246, 248) };
        var add = new Button { Text = "Добавить пользователя", Location = new Point(12, 11), Size = new Size(180, 32) };
        add.Click += (_, _) => AddUser();
        var pwd = new Button { Text = "Изменить пароль", Location = new Point(200, 11), Size = new Size(150, 32) };
        pwd.Click += (_, _) => ChangePassword();
        var del = new Button { Text = "Удалить", Location = new Point(358, 11), Size = new Size(110, 32) };
        del.Click += (_, _) => DeleteUser();
        var close = new Button { Text = "Закрыть", Location = new Point(762, 11), Size = new Size(100, 32), DialogResult = DialogResult.Cancel };
        tools.Controls.Add(add);
        tools.Controls.Add(pwd);
        tools.Controls.Add(del);
        tools.Controls.Add(close);
        CancelButton = close;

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
        Controls.Add(_grid);
        Controls.Add(tools);
        Controls.Add(header);

        Load += (_, _) => Reload();
    }

    private void Reload()
    {
        _data = Db.Query("""
            SELECT login AS "Логин",
                   role_name AS "Роль",
                   employee_name AS "Сотрудник",
                   is_active AS "Активен",
                   to_char(created_at, 'DD.MM.YYYY HH24:MI') AS "Создан"
              FROM kurs.v_users_full ORDER BY login
            """);
        _grid.DataSource = _data;
    }

    private string? SelectedLogin() =>
        _grid.CurrentRow == null ? null : _grid.CurrentRow.Cells[0].Value?.ToString();

    private void AddUser()
    {
        using var dlg = new InputDialog("Новый пользователь",
            "Создание учётной записи. Пароль сохраняется в виде bcrypt-хеша.",
            ("Логин", "", false), ("Пароль", "", true), ("Код роли (1-3)", "3", false));
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            Db.Call("CALL kurs.p_create_user(@l, @p, @r)",
                ("l", dlg[0].Trim()), ("p", dlg[1]),
                ("r", int.TryParse(dlg[2], out var r) ? r : 3));
            Reload();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ChangePassword()
    {
        var login = SelectedLogin();
        if (login == null) return;
        using var dlg = new InputDialog("Смена пароля",
            $"Смена пароля пользователя «{login}». Требуется указать текущий пароль.",
            ("Текущий пароль", "", true), ("Новый пароль", "", true));
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            Db.Call("CALL kurs.p_change_password(@l, @o, @n)",
                ("l", login), ("o", dlg[0]), ("n", dlg[1]));
            MessageBox.Show(this, "Пароль изменён.", "Смена пароля",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void DeleteUser()
    {
        var login = SelectedLogin();
        if (login == null) return;
        if (MessageBox.Show(this, $"Удалить учётную запись «{login}»?", "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try
        {
            Db.Call("CALL kurs.p_delete_user(@l)", ("l", login));
            Reload();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}

/// <summary>Окно «О программе».</summary>
public sealed class AboutForm : Form
{
    public AboutForm()
    {
        Text = "О программе";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(560, 380);
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);

        var header = new Panel { Dock = DockStyle.Top, Height = 84, BackColor = Color.FromArgb(60, 84, 108) };
        header.Controls.Add(new Label
        {
            Text = "Кадровый учёт",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 18f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(20, 14)
        });
        header.Controls.Add(new Label
        {
            Text = "Информационная система учёта персонала предприятия",
            ForeColor = Color.FromArgb(190, 202, 214),
            AutoSize = true,
            Location = new Point(23, 50)
        });
        Controls.Add(header);

        Controls.Add(new Label
        {
            Text = "Курсовой проект по дисциплине «Базы данных»\n" +
                   "Выполнил: Куличков Александр Андреевич\n\n" +
                   "СУБД: PostgreSQL 18\n" +
                   $"Сервер: {Db.Host}:{Db.Port}\n" +
                   $"База данных: {Db.Database}\n" +
                   $"Схема: {Db.Schema}\n\n" +
                   "Технология: C# / .NET 11 / Windows Forms / Npgsql\n" +
                   "Доступ к данным: хранимые процедуры, функции, представления",
            Location = new Point(24, 102),
            Size = new Size(510, 220),
            Font = new Font("Segoe UI", 9.5f)
        });

        var ok = new Button
        {
            Text = "Закрыть",
            Location = new Point(430, 328),
            Size = new Size(100, 32),
            DialogResult = DialogResult.OK
        };
        Controls.Add(ok);
        AcceptButton = ok;
    }
}
