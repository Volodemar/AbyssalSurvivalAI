import argparse
import json
from collections import Counter
from datetime import datetime
from pathlib import Path

from serve_input import LOG

NAMES = {
    "start": "Начало записи", "mark": "Метка F8", "end": "Страница закрыта", "blur": "Потеря фокуса",
    "focus": "Возврат фокуса", "mode": "Смена режима", "request": "Запрос захвата",
    "denied": "Отказ захвата", "pointerlockerror": "Ошибка блокировки", "pointerlockchange": "Изменение блокировки",
    "pointerdown": "Нажатие", "pointerup": "Отпускание", "click": "Щелчок", "mouseleave": "Выход за полотно",
    "mouseenter": "Возврат на полотно", "windowLeave": "Выход за страницу", "windowEnter": "Возврат на страницу",
    "noFrame": "Есть движение, нет отсчёта Unity", "visibilitychange": "Видимость вкладки", "frame": "Кадр",
    "returnX": "Обратный ход X", "returnY": "Обратный ход Y",
    "filteredX": "Движение без команды X", "filteredY": "Движение без команды Y",
    "turnMissingX": "Команда без поворота X", "turnMissingY": "Команда без поворота Y",
    "targetAtExit": "При выходе был подсвечен прибор", "offCanvas": "Нажатие за полотном",
    "releaseOutside": "Прибор отпущен за полотном", "drifting": "Смещение при заявленном захвате",
    "canvasFocus": "Фокус полотна", "canvasBlur": "Полотно потеряло фокус",
    "idleX": "Самоповорот X", "idleY": "Самоповорот Y",
    "lockJump": "После ЛКМ отсечён скачок к началу захвата",
    "delayedJump": "Отсечён запоздалый скачок после ЛКМ", "manualRelock": "Восстановление по R",
    "marginJump": "Отсечён скачок с поля за краем игры",
    "resizeJump": "Отсечён скачок после изменения размеров",
    "driftRelock": "Восстановление при дрейфе", "keyRetry": "Повтор по игровой клавише",
    "verticalRelease": "Короткое отпускание после вертикального хода",
    "bounded": "Оконное управление с видимым указателем", "edgeLeave": "Вход в защитное поле",
    "edgePress": "Пропуск нажатия у рамки", "edgeEnter": "Возврат в рабочую область",
    "screenEnter": "Включён полный экран", "screenExit": "Выход из полного экрана",
    "windowMoved": "Пауза при смещении окна", "windowResized": "Пауза при изменении размера окна",
    "fullscreenLost": "Пауза при выходе из полного экрана",
    "clickHeld": "Щелчок без освобождения мыши",
    "clickRelock": "Перезахват после клика", "auxclick": "Щелчок дополнительной кнопкой",
    "relocked": "Захват восстановлен", "relockFailed": "Восстановление прервано",
    "hoverOutside": "Прибор при мыши вне поля", "clickOffTarget": "Щелчок по полю мимо игры",
    "actionMissing": "Нет действия по прибору", "pressMissing": "Unity не получила нажатие",
}
ZONES = {"unknown": "?", "canvas": "игра", "margin": "поле", "outside": "за страницей", "locked": "захват"}


def records(log):
    for path in [Path(str(log) + ".2"), Path(str(log) + ".1"), log]:
        if not path.is_file():
            continue
        with path.open(encoding="utf-8") as file:
            for line in file:
                try:
                    yield json.loads(line)
                except json.JSONDecodeError:
                    continue


def stamp(row):
    return datetime.fromtimestamp(row["time"] / 1000).strftime("%H:%M:%S.%f")[:-3]


