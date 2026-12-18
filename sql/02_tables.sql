-- =====================================================================
--  Курсовой проект: информационная система «Кадровый учёт»
--  Скрипт 2. Создание таблиц базы данных (листинг Б.1)
-- =====================================================================
SET search_path TO kurs, public;

-- ---------------------------------------------------------------------
-- Таблица 7. Местонахождение (locations)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.locations (
    id_location   SERIAL       NOT NULL,
    address       VARCHAR(200) NOT NULL,
    note          VARCHAR(100),
    CONSTRAINT pk_locations PRIMARY KEY (id_location),
    CONSTRAINT uq_locations_address UNIQUE (address)
);
COMMENT ON TABLE  kurs.locations IS 'Справочник местонахождений (адресов) подразделений';
COMMENT ON COLUMN kurs.locations.address IS 'Полный адрес: город, улица, дом';

-- ---------------------------------------------------------------------
-- Таблица 1. Сотрудник (employees)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.employees (
    id_employee           SERIAL        NOT NULL,
    personnel_number      INTEGER       NOT NULL,
    last_name             kurs.person_name NOT NULL,
    first_name            kurs.person_name NOT NULL,
    middle_name           kurs.person_name,
    gender                kurs.gender_enum NOT NULL,
    birth_date            DATE          NOT NULL,
    passport_series       VARCHAR(4),
    passport_number       VARCHAR(6),
    passport_issued_by    VARCHAR(150),
    passport_issue_date   DATE,
    inn                   kurs.inn_type,
    snils                 kurs.snils_type,
    registration_address  VARCHAR(200),
    phone                 VARCHAR(20),
    email                 VARCHAR(50),
    marital_status        kurs.marital_status_enum,
    career_start_date     DATE,
    -- Денормализованные поля текущего состояния (синхронизируются триггерами)
    current_position_id   INTEGER,
    current_department_id INTEGER,
    employment_status     kurs.employment_status_enum NOT NULL DEFAULT 'работает',
    CONSTRAINT pk_employees PRIMARY KEY (id_employee),
    CONSTRAINT uq_employees_personnel_number UNIQUE (personnel_number),
    CONSTRAINT uq_employees_inn UNIQUE (inn),
    CONSTRAINT uq_employees_snils UNIQUE (snils),
    CONSTRAINT chk_employees_birth_date CHECK (birth_date > DATE '1900-01-01'),
    CONSTRAINT chk_employees_passport CHECK (
        (passport_series IS NULL AND passport_number IS NULL)
        OR (passport_series ~ '^[0-9]{4}$' AND passport_number ~ '^[0-9]{6}$')),
    CONSTRAINT chk_employees_email CHECK (
        email IS NULL OR email ~ '^[^@[:space:]]+@[^@[:space:]]+[.][^@[:space:]]+$'),
    CONSTRAINT chk_employees_phone CHECK (
        phone IS NULL OR phone ~ '^[+0-9()[:space:]-]{5,20}$'),
    CONSTRAINT chk_employees_career CHECK (
        career_start_date IS NULL OR career_start_date >= birth_date + INTERVAL '16 years')
);
COMMENT ON TABLE  kurs.employees IS 'Сотрудники предприятия (табельный учёт)';
COMMENT ON COLUMN kurs.employees.personnel_number IS 'Табельный номер — естественный уникальный ключ';
COMMENT ON COLUMN kurs.employees.current_position_id IS 'Денормализация: текущая должность (синхронизируется триггерами)';
COMMENT ON COLUMN kurs.employees.current_department_id IS 'Денормализация: текущий отдел (синхронизируется триггерами)';
COMMENT ON COLUMN kurs.employees.employment_status IS 'Денормализация: работает / уволен';

