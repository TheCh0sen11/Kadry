-- =====================================================================
--  Курсовой проект: информационная система «Кадровый учёт»
--  Скрипт 5. Представления базы данных (листинг Б.2)
--  Включает: выборки, проекции, агрегаты и представление,
--  для которого определены ПРАВИЛА (RULES) INSERT/UPDATE/DELETE.
-- =====================================================================
SET search_path TO kurs, public;

-- ---------------------------------------------------------------------
-- 1. v_employees_full — полная карточка сотрудника.
--    Назначение: единый источник данных о сотруднике для главной формы
--    приложения (ФИО, отдел, должность, стаж, статус) без повторной
--    сборки соединений в коде приложения.
-- ---------------------------------------------------------------------
CREATE OR REPLACE VIEW kurs.v_employees_full AS
SELECT e.id_employee,
       e.personnel_number                          AS tab_number,
       e.last_name || ' ' || e.first_name ||
           coalesce(' ' || e.middle_name, '')      AS full_name,
       e.last_name, e.first_name, e.middle_name,
       e.gender, e.birth_date,
       date_part('year', age(e.birth_date))::int   AS age_years,
       e.phone, e.email, e.marital_status,
       e.career_start_date,
       date_part('year', age(current_date, e.career_start_date))::int
                                                   AS total_experience_years,
       e.employment_status,
       d.id_department, d.name                     AS department_name,
       p.id_position,  p.name                      AS position_name,
       p.category                                  AS position_category,
       s.salary                                    AS current_salary,
       h.hire_date,
       (SELECT count(*) FROM kurs.educations ed
         WHERE ed.id_employee = e.id_employee)     AS education_count
FROM kurs.employees e
LEFT JOIN kurs.departments d ON d.id_department = e.current_department_id
LEFT JOIN kurs.positions   p ON p.id_position   = e.current_position_id
LEFT JOIN kurs.staffing    s ON s.id_department = e.current_department_id
                            AND s.id_position   = e.current_position_id
LEFT JOIN LATERAL (SELECT min(hi.hire_date) AS hire_date
                     FROM kurs.hires hi
                    WHERE hi.id_employee = e.id_employee) h ON TRUE;

COMMENT ON VIEW kurs.v_employees_full IS
    'Полная карточка сотрудника: ФИО, возраст, стаж, отдел, должность, оклад';

-- ---------------------------------------------------------------------
-- 2. v_employees_public — проекция, скрывающая персональные данные.
--    Назначение: представление для роли «Пользователь»; из выборки
--    исключены паспортные данные, ИНН, СНИЛС и адрес регистрации,
--    телефон и e-mail маскируются.
-- ---------------------------------------------------------------------
CREATE OR REPLACE VIEW kurs.v_employees_public
WITH (security_barrier = true) AS
SELECT e.id_employee,
       e.personnel_number,
       e.last_name || ' ' || e.first_name ||
           coalesce(' ' || e.middle_name, '')  AS full_name,
       e.gender,
       date_part('year', age(e.birth_date))::int AS age_years,
       CASE WHEN e.phone IS NOT NULL
            THEN overlay(e.phone placing '***' from 1 for 7) END AS phone_masked,
       CASE WHEN e.email IS NOT NULL
            THEN overlay(e.email placing '***' from 1 for position('@' in e.email) - 1) END
                                               AS email_masked,
       e.employment_status,
       d.name AS department_name,
       p.name AS position_name
FROM kurs.employees e
LEFT JOIN kurs.departments d ON d.id_department = e.current_department_id
LEFT JOIN kurs.positions   p ON p.id_position   = e.current_position_id;

COMMENT ON VIEW kurs.v_employees_public IS
    'Проекция без персональных данных (паспорт, ИНН, СНИЛС, адрес) для роли «Пользователь»';

