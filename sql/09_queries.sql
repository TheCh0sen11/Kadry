-- =====================================================================
--  Курсовой проект: информационная система «Кадровый учёт»
--  Скрипт 9. Демонстрационные запросы к базе данных
--  (раздел 3.2 пояснительной записки)
-- =====================================================================
SET search_path TO kurs, public;

-- -------------------------------------------------------------------
-- Q1. Список сотрудников IT-отдела
--   Соединение таблиц employees, departments, positions по полям связи. Условие: departments.name = 'IT-отдел'. Выводятся ФИО, должность, дата приёма.
-- -------------------------------------------------------------------
SELECT e.personnel_number AS "Табельный номер",
       e.last_name || ' ' || e.first_name || coalesce(' ' || e.middle_name, '')
                            AS "ФИО",
       p.name               AS "Должность",
       to_char(h.hire_date, 'DD.MM.YYYY') AS "Дата приёма"
  FROM kurs.employees e
  JOIN kurs.departments d ON d.id_department = e.current_department_id
  JOIN kurs.positions   p ON p.id_position   = e.current_position_id
  JOIN kurs.hires       h ON h.id_employee   = e.id_employee
 WHERE d.name = 'IT-отдел'
   AND e.employment_status = 'работает'
 ORDER BY e.last_name;

-- -------------------------------------------------------------------
-- Q2. Сотрудники с отпуском в июле 2026 года
--   Соединяются таблицы employees и vacations по полю id_employee. Условие пересечения периода отпуска с июлем 2026 года.
-- -------------------------------------------------------------------
SELECT e.personnel_number AS "Табельный номер",
       e.last_name || ' ' || e.first_name || coalesce(' ' || e.middle_name, '')
                            AS "ФИО",
       vt.name              AS "Вид отпуска",
       to_char(v.start_date, 'DD.MM.YYYY') AS "Начало",
       to_char(v.end_date,   'DD.MM.YYYY') AS "Окончание",
       v.days_count         AS "Дней"
  FROM kurs.employees e
  JOIN kurs.vacations v      ON v.id_employee = e.id_employee
  JOIN kurs.vacation_types vt ON vt.id_vacation_type = v.id_vacation_type
 WHERE v.start_date <= DATE '2026-07-31'
   AND v.end_date   >= DATE '2026-07-01'
 ORDER BY v.start_date;

-- -------------------------------------------------------------------
-- Q3. Открытые вакансии в IT-отделе
--   Соединяются таблицы vacancies, departments, positions. Условие: отдел 'IT-отдел' и статус вакансии 'открыта'.
-- -------------------------------------------------------------------
SELECT v.id_vacancy         AS "Код",
       d.name               AS "Отдел",
       p.name               AS "Должность",
       to_char(v.open_date, 'DD.MM.YYYY') AS "Дата открытия",
       current_date - v.open_date          AS "Дней открыта",
       vr.name              AS "Причина открытия"
  FROM kurs.vacancies v
  JOIN kurs.departments d ON d.id_department = v.id_department
  JOIN kurs.positions   p ON p.id_position   = v.id_position
  LEFT JOIN kurs.vacancy_reasons vr ON vr.id_vacancy_reason = v.id_vacancy_reason
 WHERE d.name = 'IT-отдел'
   AND v.status = 'открыта'
 ORDER BY v.open_date;

-- -------------------------------------------------------------------
-- Q4. Сотрудники, награждённые в 2026 году
--   Соединяются таблицы employees и awards. Условие: дата награждения попадает в интервал 01.01.2026–31.12.2026.
-- -------------------------------------------------------------------
SELECT e.personnel_number AS "Табельный номер",
       e.last_name || ' ' || e.first_name || coalesce(' ' || e.middle_name, '')
                            AS "ФИО",
       at.name              AS "Вид поощрения",
       to_char(a.award_date, 'DD.MM.YYYY') AS "Дата",
       a.basis              AS "Основание"
  FROM kurs.employees e
  JOIN kurs.awards     a  ON a.id_employee  = e.id_employee
  JOIN kurs.award_types at ON at.id_award_type = a.id_award_type
 WHERE a.award_date BETWEEN DATE '2026-01-01' AND DATE '2026-12-31'
 ORDER BY a.award_date;