-- ---------------------------------------------------------------------
-- Таблица 2. Образование (educations)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.educations (
    id_education    SERIAL       NOT NULL,
    id_employee     INTEGER      NOT NULL,
    education_level kurs.education_level_enum NOT NULL,
    institution     VARCHAR(150) NOT NULL,
    specialty       VARCHAR(100),
    graduation_year INTEGER      NOT NULL,
    document_series VARCHAR(10),
    document_number VARCHAR(20),
    CONSTRAINT pk_educations PRIMARY KEY (id_education),
    CONSTRAINT fk_educations_employees FOREIGN KEY (id_employee)
        REFERENCES kurs.employees (id_employee) ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT chk_educations_year CHECK (graduation_year BETWEEN 1950 AND 2100),
    CONSTRAINT chk_educations_document CHECK (
        (document_series IS NULL AND document_number IS NULL)
        OR (document_series IS NOT NULL AND document_number IS NOT NULL))
);
COMMENT ON TABLE kurs.educations IS 'Сведения об образовании сотрудников';

-- ---------------------------------------------------------------------
-- Таблица 6. Отдел (departments)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.departments (
    id_department    SERIAL       NOT NULL,
    name             VARCHAR(100) NOT NULL,
    phone            VARCHAR(20),
    id_location      INTEGER      NOT NULL,
    head_employee_id INTEGER,
    CONSTRAINT pk_departments PRIMARY KEY (id_department),
    CONSTRAINT uq_departments_name UNIQUE (name),
    CONSTRAINT fk_departments_locations FOREIGN KEY (id_location)
        REFERENCES kurs.locations (id_location) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT chk_departments_phone CHECK (
        phone IS NULL OR phone ~ '^[+0-9()[:space:]-]{5,20}$')
);
COMMENT ON TABLE  kurs.departments IS 'Структурные подразделения предприятия';
COMMENT ON COLUMN kurs.departments.head_employee_id IS 'Руководитель отдела (сотрудник)';

-- ---------------------------------------------------------------------
-- Таблица 3. Должность (positions)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.positions (
    id_position SERIAL       NOT NULL,
    name        VARCHAR(100) NOT NULL,
    min_salary  kurs.money_amount NOT NULL,
    max_salary  kurs.money_amount NOT NULL,
    category    kurs.position_category_enum,
    CONSTRAINT pk_positions PRIMARY KEY (id_position),
    CONSTRAINT uq_positions_name UNIQUE (name),
    CONSTRAINT chk_positions_salary CHECK (min_salary <= max_salary),
    CONSTRAINT chk_positions_min_salary CHECK (min_salary > 0)
);
COMMENT ON TABLE  kurs.positions IS 'Должности (штатные наименования)';
COMMENT ON COLUMN kurs.positions.category IS 'Категория: руководители / специалисты / служащие / рабочие';

-- ---------------------------------------------------------------------
-- Таблица 4. Требование (requirements)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.requirements (
    id_requirement SERIAL       NOT NULL,
    name           VARCHAR(100) NOT NULL,
    description    VARCHAR(255),
    CONSTRAINT pk_requirements PRIMARY KEY (id_requirement),
    CONSTRAINT uq_requirements_name UNIQUE (name)
);
COMMENT ON TABLE kurs.requirements IS 'Требования, предъявляемые к должностям';

-- ---------------------------------------------------------------------
-- Таблица 5. Должность_Требование (position_requirements)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.position_requirements (
    id_position    INTEGER NOT NULL,
    id_requirement INTEGER NOT NULL,
    CONSTRAINT pk_position_requirements PRIMARY KEY (id_position, id_requirement),
    CONSTRAINT fk_position_requirements_positions FOREIGN KEY (id_position)
        REFERENCES kurs.positions (id_position) ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT fk_position_requirements_requirements FOREIGN KEY (id_requirement)
        REFERENCES kurs.requirements (id_requirement) ON UPDATE CASCADE ON DELETE CASCADE
);
COMMENT ON TABLE kurs.position_requirements IS 'Связь «многие ко многим»: должность — требование';