-- ---------------------------------------------------------------------
-- 3. v_departments_full — отдел с местонахождением, руководителем
--    и численностью. Назначение: справочник подразделений.
-- ---------------------------------------------------------------------
CREATE OR REPLACE VIEW kurs.v_departments_full AS
SELECT d.id_department,
       d.name              AS department_name,
       d.phone,
       l.address,
       l.note,
       d.head_employee_id,
       he.last_name || ' ' || he.first_name || coalesce(' ' || he.middle_name, '')
                           AS head_full_name,
       (SELECT count(*) FROM kurs.employees e
         WHERE e.current_department_id = d.id_department
           AND e.employment_status = 'работает')          AS staff_count,
       (SELECT coalesce(sum(st.headcount), 0) FROM kurs.staffing st
         WHERE st.id_department = d.id_department)        AS staff_places
FROM kurs.departments d
JOIN kurs.locations l ON l.id_location = d.id_location
LEFT JOIN kurs.employees he ON he.id_employee = d.head_employee_id;

COMMENT ON VIEW kurs.v_departments_full IS
    'Отделы: адрес, руководитель, фактическая численность и штатные единицы';

-- ---------------------------------------------------------------------
-- 4. v_positions — простое представление-проекция.
--    Для него явно заданы правила INSERT/UPDATE/DELETE (см. ниже),
--    что позволяет изменять данные через представление.
-- ---------------------------------------------------------------------
CREATE OR REPLACE VIEW kurs.v_positions AS
SELECT p.id_position,
       p.name,
       p.min_salary,
       p.max_salary,
       p.category,
       (SELECT count(*) FROM kurs.staffing s
         WHERE s.id_position = p.id_position) AS used_in_staffing
FROM kurs.positions p;

COMMENT ON VIEW kurs.v_positions IS
    'Должности с числом штатных позиций; изменяемое представление (RULES)';

-- ---- Правила для v_positions ----------------------------------------
-- SELECT: правило не требуется — представление само является запросом.
-- INSERT: строка добавляется в базовую таблицу positions.
CREATE OR REPLACE RULE r_v_positions_insert AS
    ON INSERT TO kurs.v_positions
    DO INSTEAD
       INSERT INTO kurs.positions (name, min_salary, max_salary, category)
       VALUES (NEW.name, NEW.min_salary, NEW.max_salary, NEW.category);

-- UPDATE: изменение наименования и границ оклада в базовой таблице.
CREATE OR REPLACE RULE r_v_positions_update AS
    ON UPDATE TO kurs.v_positions
    DO INSTEAD
       UPDATE kurs.positions
          SET name       = NEW.name,
              min_salary = NEW.min_salary,
              max_salary = NEW.max_salary,
              category   = NEW.category
        WHERE id_position = OLD.id_position;

-- DELETE: удаление должности, если она не используется в штатном
-- расписании (иначе внешний ключ не позволит удаление).
CREATE OR REPLACE RULE r_v_positions_delete AS
    ON DELETE TO kurs.v_positions
    DO INSTEAD
       DELETE FROM kurs.positions
        WHERE id_position = OLD.id_position;

-- ---------------------------------------------------------------------
-- 5. v_vacancies_open — открытые вакансии с расшифровкой справочников.
--    Назначение: отчёт «Открытые вакансии» и контроль закрытия.
-- ---------------------------------------------------------------------
CREATE OR REPLACE VIEW kurs.v_vacancies_open AS
SELECT v.id_vacancy,
       d.name  AS department_name,
       p.name  AS position_name,
       v.open_date,
       current_date - v.open_date          AS days_open,
       vr.name AS reason_name,
       v.status
FROM kurs.vacancies v
JOIN kurs.departments d  ON d.id_department = v.id_department
JOIN kurs.positions   p  ON p.id_position   = v.id_position
LEFT JOIN kurs.vacancy_reasons vr ON vr.id_vacancy_reason = v.id_vacancy_reason
WHERE v.status = 'открыта';

