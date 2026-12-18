-- =====================================================================
--  Курсовой проект: информационная система «Кадровый учёт»
--  Скрипт 7. Триггеры и журнал аудита
--  Реализованы:
--    * универсальный триггер аудита (журнал изменений);
--    * триггеры синхронизации денормализованных полей;
--    * проверочные (валидационные) триггеры;
--    * бизнес-триггер автоматического закрытия вакансии при приёме.
--  Скрипт идемпотентен: повторный запуск не создаёт дубликатов.
-- =====================================================================
SET search_path TO kurs, public;

-- ---------------------------------------------------------------------
-- 1. Универсальная триггерная функция журналирования.
--    Пишет в audit_log тип операции, пользователя, старые и новые
--    значения строки в формате JSONB. Имя ключевого столбца
--    передаётся параметром триггера.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_audit()
RETURNS trigger
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = kurs, public, pg_temp
AS $func$
DECLARE
    v_old  jsonb;
    v_new  jsonb;
    v_pk   text := coalesce(TG_ARGV[0], 'id');
    v_id   integer;
BEGIN
    IF TG_OP <> 'INSERT' THEN
        v_old := to_jsonb(OLD);
    END IF;
    IF TG_OP <> 'DELETE' THEN
        v_new := to_jsonb(NEW);
    END IF;

    -- Парольные хеши в журнал не попадают
    IF TG_TABLE_NAME = 'users' THEN
        v_old := v_old - 'password_hash';
        v_new := v_new - 'password_hash';
    END IF;

    v_id := coalesce((v_new ->> v_pk)::integer, (v_old ->> v_pk)::integer);

    INSERT INTO kurs.audit_log (table_name, operation, record_id,
                                db_user, old_data, new_data)
    VALUES (TG_TABLE_NAME, TG_OP::kurs.audit_operation_enum, v_id,
            current_user, v_old, v_new);

    RETURN coalesce(NEW, OLD);
END;
$func$;

COMMENT ON FUNCTION kurs.f_audit() IS
    'Универсальная триггерная функция журналирования изменений в audit_log';

-- ---- Подключение аудита к таблицам ----------------------------------
DROP TRIGGER IF EXISTS trg_audit_employees ON kurs.employees;
CREATE TRIGGER trg_audit_employees
    AFTER INSERT OR UPDATE OR DELETE ON kurs.employees
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_employee');

DROP TRIGGER IF EXISTS trg_audit_departments ON kurs.departments;
CREATE TRIGGER trg_audit_departments
    AFTER INSERT OR UPDATE OR DELETE ON kurs.departments
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_department');

DROP TRIGGER IF EXISTS trg_audit_positions ON kurs.positions;
CREATE TRIGGER trg_audit_positions
    AFTER INSERT OR UPDATE OR DELETE ON kurs.positions
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_position');

DROP TRIGGER IF EXISTS trg_audit_staffing ON kurs.staffing;
CREATE TRIGGER trg_audit_staffing
    AFTER INSERT OR UPDATE OR DELETE ON kurs.staffing
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_staffing');

DROP TRIGGER IF EXISTS trg_audit_vacancies ON kurs.vacancies;
CREATE TRIGGER trg_audit_vacancies
    AFTER INSERT OR UPDATE OR DELETE ON kurs.vacancies
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_vacancy');

DROP TRIGGER IF EXISTS trg_audit_hires ON kurs.hires;
CREATE TRIGGER trg_audit_hires
    AFTER INSERT OR UPDATE OR DELETE ON kurs.hires
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_hire');

DROP TRIGGER IF EXISTS trg_audit_transfers ON kurs.transfers;
CREATE TRIGGER trg_audit_transfers
    AFTER INSERT OR UPDATE OR DELETE ON kurs.transfers
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_transfer');

DROP TRIGGER IF EXISTS trg_audit_dismissals ON kurs.dismissals;
CREATE TRIGGER trg_audit_dismissals
    AFTER INSERT OR UPDATE OR DELETE ON kurs.dismissals
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_dismissal');

DROP TRIGGER IF EXISTS trg_audit_vacations ON kurs.vacations;
CREATE TRIGGER trg_audit_vacations
    AFTER INSERT OR UPDATE OR DELETE ON kurs.vacations
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_vacation');

DROP TRIGGER IF EXISTS trg_audit_business_trips ON kurs.business_trips;
CREATE TRIGGER trg_audit_business_trips
    AFTER INSERT OR UPDATE OR DELETE ON kurs.business_trips
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_trip');

DROP TRIGGER IF EXISTS trg_audit_awards ON kurs.awards;
CREATE TRIGGER trg_audit_awards
    AFTER INSERT OR UPDATE OR DELETE ON kurs.awards
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_award');

