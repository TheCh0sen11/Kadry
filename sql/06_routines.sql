-- =====================================================================
--  Курсовой проект: информационная система «Кадровый учёт»
--  Скрипт 6. Хранимые процедуры и функции (листинг Б.3)
-- =====================================================================
SET search_path TO kurs, public;

-- #####################################################################
--  ФУНКЦИИ
-- #####################################################################

-- ---------------------------------------------------------------------
-- f_full_name — ФИО сотрудника одной строкой.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_full_name(p_employee_id integer)
RETURNS text
LANGUAGE plpgsql
STABLE
AS $func$
DECLARE
    v_result text;
BEGIN
    SELECT e.last_name || ' ' || e.first_name || coalesce(' ' || e.middle_name, '')
      INTO v_result
      FROM kurs.employees e
     WHERE e.id_employee = p_employee_id;
    RETURN v_result;
END;
$func$;

COMMENT ON FUNCTION kurs.f_full_name(integer) IS 'Возвращает ФИО сотрудника по идентификатору';

-- ---------------------------------------------------------------------
-- f_experience_years — общий трудовой стаж сотрудника, лет.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_experience_years(p_employee_id integer)
RETURNS numeric
LANGUAGE plpgsql
STABLE
AS $func$
DECLARE
    v_start date;
    v_years numeric;
BEGIN
    SELECT e.career_start_date INTO v_start
      FROM kurs.employees e WHERE e.id_employee = p_employee_id;
    IF v_start IS NULL THEN
        RETURN 0;
    END IF;
    v_years := round(extract(epoch FROM age(current_date, v_start))
                     / (365.2425 * 86400), 1);
    RETURN v_years;
END;
$func$;

COMMENT ON FUNCTION kurs.f_experience_years(integer) IS 'Трудовой стаж сотрудника в годах';

-- ---------------------------------------------------------------------
-- f_department_headcount — численность работающих в отделе.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_department_headcount(p_department_id integer)
RETURNS integer
LANGUAGE sql
STABLE
AS $func$
    SELECT count(*)::int
      FROM kurs.employees e
     WHERE e.current_department_id = p_department_id
       AND e.employment_status = 'работает';
$func$;

COMMENT ON FUNCTION kurs.f_department_headcount(integer) IS 'Численность работающих сотрудников отдела';

-- ---------------------------------------------------------------------
-- f_avg_salary — средний оклад по отделу.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_avg_salary(p_department_id integer)
RETURNS numeric
LANGUAGE sql
STABLE
AS $func$
    SELECT coalesce(round(avg(s.salary), 2), 0)
      FROM kurs.staffing s
     WHERE s.id_department = p_department_id;
$func$;

COMMENT ON FUNCTION kurs.f_avg_salary(integer) IS 'Средний оклад по штатному расписанию отдела';

-- ---------------------------------------------------------------------
-- f_vacation_days_used — сколько дней отпуска использовано за год.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_vacation_days_used(p_employee_id integer,
                                                     p_year integer)
RETURNS integer
LANGUAGE sql
STABLE
AS $func$
    SELECT coalesce(sum(v.days_count), 0)::int
      FROM kurs.vacations v
     WHERE v.id_employee = p_employee_id
       AND extract(year FROM v.start_date) = p_year;
$func$;

COMMENT ON FUNCTION kurs.f_vacation_days_used(integer, integer) IS
    'Количество дней отпуска, использованных сотрудником за указанный год';

-- ---------------------------------------------------------------------
-- f_vacation_balance — табличная функция: остаток отпуска за год.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_vacation_balance(p_employee_id integer,
                                                   p_year integer DEFAULT extract(year FROM current_date)::int)
RETURNS TABLE (employee_id      integer,
               full_name        text,
               entitled_days    integer,
               used_days        integer,
               remaining_days   integer)