-- -------------------------------------------------------------------
-- Q5. Сотрудники в командировке в мае 2026 года
--   Соединяются таблицы employees и business_trips. Условие: период командировки попадает в май 2026 года.
-- -------------------------------------------------------------------
SELECT e.personnel_number AS "Табельный номер",
       e.last_name || ' ' || e.first_name || coalesce(' ' || e.middle_name, '')
                            AS "ФИО",
       to_char(t.start_date, 'DD.MM.YYYY') AS "Начало",
       to_char(t.end_date,   'DD.MM.YYYY') AS "Окончание",
       t.destination        AS "Место назначения",
       t.purpose            AS "Цель"
  FROM kurs.employees e
  JOIN kurs.business_trips t ON t.id_employee = e.id_employee
 WHERE t.start_date <= DATE '2026-05-31'
   AND t.end_date   >= DATE '2026-05-01'
 ORDER BY t.start_date;

-- -------------------------------------------------------------------
-- Q6. Объединение (UNION): отпуска в июле и в августе 2026
--   Операция теоретико-множественного объединения двух выборок с автоматическим исключением дубликатов.
-- -------------------------------------------------------------------
SELECT e.last_name || ' ' || e.first_name AS "ФИО",
       'июль'  AS "Месяц"
  FROM kurs.employees e JOIN kurs.vacations v ON v.id_employee = e.id_employee
 WHERE v.start_date <= DATE '2026-07-31' AND v.end_date >= DATE '2026-07-01'
UNION
SELECT e.last_name || ' ' || e.first_name,
       'август'
  FROM kurs.employees e JOIN kurs.vacations v ON v.id_employee = e.id_employee
 WHERE v.start_date <= DATE '2026-08-31' AND v.end_date >= DATE '2026-08-01'
ORDER BY 1, 2;

-- -------------------------------------------------------------------
-- Q7. Пересечение (INTERSECT): сотрудники с отпуском и в июле, и в августе
--   Операция пересечения: возвращаются только те сотрудники, которые отдыхали в оба месяца.
-- -------------------------------------------------------------------
SELECT e.last_name || ' ' || e.first_name AS "ФИО"
  FROM kurs.employees e JOIN kurs.vacations v ON v.id_employee = e.id_employee
 WHERE v.start_date <= DATE '2026-07-31' AND v.end_date >= DATE '2026-07-01'
INTERSECT
SELECT e.last_name || ' ' || e.first_name
  FROM kurs.employees e JOIN kurs.vacations v ON v.id_employee = e.id_employee
 WHERE v.start_date <= DATE '2026-08-31' AND v.end_date >= DATE '2026-08-01'
ORDER BY 1;

-- -------------------------------------------------------------------
-- Q8. Разность (EXCEPT): сотрудники с отпуском только в июле
--   Операция разности множеств: отдыхавшие в июле, но не отдыхавшие в августе.
-- -------------------------------------------------------------------
SELECT e.last_name || ' ' || e.first_name AS "ФИО"
  FROM kurs.employees e JOIN kurs.vacations v ON v.id_employee = e.id_employee
 WHERE v.start_date <= DATE '2026-07-31' AND v.end_date >= DATE '2026-07-01'
EXCEPT
SELECT e.last_name || ' ' || e.first_name
  FROM kurs.employees e JOIN kurs.vacations v ON v.id_employee = e.id_employee
 WHERE v.start_date <= DATE '2026-08-31' AND v.end_date >= DATE '2026-08-01'
ORDER BY 1;

-- -------------------------------------------------------------------
-- Q9. Декартово произведение (CROSS JOIN): сотрудник × должность
--   Полная матрица сочетаний; для наглядности ограничена тремя сотрудниками и пятью должностями.
-- -------------------------------------------------------------------
SELECT e.last_name || ' ' || e.first_name AS "ФИО",
       p.name AS "Должность",
       p.min_salary AS "Мин. оклад"
  FROM (SELECT * FROM kurs.employees ORDER BY personnel_number LIMIT 3) e
 CROSS JOIN (SELECT * FROM kurs.positions ORDER BY id_position LIMIT 5) p
 ORDER BY 1, 3;

