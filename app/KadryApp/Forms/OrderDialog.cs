using System.Data;
using System.Diagnostics;
using KadryApp.Data;
using KadryApp.Orders;

namespace KadryApp.Forms;

/// <summary>Формирование печатной формы приказа по шаблону.</summary>
public sealed class OrderDialog : Form
{
    private readonly ComboBox _type = new();
    private readonly ComboBox _employee = new();
    private readonly NumericUpDown _orderNo = new();
    private readonly DateTimePicker _orderDate = new();
    private readonly TextBox _reason = new();
    private readonly ComboBox _newPosition = new();
    private readonly ComboBox _newDepartment = new();
    private readonly DateTimePicker _vacFrom = new();
    private readonly DateTimePicker _vacTo = new();
    private readonly ComboBox _vacType = new();
    private readonly Label _preview = new();

    private readonly Panel _rowReason = new();
    private readonly Panel _rowTransfer = new();
    private readonly Panel _rowVacation = new();

    public OrderDialog(int? preselectEmployee = null)
    {
        Text = "Формирование приказа";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(720, 520);
        Font = new Font("Segoe UI", 9.5f);
        BackColor = Color.White;

        var header = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = Color.FromArgb(60, 84, 108) };
        header.Controls.Add(new Label
        {
            Text = "Печатная форма приказа",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 13f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(18, 14)
        });
        Controls.Add(header);

        int y = 74;

        Controls.Add(Lbl("Тип приказа:", 16, y));
        _type.Location = new Point(190, y - 2);
        _type.Size = new Size(330, 26);
        _type.DropDownStyle = ComboBoxStyle.DropDownList;
        foreach (var t in OrderGenerator.Types) _type.Items.Add(t.Title);
        _type.SelectedIndexChanged += (_, _) => UpdateLayout();
        Controls.Add(_type);
        y += 38;

        Controls.Add(Lbl("Сотрудник:", 16, y));
        _employee.Location = new Point(190, y - 2);
        _employee.Size = new Size(500, 26);
        _employee.DropDownStyle = ComboBoxStyle.DropDownList;
        _employee.DisplayMember = "label";
        _employee.ValueMember = "id_employee";
        Controls.Add(_employee);
        y += 38;

        Controls.Add(Lbl("Номер приказа:", 16, y));
        _orderNo.Location = new Point(190, y - 2);
        _orderNo.Size = new Size(120, 26);
        _orderNo.Minimum = 1;
        _orderNo.Maximum = 999999;
        _orderNo.Value = 1000;
        Controls.Add(_orderNo);

        Controls.Add(Lbl("Дата приказа:", 300, y));
        _orderDate.Location = new Point(480, y - 2);
        _orderDate.Size = new Size(168, 26);
        _orderDate.Format = DateTimePickerFormat.Custom;
        _orderDate.CustomFormat = "dd.MM.yyyy";
        _orderDate.Value = DateTime.Today;
        Controls.Add(_orderDate);
        y += 40;

        // --- причина (увольнение / перевод)
        _rowReason.Location = new Point(0, y);
        _rowReason.Size = new Size(720, 38);
        _rowReason.Controls.Add(Lbl("Основание:", 16, 4));
        _reason.Location = new Point(190, 2);
        _reason.Size = new Size(500, 26);
        _rowReason.Controls.Add(_reason);
        Controls.Add(_rowReason);
        y += 38;

        // --- перевод
        _rowTransfer.Location = new Point(0, y);
        _rowTransfer.Size = new Size(720, 76);
        _rowTransfer.Controls.Add(Lbl("Новая должность:", 16, 4));
        _newPosition.Location = new Point(190, 2);
        _newPosition.Size = new Size(330, 26);
        _newPosition.DropDownStyle = ComboBoxStyle.DropDownList;
        _newPosition.DisplayMember = "name";
        _newPosition.ValueMember = "id_position";
        _rowTransfer.Controls.Add(_newPosition);

        _rowTransfer.Controls.Add(Lbl("Новое подразделение:", 16, 42));
        _newDepartment.Location = new Point(190, 40);
        _newDepartment.Size = new Size(330, 26);
        _newDepartment.DropDownStyle = ComboBoxStyle.DropDownList;
        _newDepartment.DisplayMember = "name";
        _newDepartment.ValueMember = "id_department";
        _rowTransfer.Controls.Add(_newDepartment);
        Controls.Add(_rowTransfer);
        y += 76;

        // --- отпуск
        _rowVacation.Location = new Point(0, y);
        _rowVacation.Size = new Size(720, 76);
        _rowVacation.Controls.Add(Lbl("С:", 16, 4));
        _vacFrom.Location = new Point(60, 2);
        _vacFrom.Size = new Size(150, 26);
        _vacFrom.Format = DateTimePickerFormat.Custom;
        _vacFrom.CustomFormat = "dd.MM.yyyy";
        _vacFrom.Value = DateTime.Today;
        _rowVacation.Controls.Add(_vacFrom);

        _rowVacation.Controls.Add(Lbl("по:", 226, 4));
        _vacTo.Location = new Point(260, 2);
        _vacTo.Size = new Size(150, 26);
        _vacTo.Format = DateTimePickerFormat.Custom;
        _vacTo.CustomFormat = "dd.MM.yyyy";
        _vacTo.Value = DateTime.Today.AddDays(13);
        _rowVacation.Controls.Add(_vacTo);