LANGUAGE plpgsql
STABLE
AS $func$
BEGIN
    RETURN QUERY
    SELECT p_employee_id,
           kurs.f_full_name(p_employee_id),
           28,
           kurs.f_vacation_days_used(p_employee_id, p_year),
           28 - kurs.f_vacation_days_used(p_employee_id, p_year);
END;
$func$;

COMMENT ON FUNCTION kurs.f_vacation_balance(integer, integer) IS
    'Остаток отпуска: положено 28 дней, использовано, осталось';

-- ---------------------------------------------------------------------
-- f_auth — проверка учётных данных пользователя системы.
--   Используется приложением при входе. Пароль сравнивается с
--   bcrypt-хешем, хранящимся в таблице users.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_auth(p_login text, p_password text)
RETURNS TABLE (id_user       integer,
               login         text,
               role_name     text,
               id_role       integer,
               id_employee   integer,
               employee_name text)
LANGUAGE plpgsql
STABLE
AS $func$
BEGIN
    RETURN QUERY
    SELECT u.id_user,
           u.login::text,
           r.name::text,
           r.id_role,
           u.id_employee,
           coalesce(kurs.f_full_name(u.id_employee), '—')
      FROM kurs.users u
      JOIN kurs.roles r ON r.id_role = u.id_role
     WHERE u.login = lower(p_login)
       AND u.is_active
       AND u.password_hash = crypt(p_password, u.password_hash);
END;
$func$;

COMMENT ON FUNCTION kurs.f_auth(text, text) IS
    'Аутентификация пользователя: возвращает роль и сотрудника либо пустой набор';

-- ---------------------------------------------------------------------
-- f_open_vacancies_count — число открытых вакансий в отделе.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_open_vacancies_count(p_department_id integer)
RETURNS integer
LANGUAGE sql
STABLE
AS $func$
    SELECT count(*)::int
      FROM kurs.vacancies v
     WHERE v.id_department = p_department_id
       AND v.status = 'открыта';
$func$;

-- ---------------------------------------------------------------------
-- f_employee_history — табличная функция: кадровая история сотрудника.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_employee_history(p_employee_id integer)
RETURNS TABLE (event_date      date,
               event_type      text,
               position_name   text,
               department_name text,
               order_info      text)
LANGUAGE sql
STABLE
AS $func$
    SELECT m.event_date,
           m.event_type::text,
           coalesce(m.position_name, '—'),
           coalesce(m.department_name, '—'),
           m.order_info::text
      FROM kurs.v_employee_movements m
     WHERE m.id_employee = p_employee_id
     ORDER BY m.event_date;
$func$;

-- ---------------------------------------------------------------------
-- f_position_requirements — табличная функция: требования должности.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_position_requirements(p_position_id integer)
RETURNS TABLE (requirement_name text, description text)
LANGUAGE sql
STABLE
AS $func$
    SELECT r.name::text, coalesce(r.description, '')::text
      FROM kurs.position_requirements pr
      JOIN kurs.requirements r ON r.id_requirement = pr.id_requirement
     WHERE pr.id_position = p_position_id
     ORDER BY r.name;
$func$;

-- #####################################################################
--  ХРАНИМЫЕ ПРОЦЕДУРЫ
-- #####################################################################

-- ---------------------------------------------------------------------
-- p_employee_list — процедура ВЫБОРКИ.
--   Возвращает курсор со списком сотрудников указанного отдела.
--   Пример вызова:
--     BEGIN;
--     CALL kurs.p_employee_list('IT-отдел', 'cur');
--     FETCH ALL FROM cur;
--     COMMIT;
-- ---------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE kurs.p_employee_list(
    p_department_name text,
    INOUT p_cursor    refcursor DEFAULT 'employee_cursor')
