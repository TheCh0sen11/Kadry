using System.Drawing.Imaging;
using KadryApp.Data;
using KadryApp.Forms;
using KadryApp.Orders;

namespace KadryApp;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        if (args.Contains("--selftest"))
        {
            SelfTest.Run();
            return;
        }

        if (args.Contains("--shots"))
        {
            Shots.Run();
            return;
        }

        using var login = new LoginForm();
        if (login.ShowDialog() != DialogResult.OK) return;

        Application.Run(new MainForm());
    }
}

/// <summary>Формирование скриншотов форм для пояснительной записки.</summary>
internal static class Shots
{
    private const string OutDir = @"C:\Users\TheChosenOne\Desktop\kurs\img\app";

    private static void Log(string msg)
    {
        Console.WriteLine(msg);
        Console.Out.Flush();
    }

    private static void Shot(Form f, string name, Action<Form>? prepare = null,
                             int width = 0, int height = 0)
    {
        f.StartPosition = FormStartPosition.Manual;
        f.Location = new Point(8, 8);
        f.WindowState = FormWindowState.Normal;
        f.TopMost = true;
        f.Show();
        if (width > 0) f.ClientSize = new Size(width, height);
        Application.DoEvents();
        if (width > 0) f.ClientSize = new Size(width, height);
        prepare?.Invoke(f);
        f.Activate();
        f.BringToFront();
        Application.DoEvents();
        Thread.Sleep(450);
        Application.DoEvents();

        Directory.CreateDirectory(OutDir);
        // у стандартного окна есть невидимая рамка изменения размера —
        // срезаем её, иначе в снимок попадает рабочий стол
        var b0 = f.Bounds;
        int inset = Math.Max(4, (f.Width - f.ClientSize.Width) / 2 - 1);
        var bounds = new Rectangle(b0.Left + inset, b0.Top + inset,
                                   b0.Width - inset * 2, b0.Height - inset * 2);
        using var bmp = new Bitmap(bounds.Width, bounds.Height);
        using (var g = Graphics.FromImage(bmp))
        {
            g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
        }
        bmp.Save(Path.Combine(OutDir, name + ".png"), ImageFormat.Png);
        Log($"shot {name} {bmp.Width}x{bmp.Height}");
        f.TopMost = false;
        f.Hide();
        Application.DoEvents();
    }