-- ---------------------------------------------------------------------
-- Таблица 8. Штатное_расписание (staffing)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.staffing (
    id_staffing   SERIAL      NOT NULL,
    id_department INTEGER     NOT NULL,
    id_position   INTEGER     NOT NULL,
    headcount     SMALLINT    NOT NULL DEFAULT 1,
    salary        kurs.money_amount NOT NULL,
    approval_date DATE        NOT NULL,
    CONSTRAINT pk_staffing PRIMARY KEY (id_staffing),
    CONSTRAINT uq_staffing_department_position UNIQUE (id_department, id_position),
    CONSTRAINT fk_staffing_departments FOREIGN KEY (id_department)
        REFERENCES kurs.departments (id_department) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_staffing_positions FOREIGN KEY (id_position)
        REFERENCES kurs.positions (id_position) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT chk_staffing_headcount CHECK (headcount BETWEEN 1 AND 999),
    CONSTRAINT chk_staffing_salary CHECK (salary > 0)
);
COMMENT ON TABLE kurs.staffing IS 'Штатное расписание: позиция «отдел + должность»';

-- ---------------------------------------------------------------------
-- Таблица 10. Справочник причин открытия вакансий (vacancy_reasons)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.vacancy_reasons (
    id_vacancy_reason SERIAL       NOT NULL,
    name              VARCHAR(100) NOT NULL,
    CONSTRAINT pk_vacancy_reasons PRIMARY KEY (id_vacancy_reason),
    CONSTRAINT uq_vacancy_reasons_name UNIQUE (name)
);
COMMENT ON TABLE kurs.vacancy_reasons IS 'Справочник причин открытия вакансий';

-- ---------------------------------------------------------------------
-- Таблица 9. Вакансия (vacancies)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.vacancies (
    id_vacancy        SERIAL       NOT NULL,
    id_position       INTEGER      NOT NULL,
    id_department     INTEGER      NOT NULL,
    open_date         DATE         NOT NULL,
    id_vacancy_reason INTEGER,
    status            kurs.vacancy_status_enum NOT NULL DEFAULT 'открыта',
    close_date        DATE,
    CONSTRAINT pk_vacancies PRIMARY KEY (id_vacancy),
    CONSTRAINT fk_vacancies_positions FOREIGN KEY (id_position)
        REFERENCES kurs.positions (id_position) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_vacancies_departments FOREIGN KEY (id_department)
        REFERENCES kurs.departments (id_department) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_vacancies_vacancy_reasons FOREIGN KEY (id_vacancy_reason)
        REFERENCES kurs.vacancy_reasons (id_vacancy_reason) ON UPDATE CASCADE ON DELETE SET NULL,
    CONSTRAINT chk_vacancies_close_date CHECK (
        (status = 'открыта' AND close_date IS NULL)
        OR (status = 'закрыта' AND close_date IS NOT NULL AND close_date >= open_date))
);
COMMENT ON TABLE kurs.vacancies IS 'Вакансии (открытые и закрытые позиции)';

-- ---------------------------------------------------------------------
-- Таблица 11. Приём_на_работу (hires)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.hires (
    id_hire          SERIAL      NOT NULL,
    order_number     INTEGER     NOT NULL,
    id_employee      INTEGER     NOT NULL,
    id_position      INTEGER     NOT NULL,
    id_department    INTEGER     NOT NULL,
    hire_date        DATE        NOT NULL,
    order_date       DATE        NOT NULL,
    rate             kurs.employment_rate_enum NOT NULL DEFAULT 'полная',
    probation_months SMALLINT    NOT NULL DEFAULT 0,
    CONSTRAINT pk_hires PRIMARY KEY (id_hire),
    CONSTRAINT uq_hires_order_employee UNIQUE (order_number, id_employee),
    CONSTRAINT fk_hires_employees FOREIGN KEY (id_employee)
        REFERENCES kurs.employees (id_employee) ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT fk_hires_positions FOREIGN KEY (id_position)
        REFERENCES kurs.positions (id_position) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_hires_departments FOREIGN KEY (id_department)
        REFERENCES kurs.departments (id_department) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT chk_hires_probation CHECK (probation_months BETWEEN 0 AND 12),
    CONSTRAINT chk_hires_order_date CHECK (order_date <= hire_date + 30)
);
COMMENT ON TABLE kurs.hires IS 'Приёмы на работу (приказы о приёме)';