LANGUAGE plpgsql
AS $proc$
BEGIN
    OPEN p_cursor FOR
        SELECT e.personnel_number,
               e.last_name || ' ' || e.first_name ||
                   coalesce(' ' || e.middle_name, '') AS full_name,
               p.name  AS position_name,
               e.phone,
               e.email,
               e.employment_status
          FROM kurs.employees e
          JOIN kurs.departments d ON d.id_department = e.current_department_id
          LEFT JOIN kurs.positions p ON p.id_position = e.current_position_id
         WHERE d.name = p_department_name
         ORDER BY e.last_name, e.first_name;
END;
$proc$;

COMMENT ON PROCEDURE kurs.p_employee_list(text, refcursor) IS
    'Выборка сотрудников отдела через курсор';

-- ---------------------------------------------------------------------
-- p_add_employee — процедура ДОБАВЛЕНИЯ сотрудника.
--   Создаёт запись в employees; при указании должности и отдела
--   одновременно оформляет приказ о приёме (hires), после чего
--   триггеры проставляют текущую должность и отдел.
-- ---------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE kurs.p_add_employee(
    p_personnel_number integer,
    p_last_name        text,
    p_first_name       text,
    p_middle_name      text,
    p_gender           text,
    p_birth_date       date,
    p_phone            text DEFAULT NULL,
    p_email            text DEFAULT NULL,
    p_passport_series  text DEFAULT NULL,
    p_passport_number  text DEFAULT NULL,
    p_inn              text DEFAULT NULL,
    p_snils            text DEFAULT NULL,
    p_address          text DEFAULT NULL,
    p_marital_status   text DEFAULT NULL,
    p_position_id      integer DEFAULT NULL,
    p_department_id    integer DEFAULT NULL,
    p_hire_date        date DEFAULT NULL,
    p_rate             text DEFAULT 'полная',
    p_probation        integer DEFAULT 0)
LANGUAGE plpgsql
AS $proc$
DECLARE
    v_employee_id integer;
    v_order       integer;
    v_hire_date   date;
BEGIN
    INSERT INTO kurs.employees (
        personnel_number, last_name, first_name, middle_name, gender,
        birth_date, phone, email, passport_series, passport_number,
        inn, snils, registration_address, marital_status, career_start_date)
    VALUES (
        p_personnel_number, p_last_name, p_first_name, p_middle_name,
        p_gender::kurs.gender_enum, p_birth_date, p_phone, p_email,
        p_passport_series, p_passport_number, p_inn, p_snils, p_address,
        p_marital_status::kurs.marital_status_enum, current_date)
    RETURNING id_employee INTO v_employee_id;

    IF p_position_id IS NOT NULL AND p_department_id IS NOT NULL THEN
        v_hire_date := coalesce(p_hire_date, current_date);
        SELECT coalesce(max(h.order_number), 1000) + 1
          INTO v_order FROM kurs.hires h;

        INSERT INTO kurs.hires (order_number, id_employee, id_position,
                                id_department, hire_date, order_date,
                                rate, probation_months)
        VALUES (v_order, v_employee_id, p_position_id, p_department_id,
                v_hire_date, v_hire_date,
                p_rate::kurs.employment_rate_enum, p_probation);
    END IF;

    RAISE NOTICE 'Сотрудник добавлен: id=%, табельный номер=%',
        v_employee_id, p_personnel_number;
END;
$proc$;

COMMENT ON PROCEDURE kurs.p_add_employee IS
    'Добавление сотрудника и, при необходимости, приказа о приёме';

-- ---------------------------------------------------------------------
-- p_hire_employee — процедура оформления приказа о ПРИЁМЕ.
-- ---------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE kurs.p_hire_employee(
    p_employee_id   integer,
    p_position_id   integer,
    p_department_id integer,
    p_hire_date     date,
    p_rate          text DEFAULT 'полная',
    p_probation     integer DEFAULT 0)
LANGUAGE plpgsql
AS $proc$
DECLARE
    v_order integer;