DROP TRIGGER IF EXISTS trg_audit_users ON kurs.users;
CREATE TRIGGER trg_audit_users
    AFTER INSERT OR UPDATE OR DELETE ON kurs.users
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_user');

DROP TRIGGER IF EXISTS trg_audit_educations ON kurs.educations;
CREATE TRIGGER trg_audit_educations
    AFTER INSERT OR UPDATE OR DELETE ON kurs.educations
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_education');

DROP TRIGGER IF EXISTS trg_audit_roles ON kurs.roles;
CREATE TRIGGER trg_audit_roles
    AFTER INSERT OR UPDATE OR DELETE ON kurs.roles
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_role');

-- ---- справочники (обязательно для полного журнала) -------------------
DROP TRIGGER IF EXISTS trg_audit_locations ON kurs.locations;
CREATE TRIGGER trg_audit_locations
    AFTER INSERT OR UPDATE OR DELETE ON kurs.locations
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_location');

DROP TRIGGER IF EXISTS trg_audit_requirements ON kurs.requirements;
CREATE TRIGGER trg_audit_requirements
    AFTER INSERT OR UPDATE OR DELETE ON kurs.requirements
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_requirement');

DROP TRIGGER IF EXISTS trg_audit_vacancy_reasons ON kurs.vacancy_reasons;
CREATE TRIGGER trg_audit_vacancy_reasons
    AFTER INSERT OR UPDATE OR DELETE ON kurs.vacancy_reasons
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_vacancy_reason');

DROP TRIGGER IF EXISTS trg_audit_dismissal_reasons ON kurs.dismissal_reasons;
CREATE TRIGGER trg_audit_dismissal_reasons
    AFTER INSERT OR UPDATE OR DELETE ON kurs.dismissal_reasons
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_dismissal_reason');

DROP TRIGGER IF EXISTS trg_audit_vacation_types ON kurs.vacation_types;
CREATE TRIGGER trg_audit_vacation_types
    AFTER INSERT OR UPDATE OR DELETE ON kurs.vacation_types
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_vacation_type');

DROP TRIGGER IF EXISTS trg_audit_award_types ON kurs.award_types;
CREATE TRIGGER trg_audit_award_types
    AFTER INSERT OR UPDATE OR DELETE ON kurs.award_types
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_award_type');

DROP TRIGGER IF EXISTS trg_audit_position_requirements ON kurs.position_requirements;
CREATE TRIGGER trg_audit_position_requirements
    AFTER INSERT OR UPDATE OR DELETE ON kurs.position_requirements
    FOR EACH ROW EXECUTE FUNCTION kurs.f_audit('id_position');

-- ---------------------------------------------------------------------
-- 2. Защита журнала аудита от изменения.
--    Журнал append-only: строки можно только добавлять. Изменение и
--    удаление запрещены даже владельцу таблицы, поэтому журнал нельзя
--    «подчистить», чтобы скрыть следы изменений данных.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_protect_audit()
RETURNS trigger
LANGUAGE plpgsql
AS $func$
BEGIN
    RAISE EXCEPTION 'Журнал аудита неизменяем: операция % запрещена', TG_OP
        USING HINT = 'Записи журнала можно только добавлять.';
END;
$func$;

COMMENT ON FUNCTION kurs.f_protect_audit() IS
    'Запрет изменения и удаления записей журнала аудита (append-only)';

DROP TRIGGER IF EXISTS trg_protect_audit ON kurs.audit_log;
CREATE TRIGGER trg_protect_audit
    BEFORE UPDATE OR DELETE ON kurs.audit_log
    FOR EACH ROW EXECUTE FUNCTION kurs.f_protect_audit();

-- ---------------------------------------------------------------------
-- 2. Синхронизация денормализованных полей текущего состояния.
--    Любое изменение приказов о приёме, переводе или увольнении
--    приводит к пересчёту employees.current_position_id,
--    current_department_id и employment_status.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_sync_employee_state()
RETURNS trigger
LANGUAGE plpgsql
AS $func$
BEGIN
    IF TG_OP = 'DELETE' THEN
        CALL kurs.p_recalc_employee_state(OLD.id_employee);
        RETURN OLD;
    END IF;
    CALL kurs.p_recalc_employee_state(NEW.id_employee);
    RETURN NEW;
END;
$func$;

DROP TRIGGER IF EXISTS trg_sync_hires ON kurs.hires;
CREATE TRIGGER trg_sync_hires
    AFTER INSERT OR UPDATE OR DELETE ON kurs.hires
    FOR EACH ROW EXECUTE FUNCTION kurs.f_sync_employee_state();

DROP TRIGGER IF EXISTS trg_sync_transfers ON kurs.transfers;
CREATE TRIGGER trg_sync_transfers
    AFTER INSERT OR UPDATE OR DELETE ON kurs.transfers
    FOR EACH ROW EXECUTE FUNCTION kurs.f_sync_employee_state();

