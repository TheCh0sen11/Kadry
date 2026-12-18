using KadryApp.Data;

namespace KadryApp.Forms;

/// <summary>Форма авторизации пользователя системы.</summary>
public sealed class LoginForm : Form
{
    private readonly TextBox _login = new();
    private readonly TextBox _password = new();
    private readonly Label _error = new();
    private readonly Button _ok = new();
    private readonly Button _cancel = new();

    public LoginForm()
    {
        Text = "Вход в систему — Кадровый учёт";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(520, 330);
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 96,
            BackColor = Color.FromArgb(45, 62, 80)
        };
        Controls.Add(header);

        header.Controls.Add(new Label
        {
            Text = "Кадровый учёт",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 20f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(24, 18)
        });
        header.Controls.Add(new Label
        {
            Text = "Информационная система учёта персонала предприятия",
            ForeColor = Color.FromArgb(185, 198, 210),
            Font = new Font("Segoe UI", 9.5f),
            AutoSize = true,
            Location = new Point(27, 56)
        });

        int y = 128;
        AddLabel("Логин:", 24, y);
        _login.Location = new Point(150, y - 3);
        _login.Size = new Size(330, 26);
        _login.Text = "admin";
        Controls.Add(_login);

        y += 46;
        AddLabel("Пароль:", 24, y);
        _password.Location = new Point(150, y - 3);
        _password.Size = new Size(330, 26);
        _password.UseSystemPasswordChar = true;
        _password.Text = "Admin#2026";
        Controls.Add(_password);

        _error.Location = new Point(24, y + 40);
        _error.Size = new Size(460, 40);
        _error.ForeColor = Color.FromArgb(178, 34, 34);
        _error.Font = new Font("Segoe UI", 9f);
        Controls.Add(_error);

        _ok.Text = "Войти";
        _ok.Location = new Point(270, 258);
        _ok.Size = new Size(100, 34);
        _ok.BackColor = Color.FromArgb(60, 110, 160);
        _ok.ForeColor = Color.White;
        _ok.FlatStyle = FlatStyle.Flat;
        _ok.FlatAppearance.BorderSize = 0;
        _ok.Click += (_, _) => TryLogin();
        Controls.Add(_ok);

        _cancel.Text = "Отмена";
        _cancel.Location = new Point(380, 258);
        _cancel.Size = new Size(100, 34);
        _cancel.DialogResult = DialogResult.Cancel;
        Controls.Add(_cancel);

        AcceptButton = _ok;
        CancelButton = _cancel;

        Controls.Add(new Label
        {
            Text = $"Сервер: {Db.Host}:{Db.Port}   ·   База: {Db.Database}   ·   Схема: {Db.Schema}",
            ForeColor = Color.Gray,
            Font = new Font("Segoe UI", 8f),
            AutoSize = true,
            Location = new Point(24, 302)
        });
    }

    private void AddLabel(string text, int x, int y) =>
        Controls.Add(new Label
        {
            Text = text,
            Location = new Point(x, y),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f)
        });

    public void TryLogin()
    {
        _error.Text = "";
        if (string.IsNullOrWhiteSpace(_login.Text))
        {
            _error.Text = "Введите логин.";
            return;
        }
        try
        {
            var dt = Db.Query(
                "SELECT id_user, login, role_name, id_role, id_employee, employee_name " +
                "FROM kurs.f_auth(@l, @p)", ("l", _login.Text.Trim()), ("p", _password.Text));

            if (dt.Rows.Count == 0)
            {
                _error.Text = "Неверный логин или пароль, либо учётная запись заблокирована.";
                return;
            }
            var r = dt.Rows[0];
            Session.UserId = Convert.ToInt32(r["id_user"]);
            Session.Login = r["login"].ToString()!;
            Session.RoleId = Convert.ToInt32(r["id_role"]);
            Session.RoleName = r["role_name"].ToString()!;
            Session.EmployeeId = r["id_employee"] == DBNull.Value
                ? null : Convert.ToInt32(r["id_employee"]);
            Session.EmployeeName = r["employee_name"].ToString()!;

            Db.ApplySecurityContext();
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            _error.Text = "Ошибка подключения: " + ex.Message;
        }
    }
}