def describe(row):
    kind = row["type"]
    fields = [stamp(row), "#" + str(row["n"]), {0: "окно", 1: "рубка", 2: "вода"}.get(row["mode"], "?"),
              NAMES.get(kind, kind), ZONES.get(row["zone"], "?")]
    if row.get("phase"):
        fields.append(row["phase"])
    if "pointerId" in row:
        fields.append(f'id={row["pointerId"]}')
    if row.get("xy") is not None:
        fields.append(str(row["xy"]))
    if row.get("drift"):
        fields.append("расхождение захвата")
    if row.get("clutch"):
        fields.append("ПКМ")
    if not row.get("focus"):
        fields.append("без фокуса")
    elif not row.get("active"):
        fields.append("фокус вне полотна")
    if not row.get("visible"):
        fields.append("скрыта")
    for field in ("error", "mark", "hover", "held", "action", "dropped"):
        if row.get(field):
            fields.append(field + "=" + str(row[field]))
    if "button" in row:
        fields.append("кнопка=" + str(row["button"]))
    if kind == "bounds":
        fields.append(f'окно {row["view"][0]}×{row["view"][1]} полотно {row["rect"]}')
    if kind == "frame":
        fields.append(f'мышь {row["raw"][:2]} → ввод {row["filtered"]} → команда {row["command"]} → факт {row["delta"]}')
        if abs(row["command"][0]) > 180:
            fields.append("факт по модулю 360°")
        if row.get("outside"):
            fields.append("за границей управления")
        if row["mode"] == 2 and "pan" in row:
            fields.append(f'край {row["pan"]} возврат {row["returning"]}')
        if row["mode"] == 1:
            fields.append(f'указатель {row["aim"]} флаги {row["flags"]}')
    fields.extend(NAMES.get(value, value) for value in row.get("notes", []))
    return "  ".join(fields)


def window_report(rows):
    pressed = released = previous = None
    unpaired, clicks, sizes = [], [], []
    for row in rows:
        kind = row["type"]
        if kind == "mode":
            if not (row["mode"] == 2 and pressed and pressed[0] == 0 and pressed[2] == 1):
                pressed = released = None
        elif kind in ("pointercancel", "blur"):
            pressed = released = None
        elif kind == "lostpointercapture" and pressed and pressed[1] == row.get("pointerId"):
            pressed = None
        elif kind == "pointerdown":
            pressed = row.get("button"), row.get("pointerId"), row["mode"]
            released = None
        elif kind == "pointerup":
            if pressed and pressed[:2] == (row.get("button"), row.get("pointerId")) and not row.get("buttons"):
                released = pressed[0]
            else:
                unpaired.append(row["n"])
                released = None
            pressed = None
        elif kind in ("click", "auxclick"):
            if row["lock"] and released == row.get("button") and row.get("hitCanvas"):
                clicks.append(row["n"])
            released = None
        elif kind == "bounds":
            size = row["view"][:2]
            if previous and size != previous and row["lock"] and row["mode"]:
                sizes.append(size)
            previous = size
    results = {r["n"] - 1 for r in rows if r["type"] in ("clickHeld", "clickRelock", "driftRelock")}
    if clicks or unpaired:
        missed = [n for n in clicks if n not in results]
        print("Парных щелчков при захвате", len(clicks), "без обработки", len(missed),
              "отпусканий без нажатия", len(unpaired))
        if missed:
            print("Первые номера для сверки", *missed[:12])
    kept = sum(r["type"] == "clickHeld" for r in rows)
    if kept:
        print("Щелчков с сохранением захвата", kept)
    exits = [r for r in rows if r["type"] == "windowLeave" and r["mode"] and
             r.get("phase") in ("release", "restore") and not r["lock"]]
    if exits:
        print("Выходов за окно при перезахвате", len(exits), "из них вверх",
              sum(bool(r.get("xy")) and r["xy"][1] < 0 for r in exits))
    if sizes:
        widths, heights = zip(*sizes)
        print("Изменений окна при захвате", len(sizes), "ширина", min(widths), "—", max(widths),
              "высота", min(heights), "—", max(heights))
    jumps = Counter(r["type"] for r in rows if r["type"] in ("resizeJump", "marginJump"))
    if jumps:
        print("Отсечено скачков после изменения окна", jumps["resizeJump"], "с боковых полей", jumps["marginJump"])


