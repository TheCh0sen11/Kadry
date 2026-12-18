-- =====================================================================
--  Курсовой проект: информационная система «Кадровый учёт»
--  Скрипт 10. Комментарии к столбцам (русскоязычные описания)
-- =====================================================================
SET search_path TO kurs, public;


-- audit_log
COMMENT ON COLUMN kurs.audit_log.id_log IS 'Идентификатор записи журнала';
COMMENT ON COLUMN kurs.audit_log.table_name IS 'Наименование таблицы, в которой изменены данные';
COMMENT ON COLUMN kurs.audit_log.operation IS 'Тип операции: INSERT, UPDATE или DELETE';
COMMENT ON COLUMN kurs.audit_log.record_id IS 'Идентификатор изменённой записи';
COMMENT ON COLUMN kurs.audit_log.db_user IS 'Пользователь СУБД, выполнивший изменение';
COMMENT ON COLUMN kurs.audit_log.client_addr IS 'Сетевой адрес клиента';
COMMENT ON COLUMN kurs.audit_log.changed_at IS 'Дата и время изменения';
COMMENT ON COLUMN kurs.audit_log.old_data IS 'Значения столбцов до изменения (JSONB)';
COMMENT ON COLUMN kurs.audit_log.new_data IS 'Значения столбцов после изменения (JSONB)';

-- award_types
COMMENT ON COLUMN kurs.award_types.id_award_type IS 'Идентификатор вида поощрения';
COMMENT ON COLUMN kurs.award_types.name IS 'Наименование вида поощрения';

-- awards
COMMENT ON COLUMN kurs.awards.id_award IS 'Идентификатор записи о награждении';
COMMENT ON COLUMN kurs.awards.id_employee IS 'Идентификатор сотрудника (суррогатный первичный ключ)';
COMMENT ON COLUMN kurs.awards.id_award_type IS 'Идентификатор вида поощрения';
COMMENT ON COLUMN kurs.awards.award_date IS 'Дата награждения';
COMMENT ON COLUMN kurs.awards.basis IS 'Основание награждения';
COMMENT ON COLUMN kurs.awards.order_number IS 'Номер приказа о награждении';

-- business_trips
COMMENT ON COLUMN kurs.business_trips.id_trip IS 'Идентификатор записи о командировке';
COMMENT ON COLUMN kurs.business_trips.id_employee IS 'Идентификатор сотрудника (суррогатный первичный ключ)';
COMMENT ON COLUMN kurs.business_trips.start_date IS 'Дата начала периода';
COMMENT ON COLUMN kurs.business_trips.end_date IS 'Дата окончания периода';
COMMENT ON COLUMN kurs.business_trips.destination IS 'Место назначения командировки';
COMMENT ON COLUMN kurs.business_trips.purpose IS 'Цель командировки';
COMMENT ON COLUMN kurs.business_trips.order_date IS 'Дата приказа';
COMMENT ON COLUMN kurs.business_trips.order_number IS 'Номер приказа о командировке';

-- departments
COMMENT ON COLUMN kurs.departments.id_department IS 'Идентификатор подразделения';
COMMENT ON COLUMN kurs.departments.name IS 'Наименование структурного подразделения';
COMMENT ON COLUMN kurs.departments.phone IS 'Телефон подразделения';
COMMENT ON COLUMN kurs.departments.id_location IS 'Идентификатор местонахождения';
COMMENT ON COLUMN kurs.departments.head_employee_id IS 'Руководитель подразделения (сотрудник)';

-- dismissal_reasons
COMMENT ON COLUMN kurs.dismissal_reasons.id_dismissal_reason IS 'Идентификатор причины увольнения';
COMMENT ON COLUMN kurs.dismissal_reasons.name IS 'Наименование причины увольнения';

-- dismissals
COMMENT ON COLUMN kurs.dismissals.id_dismissal IS 'Идентификатор приказа об увольнении';
COMMENT ON COLUMN kurs.dismissals.order_number IS 'Номер приказа об увольнении';
COMMENT ON COLUMN kurs.dismissals.id_employee IS 'Идентификатор сотрудника (суррогатный первичный ключ)';
COMMENT ON COLUMN kurs.dismissals.dismissal_date IS 'Дата увольнения';
COMMENT ON COLUMN kurs.dismissals.order_date IS 'Дата приказа';
COMMENT ON COLUMN kurs.dismissals.id_dismissal_reason IS 'Идентификатор причины увольнения';

-- educations
COMMENT ON COLUMN kurs.educations.id_education IS 'Идентификатор записи об образовании';
COMMENT ON COLUMN kurs.educations.id_employee IS 'Идентификатор сотрудника (суррогатный первичный ключ)';
COMMENT ON COLUMN kurs.educations.education_level IS 'Уровень образования';
COMMENT ON COLUMN kurs.educations.institution IS 'Наименование учебного заведения';
COMMENT ON COLUMN kurs.educations.specialty IS 'Специальность (направление подготовки)';
COMMENT ON COLUMN kurs.educations.graduation_year IS 'Год окончания учебного заведения';
COMMENT ON COLUMN kurs.educations.document_series IS 'Серия документа об образовании';
COMMENT ON COLUMN kurs.educations.document_number IS 'Номер документа об образовании';

