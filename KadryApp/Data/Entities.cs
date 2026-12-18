namespace KadryApp.Data;

/// <summary>Описание сущности: представление для просмотра и таблица для изменения.</summary>
public sealed record Entity(
    string Title,        // подпись в дереве
    string View,         // представление / таблица для чтения
    string Table,        // базовая таблица для изменения
    string Pk,           // первичный ключ
    string Group,        // группа дерева
    string OrderBy,      // сортировка по умолчанию
    string[] SearchCols, // столбцы для поиска
    bool ReadOnly = false // объект доступен только для просмотра
);

public static class Entities
{
    public const string GrHr = "Кадровый учёт";
    public const string GrStaff = "Штаты и структура";
    public const string GrOrders = "Приказы";
    public const string GrAdmin = "Администрирование";
    public const string GrViews = "Представления";

    public static readonly Entity[] All =
    {
        new("Сотрудники", "v_employees_full", "employees", "id_employee", GrHr,
            "last_name, first_name",
            new[] { "full_name", "tab_number", "department_name", "position_name" }),

        new("Образование", "v_educations", "educations", "id_education", GrHr,
            "full_name, graduation_year",
            new[] { "full_name", "institution", "specialty" }),

        new("Отпуска", "v_vacation_schedule", "vacations", "id_vacation", GrHr,
            "start_date DESC",
            new[] { "full_name", "department_name", "vacation_type" }),

        new("Командировки", "v_business_trips_full", "business_trips", "id_trip", GrHr,
            "start_date DESC",
            new[] { "full_name", "destination", "purpose" }),

        new("Награждения", "v_awards_full", "awards", "id_award", GrHr,
            "award_date DESC",
            new[] { "full_name", "award_type", "basis" }),

        new("Отделы", "v_departments_full", "departments", "id_department", GrStaff,
            "department_name",
            new[] { "department_name", "address", "head_full_name" }),

        new("Должности", "v_positions", "positions", "id_position", GrStaff,
            "name",
            new[] { "name", "category" }),

        new("Требования к должностям", "requirements", "requirements", "id_requirement", GrStaff,
            "name",
            new[] { "name", "description" }),

        new("Штатное расписание", "v_staffing_occupancy", "staffing", "id_staffing", GrStaff,
            "department_name, position_name",
            new[] { "department_name", "position_name" }),

        new("Вакансии", "v_vacancies_open", "vacancies", "id_vacancy", GrStaff,
            "open_date DESC",
            new[] { "department_name", "position_name", "reason_name" }),

        new("Приёмы на работу", "hires", "hires", "id_hire", GrOrders,
            "hire_date DESC",
            new[] { "order_number", "id_employee" }),

        new("Переводы", "transfers", "transfers", "id_transfer", GrOrders,
            "transfer_date DESC",
            new[] { "reason", "order_number" }),

        new("Увольнения", "dismissals", "dismissals", "id_dismissal", GrOrders,
            "dismissal_date DESC",
            new[] { "order_number", "id_employee" }),

        new("История перемещений", "v_employee_movements", "hires", "id_hire", GrOrders,
            "event_date DESC",
            new[] { "event_type", "position_name", "department_name" }, true),

        new("Пользователи", "v_users_full", "users", "id_user", GrAdmin,
            "login",
            new[] { "login", "role_name", "employee_name" }),

        new("Роли", "roles", "roles", "id_role", GrAdmin,
            "name",
            new[] { "name", "description" }),

        new("Журнал аудита", "v_audit_log", "audit_log", "id_log", GrAdmin,
            "changed_at DESC",
            new[] { "table_name", "operation", "db_user" }, true),

        new("Сводка по отделам", "v_department_report", "departments", "id_department", GrViews,
            "department_name",
            new[] { "department_name" }, true),
    };

    public static readonly string[] Groups = { GrHr, GrStaff, GrOrders, GrAdmin, GrViews };

    public static Entity? ByView(string view) =>
        All.FirstOrDefault(e => e.View == view);
}

/// <summary>Отчёт, доступный в форме отчётов.</summary>
public sealed record ReportDef(string Title, string Sql, string? ChartLabel = null,
                               string? ChartValue = null);