    public static void Run()
    {
        // страховка: при зависании модального диалога процесс завершится сам
        var watchdog = new System.Threading.Timer(_ =>
        {
            Log("WATCHDOG: принудительное завершение");
            Environment.Exit(0);
        }, null, 150_000, System.Threading.Timeout.Infinite);
        GC.KeepAlive(watchdog);

        try
        {
            Log("== step 1: login");
            Log("== next");
            // ---- 1. Окно авторизации ---------------------------------
            using (var login = new LoginForm())
            {
                Shot(login, "01_login");
            }

            using (var loginErr = new LoginForm())
            {
                loginErr.StartPosition = FormStartPosition.Manual;
                loginErr.Location = new Point(8, 8);
                loginErr.TopMost = true;
                loginErr.Show();
                Application.DoEvents();
                var pwd = loginErr.Controls.OfType<TextBox>().LastOrDefault();
                if (pwd != null) pwd.Text = "неверный-пароль";
                loginErr.TryLogin();
                Application.DoEvents();
                Thread.Sleep(200);
                Application.DoEvents();
                var eb0 = loginErr.Bounds;
                int ei = Math.Max(4, (loginErr.Width - loginErr.ClientSize.Width) / 2 - 1);
                var eb = new Rectangle(eb0.Left + ei, eb0.Top + ei,
                                       eb0.Width - ei * 2, eb0.Height - ei * 2);
                using var bmp = new Bitmap(eb.Width, eb.Height);
                using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen(eb.Location, Point.Empty, eb.Size);
                Directory.CreateDirectory(OutDir);
                bmp.Save(Path.Combine(OutDir, "02_login_error.png"), ImageFormat.Png);
                Log("shot 02_login_error");
                loginErr.Hide();
            }

            Log("== step 2: auth");
            // ---- вход администратором --------------------------------
            var dt = Db.Query(
                "SELECT id_user, login, role_name, id_role, id_employee, employee_name " +
                "FROM kurs.f_auth('admin', 'Admin#2026')");
            var r = dt.Rows[0];
            Session.UserId = Convert.ToInt32(r["id_user"]);
            Session.Login = r["login"].ToString()!;
            Session.RoleId = Convert.ToInt32(r["id_role"]);
            Session.RoleName = r["role_name"].ToString()!;
            Session.EmployeeId = r["id_employee"] == DBNull.Value ? null : Convert.ToInt32(r["id_employee"]);
            Session.EmployeeName = r["employee_name"].ToString()!;
            Db.ApplySecurityContext();

            Log("== next");
            // ---- 2. Главное окно: сотрудники -------------------------
            using (var main = new MainForm())
            {
                main.WindowState = FormWindowState.Normal;
                Shot(main, "03_main_employees", m =>
                {
                    ((MainForm)m).ShotSelect("v_employees_full");
                }, 1420, 860);
            }

            Log("== next");
            // ---- 3. Поиск --------------------------------------------
            using (var main = new MainForm())
            {
                main.WindowState = FormWindowState.Normal;
                Shot(main, "04_main_search", m =>
                {
                    var mf = (MainForm)m;
                    mf.ShotSelect("v_employees_full");
                    mf.ShotSearch("Иван");
                }, 1420, 860);
            }

            Log("== next");
            // ---- 4. Фильтрация ---------------------------------------
            using (var main = new MainForm())
            {
                main.WindowState = FormWindowState.Normal;
                Shot(main, "05_main_filter", m =>
                {
                    var mf = (MainForm)m;
                    mf.ShotSelect("v_employees_full");
                    mf.ShotFilter("[department_name] = 'IT-отдел'");
                }, 1420, 860);
            }

            Log("== next");
            // ---- 5. Штатное расписание -------------------------------
            using (var main = new MainForm())
            {
                main.WindowState = FormWindowState.Normal;
                Shot(main, "06_main_staffing", m =>
                {
                    ((MainForm)m).ShotSelect("v_staffing_occupancy");
                }, 1420, 860);
            }

            Log("== next");
            // ---- 6. Отпуска ------------------------------------------
            using (var main = new MainForm())
            {
                main.WindowState = FormWindowState.Normal;
                Shot(main, "07_main_vacations", m =>
                {
                    ((MainForm)m).ShotSelect("v_vacation_schedule");
                }, 1420, 860);
            }

            Log("== next");
            // ---- 7. Журнал аудита ------------------------------------
            using (var main = new MainForm())
            {
                main.WindowState = FormWindowState.Normal;
                Shot(main, "08_main_audit", m =>
                {
                    ((MainForm)m).ShotSelect("v_audit_log");
                }, 1420, 860);
            }

            Log("== next");
            // ---- 8. Карточка нового сотрудника -----------------------
            using (var emp = new EmployeeForm(null))
            {
                Shot(emp, "09_employee_new", f =>
                {
                    var e = (EmployeeForm)f;
                    e.ShotFill();
                    e.ShotTab(0);
                });
            }

            Log("== next");
            // ---- 9. Карточка сотрудника: трудовая деятельность --------
            using (var emp = new EmployeeForm(1))
            {
                Shot(emp, "10_employee_employment", f =>
                {
                    ((EmployeeForm)f).ShotTab(2);
                });
            }

            Log("== next");
            // ---- 10. Форма фильтрации --------------------------------
            using (var main = new MainForm())
            {
                main.WindowState = FormWindowState.Normal;
                main.Show();
                Application.DoEvents();
                main.ShotSelect("v_employees_full");
                Application.DoEvents();
                var table = Db.Query("SELECT * FROM kurs.v_employees_full");
                using var filter = new FilterForm(table, "");
                Shot(filter, "11_filter", f =>
                {
                    ((FilterForm)f).ShotFill("department_name", 0, "IT-отдел");
                });
                main.Hide();
            }

            Log("== next");
            // ---- 11. Отчёт со сводкой и диаграммой --------------------
            using (var rep = new ReportForm())
            {
                Shot(rep, "12_report_department", f =>
                {
                    ((ReportForm)f).ShotSelect(4);
                }, 1320, 780);
            }

            Log("== next");
            // ---- 12. Отчёт «График отпусков» --------------------------
            using (var rep = new ReportForm())
            {
                Shot(rep, "13_report_vacations", f =>
                {
                    ((ReportForm)f).ShotSelect(2);
                }, 1320, 780);
            }

            Log("== next");
            // ---- 13. Пользователи системы -----------------------------
            using (var usr = new UserForm())
            {
                Shot(usr, "14_users", null, 880, 480);
            }

            Log("== next");
            // ---- 14. Универсальная форма редактирования ---------------
            using (var row = new RowEditForm("positions", "id_position", null))
            {
                Shot(row, "16_rowedit_new");
            }

            // ---- 15. Контекстное меню таблицы -------------------------
            using (var main = new MainForm())
            {
                main.WindowState = FormWindowState.Normal;
                Shot(main, "17_context_menu", m =>
                {
                    var mf = (MainForm)m;
                    mf.ShotSelect("v_employees_full");
                    mf.ShotContextMenu();
                }, 1420, 860);
            }

            // ---- 16. Кадровый пульс (дашборд) ------------------------
            using (var dash = new DashboardForm())
            {
                Shot(dash, "18_dashboard", null, 1100, 720);
            }

            // ---- 17. История изменений записи -------------------------
            var curPhone = Db.Scalar("SELECT phone FROM kurs.employees WHERE id_employee = 1")?.ToString();
            var newPhone = curPhone == "+7 (925) 123-45-67" ? "+7 (925) 123-45-68" : "+7 (925) 123-45-67";
            Db.Execute("UPDATE kurs.employees SET phone = @p WHERE id_employee = 1", ("p", newPhone));
            Db.Execute("UPDATE kurs.employees SET email = @p WHERE id_employee = 3",
                       ("p", "d.ivanov" + DateTime.Now.Second + "@kadry.ru"));
            Db.Execute("UPDATE kurs.positions SET max_salary = 165000 WHERE id_position = 7");
            using (var hist = new HistoryForm("employees", 1, "Сотрудники"))
            {
                Shot(hist, "19_history", null, 980, 640);
            }

            // ---- 18. Единый поиск по базе -----------------------------
            using (var search = new SearchForm())
            {
                Shot(search, "20_global_search", f =>
                {
                    ((SearchForm)f).ShotQuery("инженер");
                }, 980, 600);
            }

            // ---- 19. Печатная форма приказа ---------------------------
            using (var order = new OrderDialog(1))
            {
                Shot(order, "21_order_dialog", f =>
                {
                    ((OrderDialog)f).ShotSetup("transfer", "Производственная необходимость");
                });
            }

            // ---- 20. Сформированный приказ (проверка шаблона) ---------
            Directory.CreateDirectory(OutDir);
            foreach (var codeType in new[] { "hire", "transfer", "dismissal", "vacation" })
            {
                try
                {
                    var docPath = Path.Combine(OutDir, $"prikaz_{codeType}.docx");
                    var fields = OrderGenerator.BuildFields(
                        1, codeType, 1234, new DateTime(2026, 12, 17),
                        reason: "Производственная необходимость",
                        newPositionId: 2, newDepartmentId: 7,
                        vacationFrom: new DateTime(2027, 1, 12),
                        vacationTo: new DateTime(2027, 1, 25),
                        vacationType: "ежегодный основной оплачиваемый");
                    OrderGenerator.Generate(codeType, fields, docPath);
                    Log("order generated: " + codeType);
                }
                catch (Exception ex)
                {
                    Log("ORDER FAILED " + codeType + ": " + ex.Message);
                }
            }

            // ---- 21. О программе --------------------------------------
            using (var about = new AboutForm())
            {
                Shot(about, "15_about");
            }
        }
        catch (Exception ex)
        {
            Log("SHOTS FAILED: " + ex);
        }
        finally
        {
            Db.Close();
        }
    }
}