-- employees
COMMENT ON COLUMN kurs.employees.id_employee IS 'Идентификатор сотрудника (суррогатный первичный ключ)';
COMMENT ON COLUMN kurs.employees.personnel_number IS 'Табельный номер — естественный уникальный ключ сотрудника';
COMMENT ON COLUMN kurs.employees.last_name IS 'Фамилия';
COMMENT ON COLUMN kurs.employees.first_name IS 'Имя';
COMMENT ON COLUMN kurs.employees.middle_name IS 'Отчество';
COMMENT ON COLUMN kurs.employees.gender IS 'Пол';
COMMENT ON COLUMN kurs.employees.birth_date IS 'Дата рождения';
COMMENT ON COLUMN kurs.employees.passport_series IS 'Серия паспорта (4 цифры)';
COMMENT ON COLUMN kurs.employees.passport_number IS 'Номер паспорта (6 цифр)';
COMMENT ON COLUMN kurs.employees.passport_issued_by IS 'Наименование органа, выдавшего паспорт';
COMMENT ON COLUMN kurs.employees.passport_issue_date IS 'Дата выдачи паспорта';
COMMENT ON COLUMN kurs.employees.inn IS 'ИНН физического лица (12 цифр)';
COMMENT ON COLUMN kurs.employees.snils IS 'СНИЛС в формате 123-456-789 01';
COMMENT ON COLUMN kurs.employees.registration_address IS 'Адрес регистрации по месту жительства';
COMMENT ON COLUMN kurs.employees.phone IS 'Контактный телефон';
COMMENT ON COLUMN kurs.employees.email IS 'Адрес электронной почты';
COMMENT ON COLUMN kurs.employees.marital_status IS 'Семейное положение';
COMMENT ON COLUMN kurs.employees.career_start_date IS 'Дата начала трудовой деятельности';
COMMENT ON COLUMN kurs.employees.current_position_id IS 'Денормализация: текущая должность (заполняется триггером)';
COMMENT ON COLUMN kurs.employees.current_department_id IS 'Денормализация: текущее подразделение (заполняется триггером)';
COMMENT ON COLUMN kurs.employees.employment_status IS 'Денормализация: текущий статус занятости (работает / уволен)';

-- hires
COMMENT ON COLUMN kurs.hires.id_hire IS 'Идентификатор приказа о приёме';
COMMENT ON COLUMN kurs.hires.order_number IS 'Номер приказа о приёме';
COMMENT ON COLUMN kurs.hires.id_employee IS 'Идентификатор сотрудника (суррогатный первичный ключ)';
COMMENT ON COLUMN kurs.hires.id_position IS 'Идентификатор должности';
COMMENT ON COLUMN kurs.hires.id_department IS 'Идентификатор подразделения';
COMMENT ON COLUMN kurs.hires.hire_date IS 'Дата приёма на работу по приказу';
COMMENT ON COLUMN kurs.hires.order_date IS 'Дата приказа';
COMMENT ON COLUMN kurs.hires.rate IS 'Ставка при приёме на работу (полная / неполная)';
COMMENT ON COLUMN kurs.hires.probation_months IS 'Испытательный срок, месяцев (0 — без испытания)';

-- locations
COMMENT ON COLUMN kurs.locations.id_location IS 'Идентификатор местонахождения';
COMMENT ON COLUMN kurs.locations.address IS 'Полный адрес местонахождения подразделения';
COMMENT ON COLUMN kurs.locations.note IS 'Примечание к местонахождению';

-- position_requirements
COMMENT ON COLUMN kurs.position_requirements.id_position IS 'Идентификатор должности';
COMMENT ON COLUMN kurs.position_requirements.id_requirement IS 'Идентификатор требования';

-- positions
COMMENT ON COLUMN kurs.positions.id_position IS 'Идентификатор должности';
COMMENT ON COLUMN kurs.positions.name IS 'Наименование должности (штатное наименование)';
COMMENT ON COLUMN kurs.positions.min_salary IS 'Минимальный оклад по должности';
COMMENT ON COLUMN kurs.positions.max_salary IS 'Максимальный оклад по должности';
COMMENT ON COLUMN kurs.positions.category IS 'Категория должности: руководители, специалисты, служащие, рабочие';

-- requirements
COMMENT ON COLUMN kurs.requirements.id_requirement IS 'Идентификатор требования';
COMMENT ON COLUMN kurs.requirements.name IS 'Наименование требования к должности';
COMMENT ON COLUMN kurs.requirements.description IS 'Подробное описание требования';