public static class Reports
{
    public const string SqlEmployeesByDept = """
        SELECT d.name                                AS "Отдел",
               e.personnel_number                    AS "Таб. №",
               e.last_name || ' ' || e.first_name || coalesce(' ' || e.middle_name, '')
                                                     AS "ФИО",
               p.name                                AS "Должность",
               s.salary                              AS "Оклад",
               to_char(h.hire_date, 'DD.MM.YYYY')    AS "Дата приёма",
               date_part('year', age(current_date, e.career_start_date))::int
                                                     AS "Стаж, лет"
          FROM kurs.employees e
          JOIN kurs.departments d ON d.id_department = e.current_department_id
          LEFT JOIN kurs.positions p ON p.id_position = e.current_position_id
          LEFT JOIN kurs.staffing  s ON s.id_department = e.current_department_id
                                    AND s.id_position   = e.current_position_id
          LEFT JOIN LATERAL (SELECT min(hi.hire_date) AS hire_date FROM kurs.hires hi
                              WHERE hi.id_employee = e.id_employee) h ON TRUE
         WHERE e.employment_status = 'работает'
         ORDER BY d.name, e.last_name
        """;

    public const string SqlStaffing = """
        SELECT department_name                        AS "Отдел",
               position_name                          AS "Должность",
               headcount                              AS "Штатных единиц",
               filled_count                           AS "Занято",
               vacant_count                           AS "Вакантно",
               salary                                 AS "Оклад",
               payroll_fund                           AS "Фонд оплаты"
          FROM kurs.v_staffing_occupancy
         ORDER BY department_name, position_name
        """;

    public const string SqlVacations = """
        SELECT department_name                        AS "Отдел",
               full_name                              AS "Сотрудник",
               vacation_type                          AS "Вид отпуска",
               to_char(start_date, 'DD.MM.YYYY')      AS "Начало",
               to_char(end_date,   'DD.MM.YYYY')      AS "Окончание",
               days_count                             AS "Дней"
          FROM kurs.v_vacation_schedule
         WHERE start_date >= DATE '2026-01-01'
           AND start_date <= DATE '2026-12-31'
         ORDER BY start_date
        """;

    public const string SqlVacancies = """
        SELECT department_name                        AS "Отдел",
               position_name                          AS "Должность",
               to_char(open_date, 'DD.MM.YYYY')       AS "Открыта",
               days_open                              AS "Дней открыта",
               coalesce(reason_name, '—')             AS "Причина"
          FROM kurs.v_vacancies_open
         ORDER BY days_open DESC
        """;

    public const string SqlDeptSummary = """
        SELECT department_name                        AS "Отдел",
               employees_count                        AS "Работает",
               men_count                              AS "Мужчин",
               women_count                            AS "Женщин",
               avg_age                                AS "Средний возраст",
               avg_salary                             AS "Средний оклад",
               salary_fund                            AS "Фонд оплаты"
          FROM kurs.v_department_report
         ORDER BY employees_count DESC
        """;

    public const string SqlAwards = """
        SELECT full_name                              AS "Сотрудник",
               department_name                        AS "Отдел",
               award_type                             AS "Вид поощрения",
               to_char(award_date, 'DD.MM.YYYY')      AS "Дата",
               basis                                  AS "Основание"
          FROM kurs.v_awards_full
         ORDER BY award_date DESC
        """;

    public const string SqlMovements = """
        SELECT event_date                             AS "Дата",
               event_type                             AS "Событие",
               id_employee                            AS "Код сотрудника",
               coalesce(position_name, '—')           AS "Должность",
               coalesce(department_name, '—')         AS "Отдел",
               order_info                             AS "Приказ"
          FROM kurs.v_employee_movements
         ORDER BY event_date DESC
        """;

    public static readonly ReportDef[] All =
    {
        new("Список сотрудников по отделам", SqlEmployeesByDept),
        new("Штатное расписание", SqlStaffing),
        new("График отпусков на 2026 год", SqlVacations),
        new("Открытые вакансии", SqlVacancies),
        new("Сводка по отделам (с диаграммой)", SqlDeptSummary, "Отдел", "Работает"),
        new("Награждения и поощрения", SqlAwards),
        new("Кадровые перемещения", SqlMovements),
    };
}