DROP TRIGGER IF EXISTS trg_sync_dismissals ON kurs.dismissals;
CREATE TRIGGER trg_sync_dismissals
    AFTER INSERT OR UPDATE OR DELETE ON kurs.dismissals
    FOR EACH ROW EXECUTE FUNCTION kurs.f_sync_employee_state();

-- ---------------------------------------------------------------------
-- 3. Проверка периода отпуска:
--    - отпуск не может начинаться раньше приёма на работу;
--    - отпуск не может выходить за дату увольнения;
--    - периоды отпусков одного сотрудника не должны пересекаться.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_check_vacation()
RETURNS trigger
LANGUAGE plpgsql
AS $func$
DECLARE
    v_hire     date;
    v_dismiss  date;
    v_overlap  integer;
BEGIN
    SELECT min(h.hire_date) INTO v_hire
      FROM kurs.hires h WHERE h.id_employee = NEW.id_employee;

    IF v_hire IS NOT NULL AND NEW.start_date < v_hire THEN
        RAISE EXCEPTION 'Дата начала отпуска (%) раньше даты приёма на работу (%)',
              NEW.start_date, v_hire;
    END IF;

    SELECT d.dismissal_date INTO v_dismiss
      FROM kurs.dismissals d
     WHERE d.id_employee = NEW.id_employee
     ORDER BY d.dismissal_date DESC LIMIT 1;

    IF v_dismiss IS NOT NULL AND NEW.end_date > v_dismiss THEN
        RAISE EXCEPTION 'Отпуск заканчивается позже даты увольнения (%)', v_dismiss;
    END IF;

    SELECT count(*) INTO v_overlap
      FROM kurs.vacations v
     WHERE v.id_employee = NEW.id_employee
       AND v.id_vacation <> coalesce(NEW.id_vacation, -1)
       AND daterange(v.start_date, v.end_date, '[]')
        && daterange(NEW.start_date, NEW.end_date, '[]');

    IF v_overlap > 0 THEN
        RAISE EXCEPTION 'Период отпуска пересекается с ранее оформленным отпуском сотрудника';
    END IF;

    RETURN NEW;
END;
$func$;

DROP TRIGGER IF EXISTS trg_check_vacation ON kurs.vacations;
CREATE TRIGGER trg_check_vacation
    BEFORE INSERT OR UPDATE ON kurs.vacations
    FOR EACH ROW EXECUTE FUNCTION kurs.f_check_vacation();

-- ---------------------------------------------------------------------
-- 4. Проверка даты приёма: не ранее 16 лет от даты рождения
--    и не позднее текущей даты.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_check_hire()
RETURNS trigger
LANGUAGE plpgsql
AS $func$
DECLARE
    v_birth date;
BEGIN
    SELECT e.birth_date INTO v_birth
      FROM kurs.employees e WHERE e.id_employee = NEW.id_employee;

    IF v_birth IS NOT NULL AND NEW.hire_date < v_birth + INTERVAL '16 years' THEN
        RAISE EXCEPTION 'Сотрудник моложе 16 лет на дату приёма (%)', NEW.hire_date;
    END IF;

    IF NEW.hire_date > current_date THEN
        RAISE EXCEPTION 'Дата приёма (%) не может быть в будущем', NEW.hire_date;
    END IF;

    RETURN NEW;
END;
$func$;

DROP TRIGGER IF EXISTS trg_check_hire ON kurs.hires;
CREATE TRIGGER trg_check_hire
    BEFORE INSERT OR UPDATE ON kurs.hires
    FOR EACH ROW EXECUTE FUNCTION kurs.f_check_hire();

-- ---------------------------------------------------------------------
-- 5. Бизнес-триггер: при приёме сотрудника на позицию автоматически
--    закрывается открытая вакансия этого отдела и должности.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_close_vacancy_on_hire()
RETURNS trigger
LANGUAGE plpgsql
AS $func$
DECLARE
    v_closed integer;
BEGIN
    UPDATE kurs.vacancies
       SET status = 'закрыта',
           close_date = NEW.hire_date
     WHERE id_department = NEW.id_department
       AND id_position   = NEW.id_position
       AND status = 'открыта'
       AND open_date <= NEW.hire_date;
    GET DIAGNOSTICS v_closed = ROW_COUNT;
    IF v_closed > 0 THEN
        RAISE NOTICE 'При приёме автоматически закрыто вакансий: %', v_closed;
    END IF;
    RETURN NEW;
END;
$func$;

DROP TRIGGER IF EXISTS trg_close_vacancy_on_hire ON kurs.hires;
CREATE TRIGGER trg_close_vacancy_on_hire
    AFTER INSERT ON kurs.hires
    FOR EACH ROW EXECUTE FUNCTION kurs.f_close_vacancy_on_hire();