-- roles
COMMENT ON COLUMN kurs.roles.id_role IS 'Идентификатор роли';
COMMENT ON COLUMN kurs.roles.name IS 'Наименование роли пользователя системы';
COMMENT ON COLUMN kurs.roles.description IS 'Описание прав доступа, предоставляемых ролью';

-- staffing
COMMENT ON COLUMN kurs.staffing.id_staffing IS 'Идентификатор штатной позиции';
COMMENT ON COLUMN kurs.staffing.id_department IS 'Идентификатор подразделения';
COMMENT ON COLUMN kurs.staffing.id_position IS 'Идентификатор должности';
COMMENT ON COLUMN kurs.staffing.headcount IS 'Количество штатных единиц по позиции';
COMMENT ON COLUMN kurs.staffing.salary IS 'Оклад по штатной позиции (план)';
COMMENT ON COLUMN kurs.staffing.approval_date IS 'Дата утверждения штатного расписания';

-- transfers
COMMENT ON COLUMN kurs.transfers.id_transfer IS 'Идентификатор приказа о переводе';
COMMENT ON COLUMN kurs.transfers.order_number IS 'Номер приказа о переводе';
COMMENT ON COLUMN kurs.transfers.id_employee IS 'Идентификатор сотрудника (суррогатный первичный ключ)';
COMMENT ON COLUMN kurs.transfers.id_old_position IS 'Должность до перевода';
COMMENT ON COLUMN kurs.transfers.id_new_position IS 'Должность после перевода';
COMMENT ON COLUMN kurs.transfers.id_old_department IS 'Подразделение до перевода';
COMMENT ON COLUMN kurs.transfers.id_new_department IS 'Подразделение после перевода';
COMMENT ON COLUMN kurs.transfers.transfer_date IS 'Дата перевода';
COMMENT ON COLUMN kurs.transfers.order_date IS 'Дата приказа';
COMMENT ON COLUMN kurs.transfers.reason IS 'Причина перевода';

-- users
COMMENT ON COLUMN kurs.users.id_user IS 'Идентификатор учётной записи';
COMMENT ON COLUMN kurs.users.login IS 'Уникальный логин пользователя системы';
COMMENT ON COLUMN kurs.users.password_hash IS 'Хеш пароля (bcrypt, pgcrypto); открытый пароль не хранится';
COMMENT ON COLUMN kurs.users.id_employee IS 'Идентификатор сотрудника (суррогатный первичный ключ)';
COMMENT ON COLUMN kurs.users.id_role IS 'Идентификатор роли';
COMMENT ON COLUMN kurs.users.is_active IS 'Признак активности учётной записи';
COMMENT ON COLUMN kurs.users.created_at IS 'Дата и время создания учётной записи';

-- vacancies
COMMENT ON COLUMN kurs.vacancies.id_vacancy IS 'Идентификатор вакансии';
COMMENT ON COLUMN kurs.vacancies.id_position IS 'Идентификатор должности';
COMMENT ON COLUMN kurs.vacancies.id_department IS 'Идентификатор подразделения';
COMMENT ON COLUMN kurs.vacancies.open_date IS 'Дата открытия вакансии';
COMMENT ON COLUMN kurs.vacancies.id_vacancy_reason IS 'Идентификатор причины открытия вакансии';
COMMENT ON COLUMN kurs.vacancies.status IS 'Статус вакансии: открыта или закрыта';
COMMENT ON COLUMN kurs.vacancies.close_date IS 'Дата закрытия вакансии';

-- vacancy_reasons
COMMENT ON COLUMN kurs.vacancy_reasons.id_vacancy_reason IS 'Идентификатор причины открытия вакансии';
COMMENT ON COLUMN kurs.vacancy_reasons.name IS 'Наименование причины открытия вакансии';

-- vacation_types
COMMENT ON COLUMN kurs.vacation_types.id_vacation_type IS 'Идентификатор вида отпуска';
COMMENT ON COLUMN kurs.vacation_types.name IS 'Наименование вида отпуска';

-- vacations
COMMENT ON COLUMN kurs.vacations.id_vacation IS 'Идентификатор записи об отпуске';
COMMENT ON COLUMN kurs.vacations.id_employee IS 'Идентификатор сотрудника (суррогатный первичный ключ)';
COMMENT ON COLUMN kurs.vacations.id_vacation_type IS 'Идентификатор вида отпуска';
COMMENT ON COLUMN kurs.vacations.start_date IS 'Дата начала периода';
COMMENT ON COLUMN kurs.vacations.end_date IS 'Дата окончания периода';
COMMENT ON COLUMN kurs.vacations.days_count IS 'Количество календарных дней отпуска';
COMMENT ON COLUMN kurs.vacations.order_date IS 'Дата приказа';
COMMENT ON COLUMN kurs.vacations.order_number IS 'Номер приказа об отпуске';