-- ---------------------------------------------------------------------
-- Таблица 13. Справочник причин увольнения (dismissal_reasons)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.dismissal_reasons (
    id_dismissal_reason SERIAL       NOT NULL,
    name                VARCHAR(100) NOT NULL,
    CONSTRAINT pk_dismissal_reasons PRIMARY KEY (id_dismissal_reason),
    CONSTRAINT uq_dismissal_reasons_name UNIQUE (name)
);
COMMENT ON TABLE kurs.dismissal_reasons IS 'Справочник причин увольнения';

-- ---------------------------------------------------------------------
-- Таблица 12. Увольнение (dismissals)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.dismissals (
    id_dismissal        SERIAL      NOT NULL,
    order_number        INTEGER     NOT NULL,
    id_employee         INTEGER     NOT NULL,
    dismissal_date      DATE        NOT NULL,
    order_date          DATE        NOT NULL,
    id_dismissal_reason INTEGER,
    CONSTRAINT pk_dismissals PRIMARY KEY (id_dismissal),
    CONSTRAINT uq_dismissals_order_employee UNIQUE (order_number, id_employee),
    CONSTRAINT fk_dismissals_employees FOREIGN KEY (id_employee)
        REFERENCES kurs.employees (id_employee) ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT fk_dismissals_dismissal_reasons FOREIGN KEY (id_dismissal_reason)
        REFERENCES kurs.dismissal_reasons (id_dismissal_reason) ON UPDATE CASCADE ON DELETE SET NULL
);
COMMENT ON TABLE kurs.dismissals IS 'Увольнения (приказы об увольнении)';

-- ---------------------------------------------------------------------
-- Таблица 14. Перевод (transfers)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.transfers (
    id_transfer       SERIAL      NOT NULL,
    order_number      INTEGER     NOT NULL,
    id_employee       INTEGER     NOT NULL,
    id_old_position   INTEGER,
    id_new_position   INTEGER     NOT NULL,
    id_old_department INTEGER,
    id_new_department INTEGER     NOT NULL,
    transfer_date     DATE        NOT NULL,
    order_date        DATE        NOT NULL,
    reason            VARCHAR(100),
    CONSTRAINT pk_transfers PRIMARY KEY (id_transfer),
    CONSTRAINT uq_transfers_order_employee UNIQUE (order_number, id_employee),
    CONSTRAINT fk_transfers_employees FOREIGN KEY (id_employee)
        REFERENCES kurs.employees (id_employee) ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT fk_transfers_positions_old FOREIGN KEY (id_old_position)
        REFERENCES kurs.positions (id_position) ON UPDATE CASCADE ON DELETE SET NULL,
    CONSTRAINT fk_transfers_positions_new FOREIGN KEY (id_new_position)
        REFERENCES kurs.positions (id_position) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_transfers_departments_old FOREIGN KEY (id_old_department)
        REFERENCES kurs.departments (id_department) ON UPDATE CASCADE ON DELETE SET NULL,
    CONSTRAINT fk_transfers_departments_new FOREIGN KEY (id_new_department)
        REFERENCES kurs.departments (id_department) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT chk_transfers_change CHECK (
        id_old_position IS DISTINCT FROM id_new_position
        OR id_old_department IS DISTINCT FROM id_new_department)
);
COMMENT ON TABLE kurs.transfers IS 'Переводы сотрудников на другую должность и/или в другой отдел';

-- ---------------------------------------------------------------------
-- Таблица 16. Справочник видов отпусков (vacation_types)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.vacation_types (
    id_vacation_type SERIAL       NOT NULL,
    name             VARCHAR(100) NOT NULL,
    CONSTRAINT pk_vacation_types PRIMARY KEY (id_vacation_type),
    CONSTRAINT uq_vacation_types_name UNIQUE (name)
);
COMMENT ON TABLE kurs.vacation_types IS 'Справочник видов отпусков';