-- -------------------------------------------------------------------
-- Q10. Тета-соединение: отпуска длительностью более 14 дней
--   Соединение с условием-неравенством: длительность отпуска больше 14 календарных дней.
-- -------------------------------------------------------------------
SELECT e.last_name || ' ' || e.first_name AS "ФИО",
       v.days_count AS "Дней",
       to_char(v.start_date, 'DD.MM.YYYY') AS "Начало",
       to_char(v.end_date,   'DD.MM.YYYY') AS "Окончание",
       vt.name AS "Вид отпуска"
  FROM kurs.employees e
  JOIN kurs.vacations v ON v.id_employee = e.id_employee
  JOIN kurs.vacation_types vt ON vt.id_vacation_type = v.id_vacation_type
 WHERE v.days_count > 14
 ORDER BY v.days_count DESC;

-- -------------------------------------------------------------------
-- Q11. Экви-соединение: сотрудники на должности бухгалтера
--   Соединение по равенству ключевых полей hires.id_position = positions.id_position.
-- -------------------------------------------------------------------
SELECT e.personnel_number AS "Табельный номер",
       e.last_name || ' ' || e.first_name || coalesce(' ' || e.middle_name, '')
                            AS "ФИО",
       p.name AS "Должность",
       d.name AS "Отдел",
       to_char(h.hire_date, 'DD.MM.YYYY') AS "Дата приёма",
       h.rate AS "Ставка"
  FROM kurs.hires h
  JOIN kurs.positions   p ON p.id_position   = h.id_position
  JOIN kurs.departments d ON d.id_department = h.id_department
  JOIN kurs.employees   e ON e.id_employee   = h.id_employee
 WHERE p.name = 'Бухгалтер'
 ORDER BY e.last_name;

-- -------------------------------------------------------------------
-- Q12. Естественное соединение: отделы, имеющие открытые вакансии
--   Соединение по одноимённому атрибуту id_department с отбором открытых вакансий.
-- -------------------------------------------------------------------
SELECT d.id_department AS "Код отдела",
       d.name          AS "Отдел",
       count(v.id_vacancy) AS "Открытых вакансий"
  FROM kurs.departments d
  NATURAL JOIN kurs.vacancies v
 WHERE v.status = 'открыта'
 GROUP BY d.id_department, d.name
 ORDER BY 3 DESC;

-- -------------------------------------------------------------------
-- Q13. Внешнее соединение: сотрудники без сведений об образовании
--   Левое внешнее соединение employees LEFT JOIN educations; отбираются строки, для которых не нашлось пары.
-- -------------------------------------------------------------------
SELECT e.personnel_number AS "Табельный номер",
       e.last_name || ' ' || e.first_name || coalesce(' ' || e.middle_name, '')
                            AS "ФИО",
       e.employment_status AS "Статус",
       coalesce(p.name, '—') AS "Должность"
  FROM kurs.employees e
  LEFT JOIN kurs.educations ed ON ed.id_employee = e.id_employee
  LEFT JOIN kurs.positions  p  ON p.id_position  = e.current_position_id
 WHERE ed.id_education IS NULL
 ORDER BY e.personnel_number;

-- -------------------------------------------------------------------
-- Q14. Деление: отделы, где есть и открытые, и закрытые вакансии
--   Реляционное деление реализовано через группировку и подсчёт различных статусов: HAVING count(DISTINCT status) = 2.
-- -------------------------------------------------------------------
SELECT d.name AS "Отдел",
       count(*) FILTER (WHERE v.status = 'открыта') AS "Открытых",
       count(*) FILTER (WHERE v.status = 'закрыта') AS "Закрытых"
  FROM kurs.departments d
  JOIN kurs.vacancies v ON v.id_department = d.id_department
 GROUP BY d.name
HAVING count(DISTINCT v.status) = 2
 ORDER BY d.name;

-- -------------------------------------------------------------------
-- Q15. Средний оклад по отделам
--   Агрегирование: AVG(Оклад) с группировкой по отделам, сортировка по убыванию среднего оклада.
-- -------------------------------------------------------------------
SELECT d.name AS "Отдел",
       count(*) AS "Позиций",
       sum(s.headcount) AS "Штатных единиц",
       round(avg(s.salary), 2) AS "Средний оклад",
       min(s.salary) AS "Минимальный",
       max(s.salary) AS "Максимальный"
  FROM kurs.staffing s
  JOIN kurs.departments d ON d.id_department = s.id_department
 GROUP BY d.name
 ORDER BY 4 DESC;