        _rowVacation.Controls.Add(Lbl("Вид отпуска:", 16, 42));
        _vacType.Location = new Point(190, 40);
        _vacType.Size = new Size(400, 26);
        _vacType.DropDownStyle = ComboBoxStyle.DropDownList;
        _rowVacation.Controls.Add(_vacType);
        Controls.Add(_rowVacation);

        _preview.Location = new Point(16, 396);
        _preview.Size = new Size(690, 54);
        _preview.ForeColor = Color.FromArgb(60, 84, 108);
        _preview.Font = new Font("Segoe UI", 8.5f);
        Controls.Add(_preview);

        var make = new Button
        {
            Text = "Сформировать…",
            Location = new Point(436, 462),
            Size = new Size(160, 36),
            BackColor = Color.FromArgb(60, 110, 160),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        make.FlatAppearance.BorderSize = 0;
        make.Click += (_, _) => Generate();
        var cancel = new Button
        {
            Text = "Отмена",
            Location = new Point(604, 462),
            Size = new Size(100, 36),
            DialogResult = DialogResult.Cancel
        };
        Controls.Add(make);
        Controls.Add(cancel);
        CancelButton = cancel;

        LoadDictionaries();
        if (preselectEmployee != null) SelectEmployee(preselectEmployee.Value);
        _type.SelectedIndex = 0;
        UpdateLayout();
    }

    private static Label Lbl(string text, int x, int y) => new()
    {
        Text = text,
        Location = new Point(x, y),
        Size = new Size(170, 22),
        TextAlign = ContentAlignment.MiddleRight,
        Font = new Font("Segoe UI", 9f)
    };

    private void LoadDictionaries()
    {
        _employee.DataSource = Db.Query(
            "SELECT id_employee, " +
            "       last_name || ' ' || first_name || coalesce(' ' || middle_name, '') AS label " +
            "  FROM kurs.employees WHERE employment_status = 'работает' " +
            " ORDER BY last_name");

        _newPosition.DataSource = Db.Query(
            "SELECT id_position, name FROM kurs.positions ORDER BY name");
        _newDepartment.DataSource = Db.Query(
            "SELECT id_department, name FROM kurs.departments ORDER BY name");
        foreach (DataRow r in Db.Query("SELECT name FROM kurs.vacation_types ORDER BY 1").Rows)
            _vacType.Items.Add(r[0].ToString());
        if (_vacType.Items.Count > 0) _vacType.SelectedIndex = 0;
    }

    private void SelectEmployee(int id)
    {
        ComboHelper.Select(_employee, "id_employee", id);
    }

    private void UpdateLayout()
    {
        var code = OrderGenerator.Types[_type.SelectedIndex].Code;
        bool isTransfer = code == "transfer";
        bool isDismissal = code == "dismissal";
        bool isVacation = code == "vacation";

        int y = 74 + 38 + 38 + 40;
        _rowReason.Visible = isTransfer || isDismissal;
        _rowReason.Top = y;
        if (_rowReason.Visible) y += 38;

        _rowTransfer.Visible = isTransfer;
        _rowTransfer.Top = y;
        if (_rowTransfer.Visible) y += 76;

        _rowVacation.Visible = isVacation;
        _rowVacation.Top = y;

        _preview.Text = code switch
        {
            "hire" => "Будет сформирован приказ о приёме: ФИО, должность, отдел, " +
                      "дата приёма, оклад, ставка и испытательный срок.",
            "transfer" => "Будет сформирован приказ о переводе: прежняя и новая должность, " +
                          "подразделение, оклад и основание.",
            "dismissal" => "Будет сформирован приказ об увольнении: должность, отдел, " +
                           "дата и основание увольнения.",
            _ => "Будет сформирован приказ о предоставлении отпуска: период, " +
                 "количество дней и вид отпуска."
        };
    }

    private void Generate()
    {
        if (ComboHelper.Selected(_employee, "id_employee") == null)
        {
            MessageBox.Show(this, "Выберите сотрудника.", "Приказ",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (_vacType.SelectedIndex < 0) _vacType.SelectedIndex = 0;

        var code = OrderGenerator.Types[_type.SelectedIndex].Code;

        using var sfd = new SaveFileDialog
        {
            Filter = "Документ Word|*.docx",
            FileName = $"Приказ_{code}_{DateTime.Now:yyyyMMdd_HHmm}.docx"
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            var empId = Convert.ToInt32(ComboHelper.Selected(_employee, "id_employee"));
            var fields = OrderGenerator.BuildFields(
                empId, code, (int)_orderNo.Value, _orderDate.Value,
                reason: _reason.Text,
                newPositionId: ComboHelper.Selected(_newPosition, "id_position") is { } np ? Convert.ToInt32(np) : null,
                newDepartmentId: ComboHelper.Selected(_newDepartment, "id_department") is { } nd ? Convert.ToInt32(nd) : null,
                vacationFrom: _vacFrom.Value,
                vacationTo: _vacTo.Value,
                vacationType: _vacType.SelectedItem?.ToString());

            OrderGenerator.Generate(code, fields, sfd.FileName);

            var answer = MessageBox.Show(this,
                "Документ сформирован:\n" + sfd.FileName + "\n\nОткрыть его сейчас?",
                "Печатная форма", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (answer == DialogResult.Yes)
                Process.Start(new ProcessStartInfo(sfd.FileName) { UseShellExecute = true });

            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Не удалось сформировать документ:\n" + ex.Message,
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public void ShotSetup(string typeCode, string reason)
    {
        var idx = Array.FindIndex(OrderGenerator.Types, t => t.Code == typeCode);
        if (idx >= 0) _type.SelectedIndex = idx;
        _reason.Text = reason;
        UpdateLayout();
    }
}