COMMENT ON VIEW kurs.v_vacancies_open IS
    'Открытые вакансии с отделом, должностью, причиной и числом дней «в открытом виде»';

-- ---------------------------------------------------------------------
-- 6. v_staffing_occupancy — занятость штатных единиц.
--    Назначение: отчёт «Штатное расписание» с расчётом вакантных мест.
-- ---------------------------------------------------------------------
CREATE OR REPLACE VIEW kurs.v_staffing_occupancy AS
SELECT s.id_staffing,
       d.name  AS department_name,
       p.name  AS position_name,
       s.headcount,
       s.salary,
       s.approval_date,
       coalesce(occ.filled, 0)                    AS filled_count,
       s.headcount - coalesce(occ.filled, 0)      AS vacant_count,
       round(s.salary * s.headcount, 2)           AS payroll_fund,
       round(s.salary * coalesce(occ.filled, 0), 2) AS occupied_fund
FROM kurs.staffing s
JOIN kurs.departments d ON d.id_department = s.id_department
JOIN kurs.positions   p ON p.id_position   = s.id_position
LEFT JOIN LATERAL (
    SELECT count(*) AS filled
      FROM kurs.employees e
     WHERE e.current_department_id = s.id_department
       AND e.current_position_id   = s.id_position
       AND e.employment_status = 'работает') occ ON TRUE;

COMMENT ON VIEW kurs.v_staffing_occupancy IS
    'Штатное расписание: занятые и вакантные единицы, фонд оплаты труда';

-- ---------------------------------------------------------------------
-- 7. v_vacation_schedule — график отпусков.
--    Назначение: отчёт «График отпусков» и контроль пересечений.
-- ---------------------------------------------------------------------
CREATE OR REPLACE VIEW kurs.v_vacation_schedule AS
SELECT v.id_vacation,
       e.personnel_number,
       e.last_name || ' ' || e.first_name || coalesce(' ' || e.middle_name, '')
                                AS full_name,
       d.name                   AS department_name,
       vt.name                  AS vacation_type,
       v.start_date, v.end_date, v.days_count,
       v.order_number, v.order_date,
       CASE WHEN current_date BETWEEN v.start_date AND v.end_date
            THEN 'в отпуске сейчас' ELSE '' END AS current_state
FROM kurs.vacations v
JOIN kurs.employees e      ON e.id_employee = v.id_employee
JOIN kurs.vacation_types vt ON vt.id_vacation_type = v.id_vacation_type
LEFT JOIN kurs.departments d ON d.id_department = e.current_department_id;

COMMENT ON VIEW kurs.v_vacation_schedule IS
    'График отпусков с расшифровкой вида отпуска и отметкой текущего статуса';

-- ---------------------------------------------------------------------
-- 8. v_employee_movements — история кадровых перемещений.
--    Назначение: «личная карточка» — объединение приёмов, переводов
--    и увольнений в единую хронологию (UNION ALL).
-- ---------------------------------------------------------------------
CREATE OR REPLACE VIEW kurs.v_employee_movements AS
SELECT h.id_employee,
       h.hire_date AS event_date,
       'Приём на работу'::varchar(30) AS event_type,
       p.name AS position_name,
       d.name AS department_name,
       h.order_number,
       'Приказ № ' || h.order_number || ' от ' || to_char(h.order_date, 'DD.MM.YYYY')
                                  AS order_info
FROM kurs.hires h
JOIN kurs.positions p   ON p.id_position = h.id_position
JOIN kurs.departments d ON d.id_department = h.id_department
UNION ALL
SELECT t.id_employee, t.transfer_date, 'Перевод'::varchar(30),
       pn.name, dn.name, t.order_number,
       'Приказ № ' || t.order_number || ' от ' || to_char(t.order_date, 'DD.MM.YYYY')
