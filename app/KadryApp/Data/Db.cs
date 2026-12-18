using System.Data;
using Npgsql;

namespace KadryApp.Data;

/// <summary>Сведения о текущей сессии пользователя.</summary>
public static class Session
{
    public static int UserId { get; set; }
    public static string Login { get; set; } = "";
    public static int RoleId { get; set; }
    public static string RoleName { get; set; } = "";
    public static int? EmployeeId { get; set; }
    public static string EmployeeName { get; set; } = "—";

    public static bool CanEdit => RoleId is 1 or 2;
    public static bool IsAdmin => RoleId == 1;
}

/// <summary>Доступ к базе данных PostgreSQL.</summary>
public static class Db
{
    public const string Host = "80.250.189.52";
    public const int Port = 5432;
    public const string Database = "db_a_a_kulichkov";
    public const string User = "a-a-kulichkov";
    public const string Password = "A$a2K8l@rY4xN#pM";
    public const string Schema = "kurs";

    public static string ConnectionString =>
        $"Host={Host};Port={Port};Database={Database};Username={User};Password={Password};" +
        "Timeout=15;Command Timeout=60;SSL Mode=Prefer;Pooling=true";

    private static NpgsqlConnection? _conn;

    public static NpgsqlConnection Connection
    {
        get
        {
            if (_conn == null || _conn.State != ConnectionState.Open)
            {
                _conn?.Dispose();
                _conn = new NpgsqlConnection(ConnectionString);
                _conn.Open();
                using var cmd = new NpgsqlCommand("SET search_path TO kurs, public;", _conn);
                cmd.ExecuteNonQuery();
            }
            return _conn;
        }
    }

    public static void Close()
    {
        _conn?.Dispose();
        _conn = null;
    }

    /// <summary>Задать параметры сессии для политик Row-Level Security.</summary>
    public static void ApplySecurityContext()
    {
        var appRole = Session.RoleId switch
        {
            1 => "admin",
            2 => "hr",
            _ => "employee"
        };
        using var cmd = new NpgsqlCommand(
            "SELECT set_config('kurs.app_role', @r, false), " +
            "       set_config('kurs.employee_id', @e, false);", Connection);
        cmd.Parameters.AddWithValue("r", appRole);
        cmd.Parameters.AddWithValue("e", Session.EmployeeId?.ToString() ?? "");
        cmd.ExecuteNonQuery();
    }

    public static DataTable Query(string sql, params (string Name, object? Value)[] args)
    {
        using var cmd = new NpgsqlCommand(sql, Connection);
        foreach (var (n, v) in args) cmd.Parameters.AddWithValue(n, v ?? DBNull.Value);
        using var reader = cmd.ExecuteReader();
        var dt = new DataTable();
        dt.Load(reader);
        return dt;
    }

    public static object? Scalar(string sql, params (string Name, object? Value)[] args)
    {
        using var cmd = new NpgsqlCommand(sql, Connection);
        foreach (var (n, v) in args) cmd.Parameters.AddWithValue(n, v ?? DBNull.Value);
        var r = cmd.ExecuteScalar();
        return r is DBNull ? null : r;
    }

    public static int Execute(string sql, params (string Name, object? Value)[] args)
    {
        using var cmd = new NpgsqlCommand(sql, Connection);
        foreach (var (n, v) in args) cmd.Parameters.AddWithValue(n, v ?? DBNull.Value);
        return cmd.ExecuteNonQuery();
    }

    public static void Call(string sql, params (string Name, object? Value)[] args)
    {
        using var cmd = new NpgsqlCommand(sql, Connection);
        foreach (var (n, v) in args) cmd.Parameters.AddWithValue(n, v ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    /// <summary>Приведение значения даты (DateOnly/DateTime/строка) к DateTime.</summary>
    public static DateTime ToDate(object? v) => v switch
    {
        null or DBNull => DateTime.Today,
        DateOnly d => d.ToDateTime(TimeOnly.MinValue),
        DateTime dt => dt,
        string s when DateTime.TryParse(s, out var pd) => pd,
        _ => Convert.ToDateTime(v)
    };

    /// <summary>Список значений перечисляемого типа (ENUM).</summary>
    public static List<string> EnumValues(string typeName)
    {
        var list = new List<string>();
        using var cmd = new NpgsqlCommand(
            "SELECT e.enumlabel FROM pg_enum e " +
            "JOIN pg_type t ON t.oid = e.enumtypid " +
            "JOIN pg_namespace n ON n.oid = t.typnamespace " +
            "WHERE n.nspname = 'kurs' AND t.typname = @t ORDER BY e.enumsortorder", Connection);
        cmd.Parameters.AddWithValue("t", typeName);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(r.GetString(0));
        return list;
    }

    /// <summary>Выражение для «читаемой» подписи записи справочника.</summary>
    public static string LabelExpression(string table, string idColumn)
    {
        return table switch
        {
            "employees" => "last_name || ' ' || first_name || coalesce(' ' || middle_name, '')",
            "departments" => "name",
            "positions" => "name",
            "roles" => "name",
            "locations" => "address",
            "requirements" => "name",
            "vacancy_reasons" => "name",
            "dismissal_reasons" => "name",
            "vacation_types" => "name",
            "award_types" => "name",
            "staffing" => "id_staffing::text",
            "vacancies" => "id_vacancy::text",
            _ => idColumn
        };
    }
}
