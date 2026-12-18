using System.Data;
using KadryApp.Data;
using KadryApp.Forms;

namespace KadryApp;

/// <summary>Самопроверка ключевых сценариев без участия пользователя.</summary>
internal static class SelfTest
{
    private static int _failed;

    private static void Check(string name, bool ok, string detail = "")
    {
        Console.WriteLine($"{(ok ? "OK  " : "FAIL")} {name}{(detail.Length > 0 ? "  ->  " + detail : "")}");
        Console.Out.Flush();
        if (!ok) _failed++;
    }

    public static void Run()
    {
        try { Console.OutputEncoding = System.Text.Encoding.UTF8; }
        catch { /* не критично */ }
        try
        {
            var login = Db.Query(
                "SELECT id_user, login, role_name, id_role, id_employee, employee_name " +
                "FROM kurs.f_auth('admin', 'Admin#2026')");
            var r = login.Rows[0];
            Session.UserId = Convert.ToInt32(r["id_user"]);
            Session.Login = r["login"].ToString()!;
            Session.RoleId = Convert.ToInt32(r["id_role"]);
            Session.RoleName = r["role_name"].ToString()!;
            Session.EmployeeId = r["id_employee"] == DBNull.Value
                ? null : Convert.ToInt32(r["id_employee"]);
            Session.EmployeeName = r["employee_name"].ToString()!;
            Db.ApplySecurityContext();

            // ---------- 1. Числовые поля: точка и запятая ----------
            using (var rf = new RowEditForm("staffing", "id_staffing", 1))
            {
                var shown = rf.ProbeValue("salary");
                Check("numeric показывается с точкой",
                      shown.Contains('.'), $"значение поля: {shown}");

                rf.SetEditorText("salary", "155000,50");
                var comma = rf.ProbeValue("salary");
                Check("запятая преобразуется в точку",
                      comma == "155000.50", comma);

                rf.SetEditorText("salary", "155 000.25");
                var space = rf.ProbeValue("salary");
                Check("пробелы-разделители удаляются",
                      space == "155000.25", space);
            }

            // ---------- 1б. Выпадающие списки восстанавливают значение ----------
            var vid = Convert.ToInt32(Db.Scalar(
                "SELECT min(id_vacation) FROM kurs.vacations"));
            var expEmp = Db.Scalar(
                "SELECT id_employee FROM kurs.vacations WHERE id_vacation = @id",
                ("id", vid))!.ToString();
            var expType = Db.Scalar(
                "SELECT id_vacation_type FROM kurs.vacations WHERE id_vacation = @id",
                ("id", vid))!.ToString();

            using (var rv = new RowEditForm("vacations", "id_vacation", vid))
            {
                rv.StartPosition = FormStartPosition.Manual;
                rv.Location = new Point(0, 0);
                rv.Show();
                Application.DoEvents();
                Thread.Sleep(200);
                Application.DoEvents();

                Check("список сотрудников показывает сохранённое значение",
                      rv.ProbeValue("id_employee") == expEmp,
                      $"{rv.ProbeValue("id_employee")} вместо {expEmp}");
                Check("список видов отпуска показывает сохранённое значение",
                      rv.ProbeValue("id_vacation_type") == expType,
                      $"{rv.ProbeValue("id_vacation_type")} вместо {expType}");
                rv.Hide();
            }

            // ---------- 2. Фильтр по числовому столбцу ----------
            var dt = Db.Query("SELECT * FROM kurs.v_staffing_occupancy");
            var view = dt.DefaultView;
            var col = dt.Columns.Cast<DataColumn>()
                        .First(c => c.DataType == typeof(decimal));
            var caption = MainForm.Caption(col.ColumnName);

            using (var ff = new FilterForm(dt, ""))
            {
                ff.ShotFill(caption, 6, "155");      // «содержит»
                var expr = ff.ProbeExpression();
                bool threw = false;
                try { view.RowFilter = expr; }
                catch { threw = true; }
                Check("фильтр «содержит» по числу не падает",
                      !threw, $"{expr}; найдено строк: {(threw ? 0 : view.Count)}");
                view.RowFilter = "";

                ff.ShotFill(caption, 2, "160000");   // «больше или равно»
                var expr2 = ff.ProbeExpression();
                threw = false;
                try { view.RowFilter = expr2; }
                catch { threw = true; }
                Check("фильтр сравнения по числу работает",
                      !threw, $"{expr2}; найдено строк: {(threw ? 0 : view.Count)}");
                view.RowFilter = "";
            }

            // ---------- 3. Аудит: запись в справочник и откат ----------
            var marker = "Самопроверка " + DateTime.Now.ToString("HHmmssfff");
            var before = Convert.ToInt32(Db.Scalar("SELECT count(*) FROM kurs.audit_log"));
            Db.Execute("INSERT INTO kurs.requirements (name, description) " +
                       "VALUES (@n, 'временная запись')", ("n", marker));
            var after = Convert.ToInt32(Db.Scalar("SELECT count(*) FROM kurs.audit_log"));
            Check("INSERT в справочник пишется в журнал", after > before,
                  $"было {before}, стало {after}");

            var logged = Db.Scalar(
                "SELECT count(*) FROM kurs.audit_log " +
                "WHERE table_name='requirements' AND operation='INSERT' " +
                "AND new_data->>'name' = @n", ("n", marker));
            Check("запись аудита содержит новые значения",
                  Convert.ToInt32(logged) == 1, $"найдено: {logged}");

            Db.Execute("DELETE FROM kurs.requirements WHERE name = @n", ("n", marker));

            // ---------- 4. Журнал защищён от изменения ----------
            var idLog = Convert.ToInt64(Db.Scalar("SELECT max(id_log) FROM kurs.audit_log"));
            bool blocked = false;
            try
            {
                Db.Execute("UPDATE kurs.audit_log SET db_user='test' WHERE id_log = @id",
                           ("id", idLog));
            }
            catch { blocked = true; }
            Check("журнал аудита неизменяем", blocked);

            // ---------- 5. Составные ключи: приём на несуществующую позицию ----------
            bool fkBlocked = false;
            try
            {
                Db.Execute("UPDATE kurs.hires SET id_position = 15 WHERE id_hire = " +
                           "(SELECT min(id_hire) FROM kurs.hires)");
            }
            catch { fkBlocked = true; }
            Check("приказ нельзя перевести на неутверждённую позицию", fkBlocked);
        }
        catch (Exception ex)
        {
            Check("исключение самопроверки", false, ex.Message);
        }
        finally
        {
            Db.Close();
        }

        Console.WriteLine(_failed == 0
            ? "\nВСЕ ПРОВЕРКИ ПРОЙДЕНЫ"
            : $"\nПРОВАЛЕНО ПРОВЕРОК: {_failed}");
        Console.Out.Flush();
    }
}
