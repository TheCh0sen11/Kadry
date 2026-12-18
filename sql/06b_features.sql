SET search_path TO kurs, public;

-- =====================================================================
--  ХРАНИМЫЙ КОД, ДОБАВЛЕННЫЙ ДЛЯ ФУНКЦИЙ ПРИЛОЖЕНИЯ
-- =====================================================================

-- ---------------------------------------------------------------------
-- f_global_search — единый поиск по всем объектам базы данных.
--   Возвращает до 200 наиболее релевантных совпадений с указанием
--   сущности и представления, которое надо открыть.
--   Ранжирование: точное совпадение заголовка — 1,0; совпадение
--   с начала — 0,8; вхождение — 0,6; полнотекстовое совпадение —
--   ts_rank; совпадение только по реквизитам (приказ) — 0,2.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION kurs.f_global_search(p_text text)
RETURNS TABLE (entity      text,
               record_id   integer,
               title       text,
               detail      text,
               rank_score  real,
               open_view   text)
LANGUAGE plpgsql
STABLE
AS $func$
DECLARE
    v_text text := btrim(coalesce(p_text, ''));
    v_pat  text;
    v_tsq  tsquery;
BEGIN
    IF length(v_text) < 2 THEN
        RETURN;
    END IF;
    v_pat := '%' || replace(replace(v_text, '%', ''), '_', '') || '%';
    v_tsq := plainto_tsquery('russian'::regconfig, v_text);

    RETURN QUERY
    -- 1. Сотрудники: ФИО, телефон, e-mail, табельный номер
    SELECT 'Сотрудник'::text,
           e.id_employee,
           (e.last_name || ' ' || e.first_name ||
               coalesce(' ' || e.middle_name, ''))::text                                    AS title,
           ('Таб. № ' || e.personnel_number || '  ·  ' ||
               coalesce(p.name, 'без должности') || '  ·  ' ||
               coalesce(d.name, 'без отдела'))::text,
           (CASE
                WHEN (e.last_name || ' ' || e.first_name || coalesce(' ' || e.middle_name, ''))
                     ILIKE v_text || '%' THEN 0.8
                WHEN (e.last_name || ' ' || e.first_name || coalesce(' ' || e.middle_name, ''))
                     ILIKE v_pat THEN 0.6
                WHEN e.phone ILIKE v_pat OR e.email ILIKE v_pat
                     OR e.personnel_number::text ILIKE v_pat THEN 0.5
                ELSE ts_rank(to_tsvector('russian'::regconfig,
                                e.last_name || ' ' || e.first_name ||
                                coalesce(' ' || e.middle_name, '')), v_tsq)
            END)::real,
           'v_employees_full'::text
      FROM kurs.employees e
      LEFT JOIN kurs.positions   p ON p.id_position = e.current_position_id
      LEFT JOIN kurs.departments d ON d.id_department = e.current_department_id
     WHERE to_tsvector('russian'::regconfig,
                       e.last_name || ' ' || e.first_name ||
                       coalesce(' ' || e.middle_name, '')) @@ v_tsq
        OR e.phone ILIKE v_pat
        OR e.email ILIKE v_pat
        OR e.personnel_number::text ILIKE v_pat

    UNION ALL
    -- 2. Должности
    SELECT 'Должность'::text,
           p.id_position,
           p.name::text,
           ('Категория: ' || p.category::text || '  ·  оклад ' ||
               to_char(p.min_salary, 'FM999999990') || '–' ||
               to_char(p.max_salary, 'FM999999990'))::text,
           (CASE
                WHEN p.name ILIKE v_text || '%' THEN 0.8
                WHEN p.name ILIKE v_pat THEN 0.6
                ELSE ts_rank(to_tsvector('russian'::regconfig, p.name), v_tsq)
            END)::real,
           'v_positions'::text
      FROM kurs.positions p
     WHERE to_tsvector('russian'::regconfig, p.name) @@ v_tsq
        OR p.name ILIKE v_pat

    UNION ALL
    -- 3. Подразделения
    SELECT 'Подразделение'::text,
           d.id_department,
           d.name::text,
           ('Местонахождение: ' || coalesce(l.address, '—') ||
               '  ·  сотрудников: ' || kurs.f_department_headcount(d.id_department))::text,
           (CASE
                WHEN d.name ILIKE v_text || '%' THEN 0.8
                WHEN d.name ILIKE v_pat THEN 0.6
                WHEN coalesce(l.address, '') ILIKE v_pat THEN 0.4
                ELSE ts_rank(to_tsvector('russian'::regconfig, d.name), v_tsq)
            END)::real,
           'v_departments_full'::text
      FROM kurs.departments d
      LEFT JOIN kurs.locations l ON l.id_location = d.id_location
     WHERE to_tsvector('russian'::regconfig, d.name) @@ v_tsq
        OR d.name ILIKE v_pat
        OR coalesce(l.address, '') ILIKE v_pat

    UNION ALL
    -- 4. Приказы: приём, перевод, увольнение
    SELECT 'Приказ о приёме'::text,
           h.id_hire,
           ('Приказ № ' || h.order_number || ' от ' ||
               to_char(h.order_date, 'DD.MM.YYYY'))::text,
           (coalesce(kurs.f_full_name(h.id_employee), '—') || '  ·  ' ||
               coalesce(p.name, '—') || '  ·  ' || coalesce(d.name, '—'))::text,
           (CASE WHEN h.order_number::text = v_text THEN 1.0 ELSE 0.2 END)::real,
           'hires'::text
      FROM kurs.hires h
      LEFT JOIN kurs.positions   p ON p.id_position = h.id_position
      LEFT JOIN kurs.departments d ON d.id_department = h.id_department
     WHERE h.order_number::text = v_text
        OR (coalesce(p.name, '') || ' ' || coalesce(d.name, '')) ILIKE v_pat
        OR coalesce(kurs.f_full_name(h.id_employee), '') ILIKE v_pat

    UNION ALL
    SELECT 'Приказ о переводе'::text,
           t.id_transfer,
           ('Приказ № ' || t.order_number || ' от ' ||
               to_char(t.order_date, 'DD.MM.YYYY'))::text,
           (coalesce(kurs.f_full_name(t.id_employee), '—') || '  ·  ' ||
               coalesce(t.reason, 'перевод'))::text,
           (CASE WHEN t.order_number::text = v_text THEN 1.0 ELSE 0.2 END)::real,
           'transfers'::text
      FROM kurs.transfers t
     WHERE t.order_number::text = v_text
        OR coalesce(t.reason, '') ILIKE v_pat
        OR coalesce(kurs.f_full_name(t.id_employee), '') ILIKE v_pat

    UNION ALL
    SELECT 'Приказ об увольнении'::text,
           ds.id_dismissal,
           ('Приказ № ' || ds.order_number || ' от ' ||
               to_char(ds.order_date, 'DD.MM.YYYY'))::text,
           (coalesce(kurs.f_full_name(ds.id_employee), '—') || '  ·  ' ||
               coalesce(dr.name, '—'))::text,
           (CASE WHEN ds.order_number::text = v_text THEN 1.0 ELSE 0.2 END)::real,
           'dismissals'::text
      FROM kurs.dismissals ds
      LEFT JOIN kurs.dismissal_reasons dr ON dr.id_dismissal_reason = ds.id_dismissal_reason
     WHERE ds.order_number::text = v_text
        OR coalesce(dr.name, '') ILIKE v_pat
        OR coalesce(kurs.f_full_name(ds.id_employee), '') ILIKE v_pat

    UNION ALL
    -- 5. Вакансии
    SELECT 'Вакансия'::text,
           v.id_vacancy,
           (p.name || ' (' || d.name || ')')::text,
           ('Статус: ' || v.status::text || '  ·  открыта ' ||
               to_char(v.open_date, 'DD.MM.YYYY'))::text,
           (CASE
                WHEN p.name ILIKE v_text || '%' THEN 0.7
                WHEN p.name ILIKE v_pat OR d.name ILIKE v_pat THEN 0.5
                ELSE 0.3
            END)::real,
           'v_vacancies_open'::text
      FROM kurs.vacancies v
      JOIN kurs.positions   p ON p.id_position = v.id_position
      JOIN kurs.departments d ON d.id_department = v.id_department
     WHERE p.name ILIKE v_pat OR d.name ILIKE v_pat

    ORDER BY 5 DESC, 1, 3
    LIMIT 200;