FROM kurs.transfers t
JOIN kurs.positions pn   ON pn.id_position = t.id_new_position
JOIN kurs.departments dn ON dn.id_department = t.id_new_department
UNION ALL
SELECT ds.id_employee, ds.dismissal_date, 'Увольнение'::varchar(30),
       NULL, NULL, ds.order_number,
       'Приказ № ' || ds.order_number || ' от ' || to_char(ds.order_date, 'DD.MM.YYYY')
FROM kurs.dismissals ds;

COMMENT ON VIEW kurs.v_employee_movements IS
    'Хронология кадровых событий: приёмы, переводы, увольнения';

-- ---------------------------------------------------------------------
-- 9. v_department_report — сводный отчёт по отделам.
--    Назначение: аналитика численности, среднего оклада и стажа.
-- ---------------------------------------------------------------------
CREATE OR REPLACE VIEW kurs.v_department_report AS
SELECT d.id_department,
       d.name                                        AS department_name,
       count(e.id_employee)                          AS employees_count,
       count(*) FILTER (WHERE e.gender = 'М')        AS men_count,
       count(*) FILTER (WHERE e.gender = 'Ж')        AS women_count,
       coalesce(round(avg(e_age.age)::numeric, 1), 0)  AS avg_age,
       coalesce(round(avg(s.salary), 2), 0)          AS avg_salary,
       coalesce(sum(s.salary), 0)                    AS salary_fund
FROM kurs.departments d
LEFT JOIN kurs.employees e
       ON e.current_department_id = d.id_department
      AND e.employment_status = 'работает'
LEFT JOIN LATERAL (SELECT date_part('year', age(e.birth_date)) AS age) e_age ON TRUE
LEFT JOIN kurs.staffing s
       ON s.id_department = d.id_department
      AND s.id_position   = e.current_position_id
GROUP BY d.id_department, d.name;

COMMENT ON VIEW kurs.v_department_report IS
    'Сводный отчёт по отделам: численность, половой состав, средний возраст и оклад';

-- ---------------------------------------------------------------------
-- 10. v_awards_full — награждения с расшифровкой.
-- ---------------------------------------------------------------------
CREATE OR REPLACE VIEW kurs.v_awards_full AS
SELECT a.id_award,
       e.personnel_number,
       e.last_name || ' ' || e.first_name || coalesce(' ' || e.middle_name, '')
                             AS full_name,
       d.name                AS department_name,
       at.name               AS award_type,
       a.award_date,
       a.basis,
       a.order_number
FROM kurs.awards a
JOIN kurs.employees   e  ON e.id_employee = a.id_employee
JOIN kurs.award_types at ON at.id_award_type = a.id_award_type
LEFT JOIN kurs.departments d ON d.id_department = e.current_department_id;

COMMENT ON VIEW kurs.v_awards_full IS 'Награждения и поощрения сотрудников';

-- ---------------------------------------------------------------------
-- 11. v_business_trips_full — командировки с расшифровкой.
-- ---------------------------------------------------------------------
CREATE OR REPLACE VIEW kurs.v_business_trips_full AS
SELECT t.id_trip,
       e.personnel_number,
       e.last_name || ' ' || e.first_name || coalesce(' ' || e.middle_name, '')
                             AS full_name,
       d.name                AS department_name,
       t.start_date, t.end_date,
       (t.end_date - t.start_date) + 1 AS days_count,
       t.destination, t.purpose,
       t.order_number, t.order_date
FROM kurs.business_trips t
JOIN kurs.employees e ON e.id_employee = t.id_employee
LEFT JOIN kurs.departments d ON d.id_department = e.current_department_id;

COMMENT ON VIEW kurs.v_business_trips_full IS 'Командировки сотрудников с расшифровкой';

