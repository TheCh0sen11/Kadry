-- =====================================================================
--  Курсовой проект: информационная система «Кадровый учёт»
--  Скрипт 3. Стратегия индексирования
--  Индексы B-Tree по внешним ключам и по полям, участвующим
--  в фильтрации (WHERE) и сортировке (ORDER BY).
-- =====================================================================
SET search_path TO kurs, public;

-- ---------- Внешние ключи --------------------------------------------
CREATE INDEX idx_departments_location   ON kurs.departments (id_location);
CREATE INDEX idx_departments_head       ON kurs.departments (head_employee_id);

CREATE INDEX idx_employees_position     ON kurs.employees (current_position_id);
CREATE INDEX idx_employees_department   ON kurs.employees (current_department_id);

CREATE INDEX idx_educations_employee    ON kurs.educations (id_employee);

CREATE INDEX idx_position_requirements_requirement
    ON kurs.position_requirements (id_requirement);

CREATE INDEX idx_staffing_department    ON kurs.staffing (id_department);
CREATE INDEX idx_staffing_position      ON kurs.staffing (id_position);

CREATE INDEX idx_vacancies_position     ON kurs.vacancies (id_position);
CREATE INDEX idx_vacancies_department   ON kurs.vacancies (id_department);
CREATE INDEX idx_vacancies_reason       ON kurs.vacancies (id_vacancy_reason);

CREATE INDEX idx_hires_employee         ON kurs.hires (id_employee);
CREATE INDEX idx_hires_position         ON kurs.hires (id_position);
CREATE INDEX idx_hires_department       ON kurs.hires (id_department);

CREATE INDEX idx_dismissals_employee    ON kurs.dismissals (id_employee);
CREATE INDEX idx_dismissals_reason      ON kurs.dismissals (id_dismissal_reason);

CREATE INDEX idx_transfers_employee     ON kurs.transfers (id_employee);
CREATE INDEX idx_transfers_position_old ON kurs.transfers (id_old_position);
CREATE INDEX idx_transfers_position_new ON kurs.transfers (id_new_position);
CREATE INDEX idx_transfers_department_old ON kurs.transfers (id_old_department);
CREATE INDEX idx_transfers_department_new ON kurs.transfers (id_new_department);

CREATE INDEX idx_vacations_employee     ON kurs.vacations (id_employee);
CREATE INDEX idx_vacations_type         ON kurs.vacations (id_vacation_type);

CREATE INDEX idx_business_trips_employee ON kurs.business_trips (id_employee);

CREATE INDEX idx_awards_employee        ON kurs.awards (id_employee);
CREATE INDEX idx_awards_type            ON kurs.awards (id_award_type);

CREATE INDEX idx_users_employee         ON kurs.users (id_employee);
CREATE INDEX idx_users_role             ON kurs.users (id_role);

-- ---------- Поля фильтрации и сортировки -----------------------------
-- Поиск сотрудника по ФИО (частая операция поиска в приложении)
CREATE INDEX idx_employees_full_name
    ON kurs.employees (last_name, first_name, middle_name);
-- Фильтр «показать только работающих»
CREATE INDEX idx_employees_status
    ON kurs.employees (employment_status);
-- Сортировка по дате рождения (отчёты о возрасте)
CREATE INDEX idx_employees_birth_date
    ON kurs.employees (birth_date);
-- Уникальный поиск по адресу электронной почты без учёта регистра:
-- корпоративный адрес не может быть закреплён за двумя сотрудниками
CREATE UNIQUE INDEX uq_employees_email
    ON kurs.employees (lower(email))
    WHERE email IS NOT NULL;
CREATE INDEX idx_employees_phone        ON kurs.employees (phone);

-- Составные индексы под составные внешние ключи (отдел + должность):
-- ускоряют проверку ссылочной целостности и отбор по штатной позиции
CREATE INDEX idx_hires_dept_position
    ON kurs.hires (id_department, id_position);
CREATE INDEX idx_vacancies_dept_position
    ON kurs.vacancies (id_department, id_position);
CREATE INDEX idx_transfers_dept_position
    ON kurs.transfers (id_new_department, id_new_position);

-- Открытые вакансии: частичный индекс, т.к. выборка всегда по статусу
CREATE INDEX idx_vacancies_open
    ON kurs.vacancies (id_department, id_position)
    WHERE status = 'открыта';

-- Периоды: поиск пересечений интервалов (отпуска, командировки)
CREATE INDEX idx_vacations_period
    ON kurs.vacations (start_date, end_date);
CREATE INDEX idx_business_trips_period
    ON kurs.business_trips (start_date, end_date);

-- Отчёты по датам приказов
CREATE INDEX idx_hires_hire_date        ON kurs.hires (hire_date);
CREATE INDEX idx_dismissals_dismissal_date ON kurs.dismissals (dismissal_date);
CREATE INDEX idx_transfers_transfer_date   ON kurs.transfers (transfer_date);
CREATE INDEX idx_awards_award_date      ON kurs.awards (award_date);

-- Штатное расписание: сортировка по окладу
CREATE INDEX idx_staffing_salary        ON kurs.staffing (salary);

-- Журнал аудита: выборка по таблице и времени
CREATE INDEX idx_audit_log_table_changed
    ON kurs.audit_log (table_name, changed_at DESC);
CREATE INDEX idx_audit_log_new_data
    ON kurs.audit_log USING gin (new_data);

-- ---------- Полнотекстовый поиск (раздел 4) ---------------------------
-- Индексы GIN по выражению to_tsvector('russian'::regconfig, …): ускоряют единый
-- поиск по базе (f_global_search) без хранения отдельного столбца.
CREATE INDEX idx_employees_fts
    ON kurs.employees USING gin (to_tsvector('russian'::regconfig,
        coalesce(last_name, '') || ' ' || coalesce(first_name, '') ||
        coalesce(' ' || middle_name, '')));

CREATE INDEX idx_positions_fts
    ON kurs.positions USING gin (to_tsvector('russian'::regconfig, coalesce(name, '')));

CREATE INDEX idx_departments_fts
    ON kurs.departments USING gin (to_tsvector('russian'::regconfig, coalesce(name, '')));