-- -------------------------------------------------------------------
-- Q16. Отпуска, заканчивающиеся в ближайшие 7 дней
--   Использование функций текущей даты и интервалов: end_date BETWEEN current_date AND current_date + 7.
-- -------------------------------------------------------------------
SELECT e.last_name || ' ' || e.first_name || coalesce(' ' || e.middle_name, '')
                            AS "ФИО",
       d.name AS "Отдел",
       to_char(v.end_date, 'DD.MM.YYYY') AS "Окончание",
       v.end_date - current_date          AS "Осталось дней"
  FROM kurs.vacations v
  JOIN kurs.employees   e ON e.id_employee = v.id_employee
  LEFT JOIN kurs.departments d ON d.id_department = e.current_department_id
 WHERE v.end_date BETWEEN current_date AND current_date + 7
 ORDER BY v.end_date;

-- -------------------------------------------------------------------
-- Q17. Отчёт о списочном составе на заданную дату (параметрический)
--   Параметрический запрос: дата задаётся параметром :p_date. Показан пример для 01.10.2026 — сотрудники, работавшие в этот день.
-- -------------------------------------------------------------------
SELECT d.name AS "Отдел",
       e.personnel_number AS "Табельный номер",
       e.last_name || ' ' || e.first_name || coalesce(' ' || e.middle_name, '')
                            AS "ФИО",
       p.name AS "Должность",
       to_char(h.hire_date, 'DD.MM.YYYY') AS "Дата приёма"
  FROM kurs.employees e
  JOIN kurs.hires h       ON h.id_employee = e.id_employee
  JOIN kurs.departments d ON d.id_department = h.id_department
  JOIN kurs.positions   p ON p.id_position   = h.id_position
 WHERE h.hire_date <= DATE '2026-10-01'
   AND NOT EXISTS (SELECT 1 FROM kurs.dismissals ds
                    WHERE ds.id_employee = e.id_employee
                      AND ds.dismissal_date <= DATE '2026-10-01')
 ORDER BY d.name, e.last_name;

-- -------------------------------------------------------------------
-- Q18. Количество сотрудников, принятых за период
--   Агрегатный запрос с параметрами :start и :end; показан период 2019-01-01–2026-12-31.
-- -------------------------------------------------------------------
SELECT extract(year FROM h.hire_date)::int AS "Год приёма",
       count(*)            AS "Принято человек",
       round(avg(h.probation_months), 1) AS "Средний испытательный срок"
  FROM kurs.hires h
 WHERE h.hire_date BETWEEN DATE '2019-01-01' AND DATE '2026-12-31'
 GROUP BY extract(year FROM h.hire_date)
 ORDER BY 1;

-- -------------------------------------------------------------------
-- Q19. Сотрудники с поощрениями за последний год
--   Соединение awards и employees. Условие: дата награждения не раньше current_date - interval '1 year'.
-- -------------------------------------------------------------------
SELECT e.last_name || ' ' || e.first_name || coalesce(' ' || e.middle_name, '')
                            AS "ФИО",
       at.name AS "Вид поощрения",
       to_char(a.award_date, 'DD.MM.YYYY') AS "Дата",
       current_date - a.award_date AS "Дней назад"
  FROM kurs.awards a
  JOIN kurs.employees   e  ON e.id_employee = a.id_employee
  JOIN kurs.award_types at ON at.id_award_type = a.id_award_type
 WHERE a.award_date >= current_date - INTERVAL '1 year'
 ORDER BY a.award_date DESC;

-- -------------------------------------------------------------------
-- Q20. Требования к указанной должности (параметрический)
--   Присоединение position_requirements и requirements по id_requirement. Параметр :id — код должности; показан пример для 'Инженер-программист' (id = 7).
-- -------------------------------------------------------------------
SELECT p.name AS "Должность",
       r.name AS "Требование",
       r.description AS "Описание"
  FROM kurs.position_requirements pr
  JOIN kurs.positions    p ON p.id_position    = pr.id_position
  JOIN kurs.requirements r ON r.id_requirement = pr.id_requirement
 WHERE pr.id_position = 7
 ORDER BY r.name;