-- ---------------------------------------------------------------------
-- 12. v_educations — образование сотрудников с расшифровкой.
-- ---------------------------------------------------------------------
CREATE OR REPLACE VIEW kurs.v_educations AS
SELECT ed.id_education,
       ed.id_employee,
       e.personnel_number,
       e.last_name || ' ' || e.first_name || coalesce(' ' || e.middle_name, '')
                             AS full_name,
       ed.education_level,
       ed.institution,
       ed.specialty,
       ed.graduation_year,
       ed.document_series,
       ed.document_number
FROM kurs.educations ed
JOIN kurs.employees e ON e.id_employee = ed.id_employee;

COMMENT ON VIEW kurs.v_educations IS 'Образование сотрудников';

-- ---------------------------------------------------------------------
-- 13. v_users_full — учётные записи с ролью и сотрудником.
-- ---------------------------------------------------------------------
CREATE OR REPLACE VIEW kurs.v_users_full AS
SELECT u.id_user,
       u.login,
       r.name  AS role_name,
       u.id_role,
       u.id_employee,
       coalesce(e.last_name || ' ' || e.first_name || coalesce(' ' || e.middle_name, ''),
                '—')       AS employee_name,
       u.is_active,
       u.created_at
FROM kurs.users u
JOIN kurs.roles r     ON r.id_role = u.id_role
LEFT JOIN kurs.employees e ON e.id_employee = u.id_employee;

COMMENT ON VIEW kurs.v_users_full IS 'Пользователи системы с ролью и привязкой к сотруднику';

-- ---------------------------------------------------------------------
-- 14. v_audit_log — читаемый журнал аудита.
-- ---------------------------------------------------------------------
CREATE OR REPLACE VIEW kurs.v_audit_log AS
SELECT a.id_log,
       a.changed_at,
       a.db_user,
       a.table_name,
       a.operation,
       a.record_id,
       a.client_addr,
       left(coalesce(a.new_data::text, a.old_data::text), 120) AS payload
FROM kurs.audit_log a;

COMMENT ON VIEW kurs.v_audit_log IS 'Журнал изменений данных (аудит)';

-- =====================================================================
--  ДОПОЛНИТЕЛЬНЫЕ ПРЕДСТАВЛЕНИЯ (раздел 4 — функции приложения)
-- =====================================================================

-- ---------------------------------------------------------------------
-- 15. v_kpi — ключевые показатели для главного экрана «Кадровый пульс».
-- ---------------------------------------------------------------------
CREATE OR REPLACE VIEW kurs.v_kpi AS
SELECT (SELECT count(*) FROM kurs.employees WHERE employment_status = 'работает') AS active_employees,
       (SELECT count(*) FROM kurs.employees WHERE employment_status = 'уволен')    AS dismissed_employees,
       (SELECT count(*) FROM kurs.departments)                                    AS departments,
       (SELECT count(*) FROM kurs.positions)                                      AS positions,
       (SELECT count(*) FROM kurs.vacancies WHERE status = 'открыта')             AS open_vacancies,
       (SELECT coalesce(sum(headcount - coalesce(filled_count, 0)), 0)
          FROM kurs.v_staffing_occupancy)                                         AS vacant_units,
       (SELECT round(avg(date_part('year', age(birth_date))))::int
          FROM kurs.employees WHERE employment_status = 'работает')               AS avg_age,
       (SELECT coalesce(sum(salary * headcount), 0) FROM kurs.staffing)           AS payroll_fund,
       (SELECT coalesce(round(avg(salary), 2), 0) FROM kurs.staffing)             AS avg_salary,
       (SELECT count(*) FROM kurs.hires
         WHERE hire_date > current_date - INTERVAL '365 days')                    AS hires_12m,
       (SELECT count(*) FROM kurs.dismissals
         WHERE dismissal_date > current_date - INTERVAL '365 days')               AS dismissals_12m,
       (SELECT coalesce(round(100.0 * d.dismissed / nullif(e.total, 0), 1), 0)
          FROM (SELECT count(*) AS dismissed FROM kurs.dismissals
                 WHERE dismissal_date > current_date - INTERVAL '365 days') d,
               (SELECT count(*) AS total FROM kurs.employees) e)                 AS turnover_pct;

