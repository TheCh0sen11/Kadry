import sys, os, glob, io
import psycopg2

sys.stdout.reconfigure(encoding="utf-8")

DSN = dict(host="80.250.189.52", port=5432, dbname="db_a_a_kulichkov",
           user="a-a-kulichkov", password="A$a2K8l@rY4xN#pM",
           connect_timeout=20, options="-c client_encoding=UTF8")

SQL_DIR = r"C:\Users\TheChosenOne\Desktop\kurs\sql"


def run_file(conn, path, autocommit=False):
    name = os.path.basename(path)
    with open(path, encoding="utf-8") as f:
        sql = f.read()
    conn.autocommit = autocommit
    cur = conn.cursor()
    try:
        cur.execute(sql)
        if not autocommit:
            conn.commit()
        print(f"OK   {name}")
        return True
    except Exception as e:
        if not autocommit:
            conn.rollback()
        msg = str(e).strip()
        print(f"FAIL {name}\n     {msg}")
        # показать номер строки скрипта
        diag = getattr(e, "diag", None)
        if diag is not None and getattr(diag, "statement_position", None):
            pos = int(diag.statement_position)
            print("     ...", sql[max(0, pos - 120):pos + 120].replace("\n", " | "))
        return False
    finally:
        cur.close()


if __name__ == "__main__":
    args = sys.argv[1:]
    conn = psycopg2.connect(**DSN)
    ok = True
    for a in args:
        p = a if os.path.isabs(a) else os.path.join(SQL_DIR, a)
        ok = run_file(conn, p, autocommit=("--autocommit" in sys.argv)) and ok
        if not ok:
            break
    conn.close()
    sys.exit(0 if ok else 1)