END;
$func$;

COMMENT ON FUNCTION kurs.f_global_search(text) IS
    'Единый (полнотекстовый) поиск по сотрудникам, должностям, отделам, приказам и вакансиям';

-- ---------------------------------------------------------------------
-- p_restore_record — восстановление состояния записи по журналу аудита.
--   p_table  — имя таблицы (только из белого списка);
--   p_log_id — идентификатор записи журнала audit_log.
--   Для операции INSERT запись удаляется, для DELETE — восстанавливается,
--   для UPDATE — возвращаются прежние значения изменённых столбцов.
-- ---------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE kurs.p_restore_record(p_table text, p_log_id bigint)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = kurs, public, pg_temp
AS $proc$
DECLARE
    r          kurs.audit_log;
    v_pk       text;
    v_sets     text;
    v_affected integer;
BEGIN
    IF p_table NOT IN ('employees', 'departments', 'positions', 'locations',
                       'staffing', 'vacancies', 'hires', 'transfers',
                       'dismissals', 'vacations', 'business_trips', 'awards',
                       'educations', 'requirements', 'roles', 'users',
                       'vacancy_reasons', 'dismissal_reasons',
                       'vacation_types', 'award_types') THEN
        RAISE EXCEPTION 'Восстановление для таблицы «%» не поддерживается', p_table;
    END IF;

    SELECT * INTO r FROM kurs.audit_log WHERE id_log = p_log_id;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Запись журнала № % не найдена', p_log_id;
    END IF;
    IF r.table_name <> p_table THEN
        RAISE EXCEPTION 'Запись журнала № % относится к таблице «%»', p_log_id, r.table_name;
    END IF;

    SELECT a.attname INTO v_pk
      FROM pg_constraint c
      JOIN pg_attribute a ON a.attrelid = c.conrelid AND a.attnum = c.conkey[1]
     WHERE c.conrelid = format('kurs.%I', p_table)::regclass
       AND c.contype = 'p';

    BEGIN
        IF r.operation = 'INSERT' THEN
            EXECUTE format('DELETE FROM kurs.%I WHERE %I = $1', p_table, v_pk)
                USING r.record_id;
            GET DIAGNOSTICS v_affected = ROW_COUNT;
            RAISE NOTICE 'Отменено добавление: удалено строк %', v_affected;

        ELSIF r.operation = 'DELETE' THEN
            EXECUTE format(
                'INSERT INTO kurs.%I SELECT * FROM jsonb_populate_record(NULL::kurs.%I, $1)',
                p_table, p_table) USING r.old_data;
            RAISE NOTICE 'Восстановлена удалённая строка';

        ELSE
            SELECT string_agg(format('%I = n.%I', k.key, k.key), ', ')
              INTO v_sets
              FROM jsonb_object_keys(coalesce(r.old_data, '{}'::jsonb)) AS k(key)
             WHERE (r.new_data -> k.key) IS DISTINCT FROM (r.old_data -> k.key);

            IF v_sets IS NULL THEN
                RAISE NOTICE 'Изменений, требующих отката, нет';
                RETURN;
            END IF;

            EXECUTE format(
                'UPDATE kurs.%I t SET %s ' ||
                'FROM (SELECT * FROM jsonb_populate_record(NULL::kurs.%I, $1)) n ' ||
                'WHERE t.%I = n.%I',
                p_table, v_sets, p_table, v_pk, v_pk) USING r.old_data;
            GET DIAGNOSTICS v_affected = ROW_COUNT;
            RAISE NOTICE 'Восстановлены прежние значения, изменено строк: %', v_affected;
        END IF;
    EXCEPTION
        WHEN others THEN
            RAISE EXCEPTION 'Восстановление невозможно: %', SQLERRM;
    END;
END;
$proc$;

COMMENT ON PROCEDURE kurs.p_restore_record(text, bigint) IS
    'Откат изменения записи по журналу аудита (машина времени)';