-- -------------------------------------------------------------------
-- Q21. Сотрудники с образованием по указанной специальности
--   Присоединение educations и employees. Параметр :name — часть наименования специальности; показан пример «Управление персоналом».
-- -------------------------------------------------------------------
SELECT e.personnel_number AS "Табельный номер",
       e.last_name || ' ' || e.first_name || coalesce(' ' || e.middle_name, '')
                            AS "ФИО",
       ed.education_level AS "Уровень",
       ed.institution     AS "Учебное заведение",
       ed.graduation_year AS "Год окончания"
  FROM kurs.educations ed
  JOIN kurs.employees e ON e.id_employee = ed.id_employee
 WHERE ed.specialty = 'Управление персоналом'
 ORDER BY ed.graduation_year;

-- -------------------------------------------------------------------
-- Q22. История перемещений конкретного сотрудника
--   Объединение выборок из hires, transfers и dismissals. Показан пример для сотрудника с табельным номером 1009 (приём на должность заместителя директора, затем перевод на должность генерального директора).
-- -------------------------------------------------------------------
SELECT m.event_date          AS "Дата",
       m.event_type          AS "Событие",
       m.position_name       AS "Должность",
       m.department_name     AS "Отдел",
       m.order_info          AS "Приказ"
  FROM kurs.v_employee_movements m
 WHERE m.id_employee = (SELECT id_employee FROM kurs.employees
                         WHERE personnel_number = 1009)
 ORDER BY m.event_date;

-- -------------------------------------------------------------------
-- Q23. Оконные функции: рейтинг окладов внутри отдела
--   Функции ROW_NUMBER() и RANK() с разделением по отделам позволяют ранжировать оклады без дополнительных соединений.
-- -------------------------------------------------------------------
SELECT d.name AS "Отдел",
       p.name AS "Должность",
       s.salary AS "Оклад",
       row_number() OVER (PARTITION BY d.name ORDER BY s.salary DESC) AS "№ в отделе",
       rank()       OVER (PARTITION BY d.name ORDER BY s.salary DESC) AS "Ранг",
       round(avg(s.salary) OVER (PARTITION BY d.name), 2) AS "Средний по отделу"
  FROM kurs.staffing s
  JOIN kurs.departments d ON d.id_department = s.id_department
  JOIN kurs.positions   p ON p.id_position   = s.id_position
 ORDER BY d.name, s.salary DESC;

-- -------------------------------------------------------------------
-- Q24. Рекурсивный CTE: календарь отсутствия сотрудника по дням
--   Обобщённое табличное выражение WITH RECURSIVE разворачивает период отпуска в последовательность календарных дней. Показан пример для сотрудника с табельным номером 1001 (отпуск в июле 2026 года).
-- -------------------------------------------------------------------
WITH RECURSIVE days AS (
    SELECT v.id_vacation, v.id_employee, v.start_date AS day, v.end_date
      FROM kurs.vacations v
     WHERE v.id_employee = (SELECT id_employee FROM kurs.employees
                             WHERE personnel_number = 1001)
    UNION ALL
    SELECT d.id_vacation, d.id_employee, d.day + 1, d.end_date
      FROM days d
     WHERE d.day < d.end_date
)
SELECT d.day                        AS "Дата",
       to_char(d.day, 'Dy')         AS "День недели",
       e.last_name || ' ' || e.first_name AS "Сотрудник",
       d.id_vacation                AS "Код отпуска"
  FROM days d
  JOIN kurs.employees e ON e.id_employee = d.id_employee
 ORDER BY d.day;

-- -------------------------------------------------------------------
-- Q25. Проверка ограничений целостности: попытка нарушить CHECK
--   Демонстрация срабатывания ограничения: минимальный оклад не может превышать максимальный. Запрос завершается ошибкой — это ожидаемо.
-- -------------------------------------------------------------------
INSERT INTO kurs.positions (name, min_salary, max_salary, category)
VALUES ('Некорректная должность', 200000, 100000, 'специалисты');