def report(args):
    newest = {}
    for row in records(args.log):
        newest[row["session"]] = row
    if not newest:
        print("Сеансов пока нет.")
        return
    if args.list:
        for key, row in newest.items():
            print(key, stamp(row), row["n"])
        return
    session = args.session or max(newest, key=lambda key: newest[key]["time"])
    rows = sorted((r for r in records(args.log) if r["session"] == session), key=lambda r: r["n"])
    if not rows:
        raise SystemExit("Сеанс не найден.")
    marks = [r for r in rows if r["type"] == "mark"]
    counts = Counter(t for r in rows for t in r.get("notes", []))
    print("Сеанс", session, stamp(rows[0]), "—", stamp(rows[-1]), "записей", len(rows))
    locks = [r["lock"] for r in rows if r["type"] == "pointerlockchange"]
    gains = sum(current and not previous for previous, current in zip([False] + locks, locks))
    print("Запросов захвата", sum(r["type"] == "request" for r in rows),
          "отказов", sum(r["type"] == "denied" for r in rows),
          "переходов к захвату", gains)
    window_report(rows)
    for event in ("verticalRelease", "bounded", "edgeLeave", "edgePress", "edgeEnter", "screenEnter", "screenExit", "fullscreenLost", "windowMoved", "windowResized"):
        total = sum(row["type"] == event for row in rows)
        if total:
            print(NAMES[event], total)
    locked_steps = [r for r in rows if r["type"] == "frame" and r["lock"] and r["raw"][4] == 1]
    if locked_steps:
        step = max(locked_steps, key=lambda r: max(abs(n) for n in r["raw"][:2]))
        print("Наибольшее одиночное смещение при захвате", describe(step))
    repairs = Counter(r["type"] for r in rows if r["type"] in
                      ("lockJump", "delayedJump", "driftRelock", "keyRetry", "clickRelock", "manualRelock", "relocked", "relockFailed"))
    if repairs:
        print("Скачков после ЛКМ", repairs["lockJump"] + repairs["delayedJump"],
              "из них поздних", repairs["delayedJump"],
              "перезахватов по клику", repairs["clickRelock"], "восстановлено", repairs["relocked"],
              "прервано", repairs["relockFailed"], "по дрейфу", repairs["driftRelock"],
              "повторов по клавише", repairs["keyRetry"])
    if repairs["manualRelock"]:
        print("Ручных восстановлений в прежней версии", repairs["manualRelock"])
    for mode, name in [(1, "Рубка"), (2, "Вода")]:
        idle = [r for r in rows if r["type"] == "frame" and r["mode"] == mode and
                (r["phase"] == "free" if "phase" in r else not r["lock"] or r["drift"]) and not r["raw"][4] and not (r["flags"] & 48) and
                not r["held"] and any(abs(v) > .01 for v in r["delta"])]
        print(name, "отсчётов с поворотом без движения мыши при отказе", len(idle))
    print("Метки F8", ", ".join(f'{r["mark"]} в {stamp(r)}' for r in marks) or "нет")
    print("Пропуски номеров", rows[-1]["n"] - rows[0]["n"] + 1 - len(rows))
    for label, amount in counts.items():
        print(NAMES.get(label, label), amount)
    if args.mark is not None:
        mark = next((r for r in marks if r["mark"] == args.mark), None)
        if not mark:
            raise SystemExit("Метка не найдена.")
        selected = [r for r in rows if abs(r["ms"] - mark["ms"]) <= args.seconds * 1000]
    elif args.tail:
        selected = rows[-args.tail:]
    else:
        selected = [r for r in rows if r["type"] not in ("frame", "bounds") or r.get("notes") or r.get("action")][-50:]
    for row in selected:
        print(describe(row))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Сопоставить движения мыши и камеры")
    parser.add_argument("--log", default=LOG, type=Path)
    parser.add_argument("--list", action="store_true")
    parser.add_argument("--session")
    parser.add_argument("--mark", type=int)
    parser.add_argument("--seconds", type=float, default=3)
    parser.add_argument("--tail", type=int)
    report(parser.parse_args())