BEGIN
    SELECT coalesce(max(h.order_number), 1000) + 1 INTO v_order FROM kurs.hires h;

    INSERT INTO kurs.hires (order_number, id_employee, id_position,
                            id_department, hire_date, order_date,
                            rate, probation_months)
    VALUES (v_order, p_employee_id, p_position_id, p_department_id,
            p_hire_date, p_hire_date,
            p_rate::kurs.employment_rate_enum, p_probation);

    RAISE NOTICE 'Оформлен приказ о приёме № % от %', v_order, p_hire_date;
END;
$proc$;

-- ---------------------------------------------------------------------
-- p_transfer_employee — процедура оформления ПЕРЕВОДА.
-- ---------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE kurs.p_transfer_employee(
    p_employee_id     integer,
    p_new_position_id integer,
    p_new_department  integer,
    p_transfer_date   date,
    p_reason          text DEFAULT NULL)
LANGUAGE plpgsql
AS $proc$
DECLARE
    v_old_position integer;
    v_old_dep      integer;
    v_order        integer;
BEGIN
    SELECT e.current_position_id, e.current_department_id
      INTO v_old_position, v_old_dep
      FROM kurs.employees e
     WHERE e.id_employee = p_employee_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Сотрудник с id=% не найден', p_employee_id;
    END IF;

    SELECT coalesce(max(t.order_number), 500) + 1 INTO v_order FROM kurs.transfers t;

    INSERT INTO kurs.transfers (order_number, id_employee,
                                id_old_position, id_new_position,
                                id_old_department, id_new_department,
                                transfer_date, order_date, reason)
    VALUES (v_order, p_employee_id, v_old_position, p_new_position_id,
            v_old_dep, p_new_department, p_transfer_date, p_transfer_date, p_reason);

    RAISE NOTICE 'Оформлен приказ о переводе № % от %', v_order, p_transfer_date;
END;
$proc$;

-- ---------------------------------------------------------------------
-- p_dismiss_employee — процедура оформления УВОЛЬНЕНИЯ.
-- ---------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE kurs.p_dismiss_employee(
    p_employee_id  integer,
    p_dismiss_date date,
    p_reason_id    integer DEFAULT NULL)
LANGUAGE plpgsql
AS $proc$
DECLARE
    v_order integer;
BEGIN
    SELECT coalesce(max(d.order_number), 900) + 1 INTO v_order FROM kurs.dismissals d;

    INSERT INTO kurs.dismissals (order_number, id_employee, dismissal_date,
                                 order_date, id_dismissal_reason)
    VALUES (v_order, p_employee_id, p_dismiss_date, p_dismiss_date, p_reason_id);

    RAISE NOTICE 'Оформлен приказ об увольнении № % от %', v_order, p_dismiss_date;
END;
$proc$;

-- ---------------------------------------------------------------------
-- p_close_vacancy — закрытие вакансии.
-- ---------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE kurs.p_close_vacancy(
    p_vacancy_id integer,
    p_close_date date DEFAULT current_date)
LANGUAGE plpgsql
AS $proc$
BEGIN
    UPDATE kurs.vacancies
       SET status = 'закрыта',
           close_date = p_close_date
     WHERE id_vacancy = p_vacancy_id;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Вакансия с id=% не найдена', p_vacancy_id;
    END IF;
END;
$proc$;

-- ---------------------------------------------------------------------
-- p_create_user — процедура УПРАВЛЕНИЯ АВТОРИЗАЦИЕЙ: добавление
--   пользователя. Пароль не сохраняется в открытом виде: вычисляется
--   bcrypt-хеш функцией crypt().
-- ---------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE kurs.p_create_user(
    p_login       text,
    p_password    text,
    p_role_id     integer,
    p_employee_id integer DEFAULT NULL)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = kurs, public, pg_temp
AS $proc$
BEGIN
    IF length(p_password) < 8 THEN
        RAISE EXCEPTION 'Пароль должен содержать не менее 8 символов';
    END IF;

    INSERT INTO kurs.users (login, password_hash, id_employee, id_role)
    VALUES (lower(p_login), crypt(p_password, gen_salt('bf', 8)),
            p_employee_id, p_role_id);

    RAISE NOTICE 'Пользователь % создан', lower(p_login);