-- ---------------------------------------------------------------------
-- 6. Защита от удаления отдела, в котором есть работающие сотрудники.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_protect_department()
RETURNS trigger
LANGUAGE plpgsql
AS $func$
DECLARE
    v_cnt integer;
BEGIN
    SELECT count(*) INTO v_cnt
      FROM kurs.employees e
     WHERE e.current_department_id = OLD.id_department;
    IF v_cnt > 0 THEN
        RAISE EXCEPTION 'Нельзя удалить отдел «%»: в нём числится % сотрудник(ов)',
              OLD.name, v_cnt;
    END IF;
    RETURN OLD;
END;
$func$;

DROP TRIGGER IF EXISTS trg_protect_department ON kurs.departments;
CREATE TRIGGER trg_protect_department
    BEFORE DELETE ON kurs.departments
    FOR EACH ROW EXECUTE FUNCTION kurs.f_protect_department();

-- ---------------------------------------------------------------------
-- 7. Проверка пересечения командировок с отпусками.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_check_trip()
RETURNS trigger
LANGUAGE plpgsql
AS $func$
DECLARE
    v_cnt integer;
BEGIN
    SELECT count(*) INTO v_cnt
      FROM kurs.vacations v
     WHERE v.id_employee = NEW.id_employee
       AND daterange(v.start_date, v.end_date, '[]')
        && daterange(NEW.start_date, NEW.end_date, '[]');
    IF v_cnt > 0 THEN
        RAISE EXCEPTION 'Период командировки пересекается с отпуском сотрудника';
    END IF;
    RETURN NEW;
END;
$func$;

DROP TRIGGER IF EXISTS trg_check_trip ON kurs.business_trips;
CREATE TRIGGER trg_check_trip
    BEFORE INSERT OR UPDATE ON kurs.business_trips
    FOR EACH ROW EXECUTE FUNCTION kurs.f_check_trip();

-- ---------------------------------------------------------------------
-- 8. Проверка хронологии перевода: перевод не может быть раньше
--    приёма на работу и раньше предыдущего перевода сотрудника.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_check_transfer()
RETURNS trigger
LANGUAGE plpgsql
AS $func$
DECLARE
    v_hire date;
    v_prev date;
BEGIN
    SELECT min(h.hire_date) INTO v_hire
      FROM kurs.hires h WHERE h.id_employee = NEW.id_employee;

    IF v_hire IS NULL THEN
        RAISE EXCEPTION 'Нельзя оформить перевод: у сотрудника нет приказа о приёме';
    END IF;

    IF NEW.transfer_date < v_hire THEN
        RAISE EXCEPTION 'Дата перевода (%) раньше даты приёма на работу (%)',
              NEW.transfer_date, v_hire;
    END IF;

    SELECT max(t.transfer_date) INTO v_prev
      FROM kurs.transfers t
     WHERE t.id_employee = NEW.id_employee
       AND t.id_transfer <> coalesce(NEW.id_transfer, -1);

    IF v_prev IS NOT NULL AND NEW.transfer_date < v_prev THEN
        RAISE EXCEPTION 'Дата перевода (%) раньше предыдущего перевода (%)',
              NEW.transfer_date, v_prev;
    END IF;

    RETURN NEW;
END;
$func$;

DROP TRIGGER IF EXISTS trg_check_transfer ON kurs.transfers;
CREATE TRIGGER trg_check_transfer
    BEFORE INSERT OR UPDATE ON kurs.transfers
    FOR EACH ROW EXECUTE FUNCTION kurs.f_check_transfer();

-- ---------------------------------------------------------------------
-- 9. Проверка хронологии увольнения: дата увольнения не может быть
--    раньше даты приёма на работу.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_check_dismissal()
RETURNS trigger
LANGUAGE plpgsql
AS $func$
DECLARE
    v_hire date;
BEGIN
    SELECT min(h.hire_date) INTO v_hire
      FROM kurs.hires h WHERE h.id_employee = NEW.id_employee;

    IF v_hire IS NULL THEN
        RAISE EXCEPTION 'Нельзя оформить увольнение: у сотрудника нет приказа о приёме';
    END IF;

    IF NEW.dismissal_date < v_hire THEN
        RAISE EXCEPTION 'Дата увольнения (%) раньше даты приёма на работу (%)',
              NEW.dismissal_date, v_hire;
    END IF;

    RETURN NEW;
END;
$func$;

DROP TRIGGER IF EXISTS trg_check_dismissal ON kurs.dismissals;
CREATE TRIGGER trg_check_dismissal
    BEFORE INSERT OR UPDATE ON kurs.dismissals
    FOR EACH ROW EXECUTE FUNCTION kurs.f_check_dismissal();
