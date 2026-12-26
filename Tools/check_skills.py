from pathlib import Path
import re
import sys


root = Path(__file__).resolve().parents[1]
skills = root / "skills"
start = (root / "DOCUMENTS/START.md").read_text(encoding="utf-8")
index = (skills / "README.md").read_text(encoding="utf-8")
entries = re.findall(r"^\| `([a-z0-9-]+)` \| [^|]+ \| `(planned|fixed)` \|$", index, re.M)
registered = dict(entries)
errors = []
if not registered or len(entries) != len(registered):
    errors.append("Пустой реестр или повтор имени в skills/README.md")

files = sorted(skills.glob("*/SKILL.md"))
folders = {file.parent.name for file in files}
for missing in sorted(folders ^ registered.keys()):
    errors.append(f"{missing} — проверьте каталог и строку реестра")

for file in files:
    text = file.read_text(encoding="utf-8")
    fields = text.split("---", 2)
    name = file.parent.name
    if len(fields) != 3 or fields[0].strip():
        errors.append(f"{name} — отсутствует шапка")
        continue
    meta = dict(re.findall(r"^ *(name|description|status): +(.+)$", fields[1], re.M))
    if meta.get("name") != name or not meta.get("description"):
        errors.append(f"{name} — неверное имя или пустое описание")
    if meta.get("status") != registered.get(name):
        errors.append(f"{name} — статус в шапке и реестре различается")
    if f"`{name}`" not in start:
        errors.append(f"{name} — нет маршрута в DOCUMENTS/START.md")

for path in [root / "AGENTS.md", root / "README.md", root / "Blender/README.md", skills / "README.md", *files, *sorted((root / "DOCUMENTS").glob("*.md"))]:
    text = path.read_text(encoding="utf-8")
    for link in re.findall(r"\]\(([^)]+)\)", text):
        if link.startswith(("https://", "http://", "#")):
            continue
        target = (path.parent / link.split("#")[0].replace("%20", " ")).resolve()
        if not target.is_relative_to(root) or not target.exists():
            errors.append(f"{path.relative_to(root)} — проверьте ссылку {link}")

if errors:
    sys.exit("\n".join(errors))
print(f"Проверено скиллов — {len(files)}. Имена, статусы, маршруты и локальные ссылки согласованы.")