COMMENT ON VIEW kurs.v_kpi IS
    'Ключевые показатели кадровой службы для главного экрана приложения';

-- ---------------------------------------------------------------------
-- 16. v_hr_alerts — лента событий «требует внимания».
--   Каждая строка — конкретная ситуация, требующая реакции кадровика.
--   target_view / target_filter позволяют приложению открыть
--   соответствующий список одним щелчком.
-- ---------------------------------------------------------------------
CREATE OR REPLACE VIEW kurs.v_hr_alerts AS

-- 1. Истекает испытательный срок (ближайшие 14 дней)
SELECT 'probation'::text                       AS alert_code,
       'warning'::kurs.alert_severity_enum      AS severity,
       e.id_employee                            AS subject_id,
       e.last_name || ' ' || e.first_name || coalesce(' ' || e.middle_name, '')
                                                AS subject,
       'Испытательный срок истекает ' ||
           to_char((h.hire_date + make_interval(months => h.probation_months))::date,
                   'DD.MM.YYYY')                AS message,
       (h.hire_date + make_interval(months => h.probation_months))::date
                                                AS due_date,
       'v_employees_full'::text                 AS target_view,
       'id_employee = ' || e.id_employee        AS target_filter
  FROM kurs.employees e
  JOIN kurs.hires h ON h.id_employee = e.id_employee
 WHERE e.employment_status = 'работает'
   AND h.probation_months > 0
   AND h.hire_date = (SELECT max(x.hire_date) FROM kurs.hires x
                       WHERE x.id_employee = e.id_employee)
   AND (h.hire_date + make_interval(months => h.probation_months))::date
       BETWEEN current_date AND current_date + 14

UNION ALL
-- 2. Отпуск длительностью более 28 дней подряд
SELECT 'long_vacation',
       'notice'::kurs.alert_severity_enum,
       e.id_employee,
       e.last_name || ' ' || e.first_name,
       'Отпуск ' || v.days_count || ' дн. (с ' || to_char(v.start_date, 'DD.MM.YYYY') || ')',
       v.end_date,
       'v_vacation_schedule',
       'id_vacation = ' || v.id_vacation
  FROM kurs.vacations v
  JOIN kurs.employees e ON e.id_employee = v.id_employee
 WHERE v.days_count > 28
   AND v.end_date >= current_date

UNION ALL
-- 3. Вакансия открыта более 60 дней
SELECT 'stale_vacancy',
       'warning'::kurs.alert_severity_enum,
       vo.id_vacancy,
       vo.position_name || ' (' || vo.department_name || ')',
       'Вакансия открыта ' || vo.days_open || ' дн.',
       vo.open_date + 60,
       'v_vacancies_open',
       'id_vacancy = ' || vo.id_vacancy
  FROM kurs.v_vacancies_open vo
 WHERE vo.days_open > 60

UNION ALL
-- 4. У сотрудника нет сведений об образовании
SELECT 'no_education',
       'info'::kurs.alert_severity_enum,
       e.id_employee,
       e.last_name || ' ' || e.first_name,
       'Нет сведений об образовании',
       NULL::date,
       'v_employees_full',
       'id_employee = ' || e.id_employee
  FROM kurs.employees e
 WHERE e.employment_status = 'работает'
   AND NOT EXISTS (SELECT 1 FROM kurs.educations ed WHERE ed.id_employee = e.id_employee)

