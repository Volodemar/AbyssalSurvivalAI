import argparse
from pathlib import Path
import re
import sys
from urllib.parse import unquote


def read(path):
    return path.read_text(encoding="utf-8")


def require(ok, message):
    if not ok:
        errors.append(message)


def parse_index(index):
    rows = {}
    require("| Уровень | Тренд | Применимость | Действие |" in index, "Не найдена шапка реестра")
    for number, line in enumerate(index.splitlines(), 1):
        if not line.startswith("|") or line.startswith(("| Скилл |", "|---")):
            continue
        cells = [s.strip() for s in line.strip("|").split("|")]
        if len(cells) != 8 or not all(cells) or not line.endswith("|"):
            errors.append(f"Строка {number} — ожидаются восемь заполненных ячеек")
            continue
        link, task, status, level, trend, scope, action, reason = cells
        match = re.fullmatch(r"\[`([a-z0-9-]+)`\]\(\1/SKILL\.md\)", link)
        if not match:
            errors.append(f"Строка {number} — неверны имя или ссылка на SKILL.md")
            continue
        name = match[1]
        require(name not in rows, f"{name} — повтор")
        require((status == "planned" and level == "0") or
                (status == "fixed" and level in ("1", "2", "3")), f"{name} — статус и уровень")
        require(trend in ("=", "↑", "↓") and (trend, level) not in (("↑", "0"), ("↓", "3")),
                f"{name} — направление изменения")
        require(scope in ("проект", "кандидат", "основа"), f"{name} — применимость")
        require(scope == "проект" or status == "fixed", f"{name} — неподтверждённый перенос")
        require(scope != "основа" or level in ("2", "3"), f"{name} — нет повторного подтверждения основы")
        require(action in ("вести", "сжать", "разделить"), f"{name} — действие")
        rows[name] = task, status, level, trend, scope, action, reason
    return rows


def check_card(name, expected):
    card = skills / name / "SKILL.md"
    if not card.is_file() or not card.resolve().is_relative_to(root):
        errors.append(f"{name} — отсутствует локальный SKILL.md")
        return
    sections = read(card).split("---", 2)
    if len(sections) != 3 or sections[0].strip() or not sections[2].strip():
        errors.append(f"{name} — нужна шапка и непустая процедура")
        return
    fields = re.findall(r"^ *(name|description|status): +(.+)$", sections[1], re.M)
    meta = dict(fields)
    require(len(fields) == 3 and meta.get("name") == name and meta.get("description", "").strip(),
            f"{name} — проверьте шапку")
    require(meta.get("status") == expected, f"{name} — статус расходится с реестром")


def check_links(path):
    for line in re.sub(r"```.*?```", "", read(path), flags=re.S).splitlines():
        for link in re.findall(r"\]\(([^)]+)\)", line):
            if link.startswith(("https://", "http://", "#")):
                continue
            target = (path.parent / unquote(link.split("#")[0])).resolve()
            require(target.is_relative_to(root) and target.exists(), f"{path.relative_to(root)} — ссылка {link}")


def main():
    parser = argparse.ArgumentParser(description="Сверить локальные скиллы или выбрать решение по симптому")
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--find", help="Искать только среди fixed по словам из указателя")
    mode.add_argument("--review", action="store_true", help="Показать изменения, кандидатов, основы и открытые вопросы")
    parser.add_argument("--min-level", type=int, choices=(1, 2, 3), default=1)
    args = parser.parse_args()
    index = skills / "README.md"
    rows = parse_index(read(index))
    if args.find is not None:
        terms = args.find.casefold().split()
        if not terms:
            parser.error("Введите симптом")
        matches = []
        for name, (task, status, level, *_) in rows.items():
            text = (name + " " + task).casefold()
            if status == "fixed" and level in ("1", "2", "3") and int(level) >= args.min_level and all(t in text for t in terms):
                check_card(name, status)
                matches.append(name)
        if errors:
            sys.exit("\n".join(errors))
        if not matches:
            sys.exit("Нет подходящего fixed. Уточните слова или запланируйте местную проверку.")
        for name in sorted(matches, key=lambda n: rows[n][2], reverse=True):
            print(f"skills/{name}/SKILL.md", *rows[name], sep=" · ")
        return

    cards = sorted(skills.glob("*/SKILL.md"))
    found = {p.parent.name for p in cards}
    for name in sorted(found ^ rows.keys()):
        errors.append(f"{name} — проверьте каталог и строку реестра")
    for name, row in rows.items():
        check_card(name, row[1])
    docs = root / "DOCUMENTS"
    for path in [root / "AGENTS.md", index, docs / "START.md", docs / "APPROACH.md",
                 docs / "GAME.md", docs / "ARCHITECTURE.md", docs / "CHECKS.md", docs / "REJECTED.md"]:
        require(path.is_file(), f"Отсутствует {path.relative_to(root)}")
    require(bool(rows), "Пустой реестр")
    start = docs / "START.md"
    routes = read(start) if start.is_file() else ""
    for name in rows:
        require(f"`{name}`" in routes, f"{name} — нет маршрута в DOCUMENTS/START.md")
    for path in [root / "README.md", root / "Blender/README.md"]:
        require(path.is_file(), f"Отсутствует {path.relative_to(root)}")
    pages = [root / "README.md", root / "AGENTS.md", root / "Blender/README.md", index, *cards, *docs.glob("*.md")]
    for page in pages:
        if page.is_file():
            check_links(page)
    if errors:
        sys.exit("\n".join(errors))
    if args.review:
        for name, (task, status, level, trend, scope, action, reason) in rows.items():
            if trend != "=" or scope != "проект" or action != "вести" or status == "planned":
                print(name, status, level, trend, scope, action, reason, sep=" · ")
    print(f"Проверено {len(rows)} скиллов, fixed {sum(r[1] == 'fixed' for r in rows.values())}. "
          "Сверены структура и локальные ссылки.")


root = Path(__file__).resolve().parents[1]
skills = root / "skills"
errors = []
if __name__ == "__main__":
    if not (skills / "README.md").is_file():
        sys.exit("Нужен skills/README.md в корне проекта.")
    main()
