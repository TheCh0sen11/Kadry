# -*- coding: utf-8 -*-
"""Создание шаблонов приказов (.docx) с метками для автозаполнения."""
import os, sys
from docx import Document
from docx.shared import Pt, Cm
from docx.enum.text import WD_ALIGN_PARAGRAPH

sys.stdout.reconfigure(encoding="utf-8")
OUT = r"C:\Users\TheChosenOne\Desktop\kurs\app\KadryApp\templates"
os.makedirs(OUT, exist_ok=True)


def base_doc():
    d = Document()
    s = d.sections[0]
    s.page_width, s.page_height = Cm(21.0), Cm(29.7)
    s.left_margin = Cm(3.0)
    s.right_margin = Cm(1.5)
    s.top_margin = Cm(2.0)
    s.bottom_margin = Cm(2.0)
    st = d.styles["Normal"]
    st.font.name = "Times New Roman"
    st.font.size = Pt(13)
    return d


def p(d, text="", bold=False, align=WD_ALIGN_PARAGRAPH.JUSTIFY,
      indent=True, size=13, space_after=6):
    par = d.add_paragraph()
    par.paragraph_format.first_line_indent = Cm(1.25) if indent else Cm(0)
    par.paragraph_format.space_after = Pt(space_after)
    par.alignment = align
    r = par.add_run(text)
    r.bold = bold
    r.font.size = Pt(size)
    return par


def header(d, title):
    p(d, "Общество с ограниченной ответственностью «Кадры»", bold=True,
      align=WD_ALIGN_PARAGRAPH.CENTER, indent=False, size=12)
    p(d, "ПРИКАЗ", bold=True, align=WD_ALIGN_PARAGRAPH.CENTER, indent=False,
      size=18, space_after=2)
    p(d, "№ {{ORDER_NO}} от {{ORDER_DATE}}", align=WD_ALIGN_PARAGRAPH.CENTER,
      indent=False, size=13, space_after=14)
    p(d, title, bold=True, align=WD_ALIGN_PARAGRAPH.CENTER, indent=False,
      size=14, space_after=16)


def signature(d):
    p(d, "", indent=False)
    p(d, "Генеральный директор                        ______________  / {{DIRECTOR}} /",
      indent=False, space_after=0)
    p(d, "", indent=False)
    p(d, "С приказом ознакомлен(а):  ______________  / {{FIO}} /",
      indent=False, space_after=0)
    p(d, "«____» ______________ 20___ г.", indent=False)


def footer_note(d):
    p(d, "", indent=False)
    p(d, "Документ сформирован автоматически информационной системой «Кадровый учёт».",
      indent=False, size=9)


# ----------------------------------------------------------------- приём
d = base_doc()
header(d, "О приёме на работу")
p(d, "ПРИКАЗЫВАЮ:")
p(d, "1. Принять {{FIO}} (табельный номер {{TAB_NO}}) на должность "
     "«{{POSITION}}» в подразделение «{{DEPARTMENT}}» с {{HIRE_DATE}}.")
p(d, "2. Установить оклад в размере {{SALARY}} рублей в месяц "
     "(ставка — {{RATE}}).")
p(d, "3. Испытательный срок: {{PROBATION}}.")
p(d, "4. Бухгалтерии начислять заработную плату с {{HIRE_DATE}}.")
p(d, "Основание: личное заявление работника, трудовой договор № {{ORDER_NO}}.")
signature(d)
footer_note(d)
d.save(os.path.join(OUT, "prikaz_hire.docx"))

# ----------------------------------------------------------------- перевод
d = base_doc()
header(d, "О переводе на другую работу")
p(d, "ПРИКАЗЫВАЮ:")
p(d, "1. Перевести {{FIO}} (табельный номер {{TAB_NO}}) с должности "
     "«{{OLD_POSITION}}» на должность «{{NEW_POSITION}}» "
     "в подразделение «{{DEPARTMENT}}» с {{TRANSFER_DATE}}.")
p(d, "2. Установить оклад в размере {{SALARY}} рублей в месяц.")
p(d, "3. Бухгалтерии производить начисление заработной платы "
     "по новому окладу с {{TRANSFER_DATE}}.")
p(d, "Основание: {{REASON}}.")
signature(d)
footer_note(d)
d.save(os.path.join(OUT, "prikaz_transfer.docx"))

# ----------------------------------------------------------------- увольнение
d = base_doc()
header(d, "О прекращении трудового договора")
p(d, "ПРИКАЗЫВАЮ:")
p(d, "1. Уволить {{DISMISSAL_DATE}} {{FIO}} (табельный номер {{TAB_NO}}), "
     "работающего(ую) в должности «{{POSITION}}» в подразделении "
     "«{{DEPARTMENT}}».")
p(d, "2. Основание увольнения: {{REASON}}.")
p(d, "3. Бухгалтерии произвести окончательный расчёт и выдать трудовую "
     "книжку в день увольнения.")
p(d, "4. Отделу кадров исключить работника из списочного состава.")
signature(d)
footer_note(d)
d.save(os.path.join(OUT, "prikaz_dismissal.docx"))

# ----------------------------------------------------------------- отпуск
d = base_doc()
header(d, "О предоставлении отпуска")
p(d, "ПРИКАЗЫВАЮ:")
p(d, "1. Предоставить {{FIO}} (табельный номер {{TAB_NO}}), работающему(ей) "
     "в должности «{{POSITION}}» в подразделении «{{DEPARTMENT}}», "
     "{{VAC_TYPE}} отпуск на {{VAC_DAYS}} календарных дней "
     "с {{VAC_FROM}} по {{VAC_TO}}.")
p(d, "2. Бухгалтерии начислить отпускные в установленном порядке.")
p(d, "3. Отделу кадров внести сведения в график отпусков.")
signature(d)
footer_note(d)
d.save(os.path.join(OUT, "prikaz_vacation.docx"))

print("шаблоны созданы:", os.listdir(OUT))
