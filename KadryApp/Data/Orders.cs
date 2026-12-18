using System.Data;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using KadryApp.Data;

namespace KadryApp.Orders;

/// <summary>Формирование печатных форм приказов по шаблонам .docx.</summary>
public static class OrderGenerator
{
    public static readonly (string Code, string Title)[] Types =
    {
        ("hire",      "Приказ о приёме на работу"),
        ("transfer",  "Приказ о переводе"),
        ("dismissal", "Приказ об увольнении"),
        ("vacation",  "Приказ о предоставлении отпуска"),
    };

    public static string TemplatePath(string code)
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "templates");
        return Path.Combine(dir, $"prikaz_{code}.docx");
    }

    /// <summary>Заполнить шаблон значениями и сохранить результат.</summary>
    public static void Generate(string code, IDictionary<string, string> fields, string outputPath)
    {
        var template = TemplatePath(code);
        if (!File.Exists(template))
            throw new FileNotFoundException(
                "Не найден шаблон приказа: " + template +
                ". Скопируйте папку templates рядом с исполняемым файлом.", template);

        File.Copy(template, outputPath, overwrite: true);

        using (var doc = WordprocessingDocument.Open(outputPath, true))
        {
            var main = doc.MainDocumentPart!;
            var body = main.Document.Body!;

            foreach (var paragraph in body.Descendants<Paragraph>())
                ReplaceInParagraph(paragraph, fields);

            foreach (var table in body.Descendants<Table>())
                foreach (var paragraph in table.Descendants<Paragraph>())
                    ReplaceInParagraph(paragraph, fields);

            foreach (var header in main.HeaderParts)
                foreach (var paragraph in header.Header.Descendants<Paragraph>())
                    ReplaceInParagraph(paragraph, fields);

            main.Document.Save();
        }
    }

    /// <summary>
    /// Замена меток в абзаце. Word разбивает текст на несколько Run,
    /// поэтому склеиваем текст абзаца, заменяем и возвращаем результат
    /// в первый Run (остальные очищаем).
    /// </summary>
    private static void ReplaceInParagraph(Paragraph paragraph,
                                          IDictionary<string, string> fields)
    {
        var texts = paragraph.Descendants<Text>().ToList();
        if (texts.Count == 0) return;

        var joined = string.Concat(texts.Select(t => t.Text));
        if (!joined.Contains("{{", StringComparison.Ordinal)) return;

        var replaced = joined;
        foreach (var kv in fields)
            replaced = replaced.Replace("{{" + kv.Key + "}}", kv.Value ?? "", StringComparison.Ordinal);

        texts[0].Text = replaced;
        texts[0].Space = SpaceProcessingModeValues.Preserve;
        for (int i = 1; i < texts.Count; i++)
            texts[i].Text = "";
    }

    /// <summary>Собрать значения меток по сотруднику и типу приказа.</summary>
    public static Dictionary<string, string> BuildFields(int employeeId, string code,
                                                         int orderNumber, DateTime orderDate,
                                                         string? reason = null,
                                                         int? newPositionId = null,
                                                         int? newDepartmentId = null,
                                                         DateTime? vacationFrom = null,
                                                         DateTime? vacationTo = null,
                                                         string? vacationType = null)
    {
        var dt = Db.Query("""
            SELECT e.personnel_number, e.last_name, e.first_name, e.middle_name,
                   coalesce(p.name, '—')  AS position_name,
                   coalesce(d.name, '—')  AS department_name,
                   coalesce(s.salary, 0)  AS salary,
                   coalesce(h.hire_date, current_date) AS hire_date,
                   coalesce(h.rate::text, 'полная')    AS rate,
                   coalesce(h.probation_months, 0)     AS probation
              FROM kurs.employees e
              LEFT JOIN kurs.positions   p ON p.id_position = e.current_position_id
              LEFT JOIN kurs.departments d ON d.id_department = e.current_department_id
              LEFT JOIN kurs.staffing    s ON s.id_department = e.current_department_id
                                          AND s.id_position   = e.current_position_id
              LEFT JOIN LATERAL (SELECT hi.hire_date, hi.rate, hi.probation_months
                                   FROM kurs.hires hi WHERE hi.id_employee = e.id_employee
                                  ORDER BY hi.hire_date DESC LIMIT 1) h ON TRUE
             WHERE e.id_employee = @id
            """, ("id", employeeId));

        if (dt.Rows.Count == 0)
            throw new InvalidOperationException("Сотрудник не найден.");

        var r = dt.Rows[0];
        var fio = ($"{r["last_name"]} {r["first_name"]} {r["middle_name"]}")
                  .Replace("  ", " ").Trim();

        string NewPosition()
        {
            if (newPositionId == null) return r["position_name"].ToString()!;
            var o = Db.Scalar("SELECT name FROM kurs.positions WHERE id_position = @id",
                              ("id", newPositionId.Value));
            return o?.ToString() ?? "—";
        }

        string NewDepartment()
        {
            if (newDepartmentId == null) return r["department_name"].ToString()!;
            var o = Db.Scalar("SELECT name FROM kurs.departments WHERE id_department = @id",
                              ("id", newDepartmentId.Value));
            return o?.ToString() ?? "—";
        }

        decimal Salary()
        {
            if (newPositionId != null && newDepartmentId != null)
            {
                var o = Db.Scalar(
                    "SELECT salary FROM kurs.staffing WHERE id_department = @d AND id_position = @p",
                    ("d", newDepartmentId.Value), ("p", newPositionId.Value));
                if (o != null && o != DBNull.Value) return Convert.ToDecimal(o);
            }
            return Convert.ToDecimal(r["salary"]);
        }

        const string directorSql =
            "SELECT last_name || ' ' || first_name || coalesce(' ' || middle_name, '') " +
            "  FROM kurs.employees e " +
            "  JOIN kurs.positions p ON p.id_position = e.current_position_id " +
            " WHERE p.name = 'Генеральный директор' AND e.employment_status = 'работает' " +
            " LIMIT 1";
        var director = Db.Scalar(directorSql)?.ToString() ?? "_____________________";

        var fields = new Dictionary<string, string>
        {
            ["ORDER_NO"]    = orderNumber.ToString(),
            ["ORDER_DATE"]  = orderDate.ToString("dd.MM.yyyy"),
            ["FIO"]         = fio,
            ["TAB_NO"]      = r["personnel_number"].ToString()!,
            ["POSITION"]    = r["position_name"].ToString()!,
            ["DEPARTMENT"]  = r["department_name"].ToString()!,
            ["DIRECTOR"]    = director,
        };

        switch (code)
        {
            case "hire":
                fields["HIRE_DATE"]  = Db.ToDate(r["hire_date"]).ToString("dd.MM.yyyy");
                fields["SALARY"]     = Convert.ToDecimal(r["salary"]).ToString("N2");
                fields["RATE"]       = r["rate"].ToString()!;
                var prob = Convert.ToInt32(r["probation"]);
                fields["PROBATION"]  = prob > 0
                    ? $"{prob} мес."
                    : "не устанавливается";
                break;

            case "transfer":
                fields["OLD_POSITION"] = r["position_name"].ToString()!;
                fields["NEW_POSITION"] = NewPosition();
                fields["DEPARTMENT"]   = NewDepartment();
                fields["TRANSFER_DATE"] = orderDate.ToString("dd.MM.yyyy");
                fields["SALARY"]       = Salary().ToString("N2");
                fields["REASON"]       = string.IsNullOrWhiteSpace(reason)
                    ? "производственная необходимость" : reason!;
                break;

            case "dismissal":
                fields["DISMISSAL_DATE"] = orderDate.ToString("dd.MM.yyyy");
                fields["REASON"] = string.IsNullOrWhiteSpace(reason)
                    ? "по собственному желанию" : reason!;
                break;

            case "vacation":
                var from = vacationFrom ?? DateTime.Today;
                var to = vacationTo ?? DateTime.Today.AddDays(13);
                fields["VAC_FROM"] = from.ToString("dd.MM.yyyy");
                fields["VAC_TO"]   = to.ToString("dd.MM.yyyy");
                fields["VAC_DAYS"] = ((to - from).Days + 1).ToString();
                fields["VAC_TYPE"] = string.IsNullOrWhiteSpace(vacationType)
                    ? "ежегодный основной оплачиваемый" : vacationType!;
                break;
        }

        return fields;
    }
}