-- ---------------------------------------------------------------------
-- Таблица 15. Отпуск (vacations)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.vacations (
    id_vacation      SERIAL      NOT NULL,
    id_employee      INTEGER     NOT NULL,
    id_vacation_type INTEGER     NOT NULL,
    start_date       DATE        NOT NULL,
    end_date         DATE        NOT NULL,
    days_count       SMALLINT    NOT NULL,
    order_date       DATE,
    order_number     INTEGER,
    CONSTRAINT pk_vacations PRIMARY KEY (id_vacation),
    CONSTRAINT fk_vacations_employees FOREIGN KEY (id_employee)
        REFERENCES kurs.employees (id_employee) ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT fk_vacations_vacation_types FOREIGN KEY (id_vacation_type)
        REFERENCES kurs.vacation_types (id_vacation_type) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT chk_vacations_period CHECK (end_date >= start_date),
    CONSTRAINT chk_vacations_days CHECK (days_count BETWEEN 1 AND 365),
    CONSTRAINT chk_vacations_days_match CHECK (days_count = (end_date - start_date) + 1)
);
COMMENT ON TABLE kurs.vacations IS 'Отпуска сотрудников';

-- ---------------------------------------------------------------------
-- Таблица 17. Командировка (business_trips)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.business_trips (
    id_trip      SERIAL       NOT NULL,
    id_employee  INTEGER      NOT NULL,
    start_date   DATE         NOT NULL,
    end_date     DATE         NOT NULL,
    destination  VARCHAR(150) NOT NULL,
    purpose      VARCHAR(255),
    order_date   DATE,
    order_number INTEGER,
    CONSTRAINT pk_business_trips PRIMARY KEY (id_trip),
    CONSTRAINT fk_business_trips_employees FOREIGN KEY (id_employee)
        REFERENCES kurs.employees (id_employee) ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT chk_business_trips_period CHECK (end_date >= start_date)
);
COMMENT ON TABLE kurs.business_trips IS 'Командировки сотрудников';

-- ---------------------------------------------------------------------
-- Таблица 19. Справочник видов поощрений (award_types)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.award_types (
    id_award_type SERIAL       NOT NULL,
    name          VARCHAR(100) NOT NULL,
    CONSTRAINT pk_award_types PRIMARY KEY (id_award_type),
    CONSTRAINT uq_award_types_name UNIQUE (name)
);
COMMENT ON TABLE kurs.award_types IS 'Справочник видов поощрений и награждений';

-- ---------------------------------------------------------------------
-- Таблица 18. Награждение (awards)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.awards (
    id_award      SERIAL       NOT NULL,
    id_employee   INTEGER      NOT NULL,
    id_award_type INTEGER      NOT NULL,
    award_date    DATE         NOT NULL,
    basis         VARCHAR(255),
    order_number  INTEGER,
    CONSTRAINT pk_awards PRIMARY KEY (id_award),
    CONSTRAINT fk_awards_employees FOREIGN KEY (id_employee)
        REFERENCES kurs.employees (id_employee) ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT fk_awards_award_types FOREIGN KEY (id_award_type)
        REFERENCES kurs.award_types (id_award_type) ON UPDATE CASCADE ON DELETE RESTRICT
);
COMMENT ON TABLE kurs.awards IS 'Награждения и поощрения сотрудников';

-- ---------------------------------------------------------------------
-- Таблица 21. Роль (roles)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.roles (
    id_role     SERIAL       NOT NULL,
    name        VARCHAR(100) NOT NULL,
    description VARCHAR(255),
    CONSTRAINT pk_roles PRIMARY KEY (id_role),
    CONSTRAINT uq_roles_name UNIQUE (name)
);
COMMENT ON TABLE kurs.roles IS 'Роли пользователей системы и их права доступа';