UNION ALL
-- 5. Оклад штатной позиции вне вилки должности
SELECT 'salary_out_of_range',
       'critical'::kurs.alert_severity_enum,
       s.id_staffing,
       d.name || ' / ' || p.name,
       'Оклад ' || to_char(s.salary, 'FM999999990.00') ||
           ' вне вилки ' || to_char(p.min_salary, 'FM999999990.00') ||
           '–' || to_char(p.max_salary, 'FM999999990.00'),
       NULL::date,
       'v_staffing_occupancy',
       'id_staffing = ' || s.id_staffing
  FROM kurs.staffing s
  JOIN kurs.positions p   ON p.id_position = s.id_position
  JOIN kurs.departments d ON d.id_department = s.id_department
 WHERE s.salary NOT BETWEEN p.min_salary AND p.max_salary

UNION ALL
-- 6. Отпуск заканчивается в ближайшие 7 дней
SELECT 'vacation_ends',
       'info'::kurs.alert_severity_enum,
       e.id_employee,
       e.last_name || ' ' || e.first_name,
       'Выход из отпуска ' || to_char(v.end_date, 'DD.MM.YYYY'),
       v.end_date,
       'v_vacation_schedule',
       'id_vacation = ' || v.id_vacation
  FROM kurs.vacations v
  JOIN kurs.employees e ON e.id_employee = v.id_employee
 WHERE v.end_date BETWEEN current_date AND current_date + 7
   AND e.employment_status = 'работает'

UNION ALL
-- 7. День рождения в ближайшие 30 дней
SELECT 'birthday',
       'notice'::kurs.alert_severity_enum,
       e.id_employee,
       e.last_name || ' ' || e.first_name,
       'День рождения ' || to_char(e.birth_date, 'DD.MM') ||
           ' (' || date_part('year', age(e.birth_date))::int || ' лет)',
       e.birth_date,
       'v_employees_full',
       'id_employee = ' || e.id_employee
  FROM kurs.employees e
 WHERE e.employment_status = 'работает'
   AND (make_date(
          extract(year FROM current_date)::int
          + CASE WHEN make_date(extract(year FROM current_date)::int,
                                extract(month FROM e.birth_date)::int,
                                extract(day FROM e.birth_date)::int) < current_date
                 THEN 1 ELSE 0 END,
          extract(month FROM e.birth_date)::int,
          extract(day FROM e.birth_date)::int)
       ) BETWEEN current_date AND current_date + 30

UNION ALL
-- 8. Фактическая численность превышает штат
SELECT 'overstaffed',
       'critical'::kurs.alert_severity_enum,
       so.id_staffing,
       so.department_name || ' / ' || so.position_name,
       'Занято ' || so.filled_count || ' из ' || so.headcount || ' штатных единиц',
       NULL::date,
       'v_staffing_occupancy',
       'id_staffing = ' || so.id_staffing
  FROM kurs.v_staffing_occupancy so
 WHERE so.filled_count > so.headcount;

COMMENT ON VIEW kurs.v_hr_alerts IS
    'Лента событий «Требует внимания» для главного экрана приложения';

-- ---------------------------------------------------------------------
-- 17. v_record_history — читаемая история изменений записи (для diff).
-- ---------------------------------------------------------------------
CREATE OR REPLACE VIEW kurs.v_record_history AS
SELECT a.id_log,
       a.changed_at,
       a.db_user,
       a.table_name,
       a.operation,
       a.record_id,
       CASE a.operation
            WHEN 'INSERT' THEN 'Добавление'
            WHEN 'UPDATE' THEN 'Изменение'
            WHEN 'DELETE' THEN 'Удаление'
       END                                              AS operation_label,
       a.old_data,
       a.new_data,
       coalesce((
           SELECT string_agg(k.key, ', ' ORDER BY k.key)
             FROM jsonb_object_keys(coalesce(a.new_data, a.old_data)) AS k(key)
            WHERE a.operation = 'INSERT'
               OR a.old_data IS NULL
               OR (a.new_data -> k.key) IS DISTINCT FROM (a.old_data -> k.key)
       ), '')                                           AS changed_fields
  FROM kurs.audit_log a;

COMMENT ON VIEW kurs.v_record_history IS
    'История изменений записей: операция, пользователь, изменённые поля';
