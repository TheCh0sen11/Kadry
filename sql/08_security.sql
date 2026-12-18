-- =====================================================================
--  Курсовой проект: информационная система «Кадровый учёт»
--  Скрипт 8. Методы защиты базы данных
--    * защита паролем (bcrypt-хеширование через pgcrypto);
--    * разграничение прав доступа (роли, GRANT/REVOKE, представления);
--    * ограничение доступа к строкам (Row-Level Security);
--    * маскирование персональных данных;
--    * поддержание целостности (ограничения и триггеры);
--    * журналирование действий (audit_log).
-- =====================================================================
SET search_path TO kurs, public;

-- ---------------------------------------------------------------------
-- 4.1. Создание ролей СУБД
--   Роли создаёт администратор БД (требуется привилегия CREATEROLE).
--   Скрипт безопасен для повторного запуска и не прерывается, если
--   у текущего пользователя недостаточно прав.
-- ---------------------------------------------------------------------
DO $$
DECLARE
    r text;
    roles text[] := ARRAY['kurs_admin', 'kurs_moderator', 'kurs_user'];
BEGIN
    FOREACH r IN ARRAY roles LOOP
        IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = r) THEN
            BEGIN
                EXECUTE format('CREATE ROLE %I NOLOGIN', r);
                RAISE NOTICE 'Роль % создана', r;
            EXCEPTION WHEN insufficient_privilege THEN
                RAISE NOTICE 'Роль % не создана: нет привилегии CREATEROLE '
                             '(скрипт выполняется не администратором)', r;
            END;
        END IF;
    END LOOP;
END;
$$;

-- ---------------------------------------------------------------------
-- 4.2. Привилегии на схему и объекты
--   Принцип минимальных привилегий: PUBLIC не имеет прав на таблицы,
--   доступ выдаётся только через представления и функции.
-- ---------------------------------------------------------------------
REVOKE ALL ON SCHEMA kurs FROM PUBLIC;
GRANT  USAGE ON SCHEMA kurs TO PUBLIC;

-- Прямой доступ к базовым таблицам для PUBLIC закрыт
REVOKE ALL ON ALL TABLES    IN SCHEMA kurs FROM PUBLIC;
REVOKE ALL ON ALL SEQUENCES IN SCHEMA kurs FROM PUBLIC;
REVOKE ALL ON ALL FUNCTIONS IN SCHEMA kurs FROM PUBLIC;

-- Через представление без персональных данных — только чтение
GRANT SELECT ON kurs.v_employees_public TO PUBLIC;

-- Аутентификация разрешена всем (иначе вход в приложение невозможен)
GRANT EXECUTE ON FUNCTION kurs.f_auth(text, text) TO PUBLIC;

-- ---------------------------------------------------------------------
--   Матрица привилегий ролей (выполняется, только если роли созданы)
-- ---------------------------------------------------------------------
DO $$
DECLARE
    stmt text;
BEGIN
    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'kurs_admin') THEN
        EXECUTE 'GRANT ALL PRIVILEGES ON ALL TABLES    IN SCHEMA kurs TO kurs_admin';
        EXECUTE 'GRANT ALL PRIVILEGES ON ALL SEQUENCES IN SCHEMA kurs TO kurs_admin';
        EXECUTE 'GRANT ALL PRIVILEGES ON ALL FUNCTIONS IN SCHEMA kurs TO kurs_admin';
        RAISE NOTICE 'Привилегии роли kurs_admin выданы';
    ELSE
        RAISE NOTICE 'kurs_admin отсутствует — выдача привилегий пропущена';
    END IF;

    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'kurs_moderator') THEN
        EXECUTE 'GRANT SELECT, INSERT, UPDATE, DELETE ON
                    kurs.employees, kurs.educations, kurs.hires, kurs.transfers,
                    kurs.dismissals, kurs.vacations, kurs.business_trips,
                    kurs.awards, kurs.vacancies, kurs.staffing
                 TO kurs_moderator';
        EXECUTE 'GRANT SELECT ON
                    kurs.positions, kurs.departments, kurs.locations,
                    kurs.requirements, kurs.position_requirements,
                    kurs.vacation_types, kurs.award_types,
                    kurs.vacancy_reasons, kurs.dismissal_reasons,
                    kurs.roles
                 TO kurs_moderator';
        EXECUTE 'GRANT USAGE ON ALL SEQUENCES IN SCHEMA kurs TO kurs_moderator';
        RAISE NOTICE 'Привилегии роли kurs_moderator выданы';
    ELSE
        RAISE NOTICE 'kurs_moderator отсутствует — выдача привилегий пропущена';
    END IF;

    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'kurs_user') THEN
        EXECUTE 'GRANT SELECT ON
                    kurs.v_employees_public, kurs.v_departments_full,
                    kurs.v_positions, kurs.v_vacancies_open,
                    kurs.v_staffing_occupancy, kurs.v_vacation_schedule,
                    kurs.v_awards_full, kurs.v_business_trips_full,
                    kurs.v_department_report
                 TO kurs_user';
        EXECUTE 'GRANT EXECUTE ON FUNCTION kurs.f_auth(text, text) TO kurs_user';
        RAISE NOTICE 'Привилегии роли kurs_user выданы';
    ELSE
        RAISE NOTICE 'kurs_user отсутствует — выдача привилегий пропущена';
    END IF;