-- ---------------------------------------------------------------------
-- Таблица 20. Пользователь (users)
-- ---------------------------------------------------------------------
CREATE TABLE kurs.users (
    id_user       SERIAL       NOT NULL,
    login         VARCHAR(30)  NOT NULL,
    password_hash VARCHAR(255) NOT NULL,
    id_employee   INTEGER,
    id_role       INTEGER      NOT NULL,
    is_active     BOOLEAN      NOT NULL DEFAULT TRUE,
    created_at    TIMESTAMP    NOT NULL DEFAULT now(),
    CONSTRAINT pk_users PRIMARY KEY (id_user),
    CONSTRAINT uq_users_login UNIQUE (login),
    CONSTRAINT uq_users_employee UNIQUE (id_employee),
    CONSTRAINT fk_users_employees FOREIGN KEY (id_employee)
        REFERENCES kurs.employees (id_employee) ON UPDATE CASCADE ON DELETE SET NULL,
    CONSTRAINT fk_users_roles FOREIGN KEY (id_role)
        REFERENCES kurs.roles (id_role) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT chk_users_login CHECK (login ~ '^[a-z0-9_.-]{3,30}$'),
    CONSTRAINT chk_users_password CHECK (length(password_hash) >= 20)
);
COMMENT ON TABLE  kurs.users IS 'Учётные записи пользователей информационной системы';
COMMENT ON COLUMN kurs.users.password_hash IS 'Хеш пароля (bcrypt, pgcrypto crypt) — пароль в открытом виде не хранится';

-- ---------------------------------------------------------------------
-- Таблица 22. Журнал аудита (audit_log) — служебная таблица
-- ---------------------------------------------------------------------
CREATE TABLE kurs.audit_log (
    id_log      BIGSERIAL    NOT NULL,
    table_name  VARCHAR(60)  NOT NULL,
    operation   kurs.audit_operation_enum NOT NULL,
    record_id   BIGINT,
    db_user     VARCHAR(60)  NOT NULL DEFAULT current_user,
    client_addr INET         DEFAULT inet_client_addr(),
    changed_at  TIMESTAMP    NOT NULL DEFAULT now(),
    old_data    JSONB,
    new_data    JSONB,
    CONSTRAINT pk_audit_log PRIMARY KEY (id_log)
);
COMMENT ON TABLE kurs.audit_log IS 'Журнал регистрации изменений данных (логи)';

-- ---------------------------------------------------------------------
-- Отложенные внешние ключи: циклические ссылки
-- ---------------------------------------------------------------------
ALTER TABLE kurs.departments
    ADD CONSTRAINT fk_departments_employees FOREIGN KEY (head_employee_id)
        REFERENCES kurs.employees (id_employee) ON UPDATE CASCADE ON DELETE SET NULL;

ALTER TABLE kurs.employees
    ADD CONSTRAINT fk_employees_positions FOREIGN KEY (current_position_id)
        REFERENCES kurs.positions (id_position) ON UPDATE CASCADE ON DELETE SET NULL;

ALTER TABLE kurs.employees
    ADD CONSTRAINT fk_employees_departments FOREIGN KEY (current_department_id)
        REFERENCES kurs.departments (id_department) ON UPDATE CASCADE ON DELETE SET NULL;

-- ---------------------------------------------------------------------
-- Составные внешние ключи: кадровое событие допускается только на
-- утверждённую штатную позицию «отдел + должность».
-- (пара id_department, id_position уникальна в таблице staffing)
-- ---------------------------------------------------------------------
ALTER TABLE kurs.hires
    ADD CONSTRAINT fk_hires_staffing FOREIGN KEY (id_department, id_position)
        REFERENCES kurs.staffing (id_department, id_position)
        ON UPDATE CASCADE ON DELETE RESTRICT;

ALTER TABLE kurs.vacancies
    ADD CONSTRAINT fk_vacancies_staffing FOREIGN KEY (id_department, id_position)
        REFERENCES kurs.staffing (id_department, id_position)
        ON UPDATE CASCADE ON DELETE RESTRICT;

ALTER TABLE kurs.transfers
    ADD CONSTRAINT fk_transfers_staffing_new FOREIGN KEY (id_new_department, id_new_position)
        REFERENCES kurs.staffing (id_department, id_position)
        ON UPDATE CASCADE ON DELETE RESTRICT;