EXCEPTION
    WHEN unique_violation THEN
        RAISE EXCEPTION 'Пользователь с логином % уже существует', lower(p_login);
END;
$proc$;

COMMENT ON PROCEDURE kurs.p_create_user IS
    'Создание учётной записи; пароль хранится в виде bcrypt-хеша';

-- ---------------------------------------------------------------------
-- p_change_password — смена пароля с проверкой старого.
-- ---------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE kurs.p_change_password(
    p_login        text,
    p_old_password text,
    p_new_password text)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = kurs, public, pg_temp
AS $proc$
DECLARE
    v_count integer;
BEGIN
    SELECT count(*) INTO v_count
      FROM kurs.users u
     WHERE u.login = lower(p_login)
       AND u.password_hash = crypt(p_old_password, u.password_hash);

    IF v_count = 0 THEN
        RAISE EXCEPTION 'Неверный логин или текущий пароль';
    END IF;

    IF length(p_new_password) < 8 THEN
        RAISE EXCEPTION 'Новый пароль должен содержать не менее 8 символов';
    END IF;

    UPDATE kurs.users
       SET password_hash = crypt(p_new_password, gen_salt('bf', 8))
     WHERE login = lower(p_login);
END;
$proc$;

-- ---------------------------------------------------------------------
-- p_delete_user — удаление учётной записи.
-- ---------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE kurs.p_delete_user(p_login text)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = kurs, public, pg_temp
AS $proc$
BEGIN
    DELETE FROM kurs.users WHERE login = lower(p_login);
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Пользователь % не найден', p_login;
    END IF;
END;
$proc$;

-- ---------------------------------------------------------------------
-- p_recalc_employee_state — пересчёт денормализованных полей
--   текущего состояния сотрудника по его кадровым событиям.
-- ---------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE kurs.p_recalc_employee_state(p_employee_id integer)
LANGUAGE plpgsql
AS $proc$
DECLARE
    v_pos    integer;
    v_dep    integer;
    v_pos2   integer;
    v_dep2   integer;
    v_status kurs.employment_status_enum := 'работает';
    v_dism   date;
BEGIN
    -- Последний приказ о приёме
    SELECT h.id_position, h.id_department
      INTO v_pos, v_dep
      FROM kurs.hires h
     WHERE h.id_employee = p_employee_id
     ORDER BY h.hire_date DESC
     LIMIT 1;

    -- Последний перевод (если он есть — он «свежее» приёма)
    SELECT t.id_new_position, t.id_new_department
      INTO v_pos2, v_dep2
      FROM kurs.transfers t
     WHERE t.id_employee = p_employee_id
     ORDER BY t.transfer_date DESC
     LIMIT 1;

    IF FOUND THEN
        v_pos := v_pos2;
        v_dep := v_dep2;
    END IF;

    -- Последнее увольнение
    SELECT d.dismissal_date INTO v_dism
      FROM kurs.dismissals d
     WHERE d.id_employee = p_employee_id
     ORDER BY d.dismissal_date DESC
     LIMIT 1;

    IF v_dism IS NOT NULL AND v_dism <= current_date THEN
        v_status := 'уволен';
    END IF;

    UPDATE kurs.employees
       SET current_position_id   = v_pos,
           current_department_id = v_dep,
           employment_status     = v_status
     WHERE id_employee = p_employee_id;
END;
$proc$;

-- ---------------------------------------------------------------------
-- p_recalc_all_employees — массовый пересчёт (обслуживание).
-- ---------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE kurs.p_recalc_all_employees()
LANGUAGE plpgsql
AS $proc$
DECLARE
    r record;
BEGIN
    FOR r IN SELECT id_employee FROM kurs.employees LOOP
        CALL kurs.p_recalc_employee_state(r.id_employee);
    END LOOP;
END;
$proc$;
