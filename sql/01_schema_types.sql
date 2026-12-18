-- =====================================================================
--  Курсовой проект: информационная система «Кадровый учёт»
--  Студент: Куличков А.А.   СУБД: PostgreSQL 18
--  Скрипт 1. Создание схемы, собственных типов данных и доменов
-- =====================================================================

-- Схема проекта (все объекты размещаются только в ней)
CREATE SCHEMA IF NOT EXISTS kurs;

-- Для проверки паролей/хеширования
CREATE EXTENSION IF NOT EXISTS pgcrypto;

COMMENT ON SCHEMA kurs IS 'Схема курсового проекта «Кадровый учёт»';

-- ---------------------------------------------------------------------
--  Перечисляемые типы (ENUM) — ограничивают домен допустимых значений
--  на уровне типа, а не отдельной таблицы, и переиспользуются
--  несколькими таблицами.
-- ---------------------------------------------------------------------
CREATE TYPE kurs.gender_enum AS ENUM ('М', 'Ж');
COMMENT ON TYPE kurs.gender_enum IS 'Пол сотрудника';

CREATE TYPE kurs.marital_status_enum AS ENUM (
    'не состоит в браке',
    'состоит в браке',
    'разведён(а)',
    'вдовец (вдова)'
);
COMMENT ON TYPE kurs.marital_status_enum IS 'Семейное положение';

CREATE TYPE kurs.education_level_enum AS ENUM (
    'среднее',
    'среднее профессиональное',
    'высшее (бакалавриат)',
    'высшее (специалитет)',
    'высшее (магистратура)',
    'кандидат наук',
    'доктор наук'
);
COMMENT ON TYPE kurs.education_level_enum IS 'Уровень образования';

CREATE TYPE kurs.vacancy_status_enum AS ENUM ('открыта', 'закрыта');
COMMENT ON TYPE kurs.vacancy_status_enum IS 'Статус вакансии';

CREATE TYPE kurs.employment_rate_enum AS ENUM ('полная', 'неполная');
COMMENT ON TYPE kurs.employment_rate_enum IS 'Ставка при приёме на работу';

CREATE TYPE kurs.employment_status_enum AS ENUM ('работает', 'уволен');
COMMENT ON TYPE kurs.employment_status_enum IS 'Текущий статус занятости сотрудника';

CREATE TYPE kurs.position_category_enum AS ENUM (
    'руководители',
    'специалисты',
    'служащие',
    'рабочие'
);
COMMENT ON TYPE kurs.position_category_enum IS
    'Категория должности (классификация по характеру труда)';

CREATE TYPE kurs.audit_operation_enum AS ENUM ('INSERT', 'UPDATE', 'DELETE');
COMMENT ON TYPE kurs.audit_operation_enum IS
    'Тип операции изменения данных в журнале аудита';

CREATE TYPE kurs.alert_severity_enum AS ENUM ('critical', 'warning', 'notice', 'info');
COMMENT ON TYPE kurs.alert_severity_enum IS
    'Степень важности события в ленте «Кадровый пульс»';

-- ---------------------------------------------------------------------
--  Домены — типы с общей проверкой, применяемой во всех столбцах
-- ---------------------------------------------------------------------
CREATE DOMAIN kurs.money_amount AS NUMERIC(12, 2)
    CHECK (VALUE >= 0);
COMMENT ON DOMAIN kurs.money_amount IS 'Денежная сумма (оклад), неотрицательная, 2 знака после запятой';

CREATE DOMAIN kurs.inn_type AS VARCHAR(12)
    CHECK (VALUE ~ '^[0-9]{12}$');
COMMENT ON DOMAIN kurs.inn_type IS 'ИНН физического лица: ровно 12 цифр';

CREATE DOMAIN kurs.snils_type AS VARCHAR(14)
    CHECK (VALUE ~ '^[0-9]{3}-[0-9]{3}-[0-9]{3} [0-9]{2}$');
COMMENT ON DOMAIN kurs.snils_type IS 'СНИЛС в формате 123-456-789 01';

CREATE DOMAIN kurs.person_name AS VARCHAR(50)
    CHECK (length(btrim(VALUE)) >= 1);
COMMENT ON DOMAIN kurs.person_name IS 'Непустое имя/фамилия/отчество длиной до 50 символов';