END;
$$;

-- ---------------------------------------------------------------------
-- 4.3. Ограничение доступа к строкам (Row-Level Security)
--   Демонстрация на таблице отпусков: сотрудник видит только свои
--   отпуска, кадровая служба и администратор — все.
--   Приложение устанавливает параметры сессии:
--       SET kurs.app_role = 'employee';
--       SET kurs.employee_id = '5';
-- ---------------------------------------------------------------------
ALTER TABLE kurs.vacations ENABLE ROW LEVEL SECURITY;
ALTER TABLE kurs.vacations FORCE  ROW LEVEL SECURITY;

DROP POLICY IF EXISTS pol_vacations_access ON kurs.vacations;
CREATE POLICY pol_vacations_access ON kurs.vacations
    FOR ALL
    USING (
        -- параметры сессии не заданы: доступ получает владелец/АБД
        current_setting('kurs.app_role', true) IS NULL
        OR current_setting('kurs.app_role', true) IN ('admin', 'hr')
        -- сотрудник видит только собственные отпуска
        OR id_employee = nullif(current_setting('kurs.employee_id', true), '')::integer
    )
    WITH CHECK (
        current_setting('kurs.app_role', true) IS NULL
        OR current_setting('kurs.app_role', true) IN ('admin', 'hr')
        OR id_employee = nullif(current_setting('kurs.employee_id', true), '')::integer
    );

COMMENT ON POLICY pol_vacations_access ON kurs.vacations IS
    'RLS: сотрудник — только свои отпуска; hr/admin — все';

-- ---------------------------------------------------------------------
-- 4.4. Маскирование персональных данных
--   Функции для вывода данных в отчётах и представлениях без
--   раскрытия полных значений.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_mask_passport(p_series text, p_number text)
RETURNS text
LANGUAGE sql
IMMUTABLE
AS $func$
    SELECT CASE
             WHEN p_series IS NULL OR p_number IS NULL THEN '—'
             ELSE p_series || ' ' || left(p_number, 2) || '**' || right(p_number, 2)
           END;
$func$;

COMMENT ON FUNCTION kurs.f_mask_passport(text, text) IS
    'Маскирование паспортных данных: 4501 10**37';

CREATE OR REPLACE FUNCTION kurs.f_mask_snils(p_snils text)
RETURNS text
LANGUAGE sql
IMMUTABLE
AS $func$
    SELECT CASE
             WHEN p_snils IS NULL THEN '—'
             ELSE '***-***-' || substr(p_snils, 9, 3) || ' ' || right(p_snils, 2)
           END;
$func$;

COMMENT ON FUNCTION kurs.f_mask_snils(text) IS
    'Маскирование СНИЛС: ***-***-789 01';

-- ---------------------------------------------------------------------
-- 4.5. Управление паролями
--   Пароль в открытом виде не хранится ни в таблице, ни в журнале.
--   Хеш вычисляется алгоритмом bcrypt (gen_salt('bf', 8)).
-- ---------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE kurs.p_reset_password(p_login    text,
                                                  p_password text)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = kurs, public, pg_temp
AS $proc$
BEGIN
    IF length(p_password) < 8 THEN
        RAISE EXCEPTION 'Пароль должен содержать не менее 8 символов';
    END IF;

    UPDATE kurs.users
       SET password_hash = crypt(p_password, gen_salt('bf', 8))
     WHERE login = lower(p_login);

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Пользователь % не найден', p_login;
    END IF;
END;
$proc$;

-- Проверка стойкости: хеши одного пароля различаются (соль уникальна)
CREATE OR REPLACE FUNCTION kurs.f_password_salt_demo(p_password text)
RETURNS TABLE (hash_1 text, hash_2 text, hashes_equal boolean)
LANGUAGE sql
AS $func$
    SELECT h1, h2, h1 = h2
      FROM (SELECT crypt(p_password, gen_salt('bf', 8)) AS h1,
                   crypt(p_password, gen_salt('bf', 8)) AS h2) t;
$func$;

-- ---------------------------------------------------------------------
-- 4.6. Представление состояния защиты
-- ---------------------------------------------------------------------
CREATE OR REPLACE VIEW kurs.v_security_state AS
SELECT c.relname                                   AS object_name,
       c.relkind                                   AS object_kind,
       c.relrowsecurity                            AS rls_enabled,
       c.relforcerowsecurity                       AS rls_forced,
       (SELECT count(*) FROM pg_policy p
         WHERE p.polrelid = c.oid)                 AS policies_count,
       pg_get_userbyid(c.relowner)                 AS owner
FROM pg_class c
JOIN pg_namespace n ON n.oid = c.relnamespace
WHERE n.nspname = 'kurs'
  AND c.relkind IN ('r', 'v', 'p')
ORDER BY c.relrowsecurity DESC, c.relname;

COMMENT ON VIEW kurs.v_security_state IS
    'Состояние защиты объектов схемы: RLS, число политик, владелец';
