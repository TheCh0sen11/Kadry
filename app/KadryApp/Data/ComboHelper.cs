using System.Data;

namespace KadryApp.Data;

/// <summary>
/// Работа со списками, привязанными к таблице.
/// Штатный ComboBox.SelectedValue ненадёжен, пока форма не показана,
/// поэтому значение ищется явно по столбцу-идентификатору.
/// </summary>
public static class ComboHelper
{
    /// <summary>Выбрать в списке строку, у которой idColumn равен value.</summary>
    public static bool Select(ComboBox cb, string idColumn, object? value)
    {
        if (value == null || value == DBNull.Value)
        {
            cb.SelectedIndex = -1;
            return false;
        }

        for (int i = 0; i < cb.Items.Count; i++)
        {
            var candidate = cb.Items[i] is DataRowView drv ? drv[idColumn] : cb.Items[i];
            if (candidate == null || candidate == DBNull.Value) continue;

            if (Equals(candidate, value) ||
                string.Equals(candidate.ToString(), value.ToString(),
                              StringComparison.Ordinal))
            {
                cb.SelectedIndex = i;
                return true;
            }
        }

        cb.SelectedIndex = -1;
        return false;
    }

    /// <summary>Значение выбранной строки (по столбцу-идентификатору).</summary>
    public static object? Selected(ComboBox cb, string idColumn)
    {
        if (cb.SelectedIndex < 0) return null;
        var item = cb.Items[cb.SelectedIndex];
        return item is DataRowView drv ? drv[idColumn] : cb.SelectedItem;
    }
}
