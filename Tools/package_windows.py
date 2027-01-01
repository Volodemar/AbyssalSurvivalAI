import argparse
import hashlib
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile

ROOT = Path(__file__).resolve().parents[1]
BUILDS = ROOT / "Abyssal Survival AI/Builds"
PYTHON = "df901e84a896ff1ee720ad03377e0c8d8c2244fda79808aeeaff6316df1cb75c"
FILES = ("index.html", "Build/docs.loader.js", "Build/docs.framework.js", "Build/docs.data", "Build/docs.wasm")
HELP = """Abyssal Survival AI • Windows x64 • WebGL

Распакуйте архив целиком в папку с правом записи. Запускайте только один сервер.

Play.cmd открывает игру без записи.
Play-with-log.cmd открывает игру с локальной записью мыши и игровых действий.
Если браузер не открылся, скопируйте адрес из окна сервера в Opera.
Держите окно сервера открытым до завершения игры. Для остановки нажмите в нём Ctrl+C.

Повернитесь вправо и нажмите на скафандр рядом с кислородным баллоном.
Плывите на W, откройте сундук по E и ещё раз нажмите E для сбора монет. Следите за красными метками акул.
Чтобы вернуться, наведитесь на батискаф в пределах 5 м и нажмите Tab.
В кресле слева от рычагов можно купить пульт WASD за 15 монет. W и S меняют ход, A и D поворачивают.
При нажатии и отпускании игровых кнопок мышь остаётся захваченной. На паузе и в окне покупки мышь свободна.
Главное меню работает в окне. «Новая игра» и «Продолжить» открывают рейс на полном экране.
При сбое нажмите F8 в версии с записью.
При дрейфе игра сама восстанавливает захват. После отказа она повторит запрос при следующем нажатии WASD, E, пробела или стрелки.
Esc открывает паузу со свободной мышью на полном экране. «Продолжить» возвращает управление и при необходимости восстанавливает полный экран. «В главное меню» сохраняет рейс и возвращает игру в окно.

При записи в заголовке вкладки видна отметка «Запись ввода».
Файл Logs\\Input\\pointer.jsonl остаётся на этом компьютере.
Сервер принимает данные только на 127.0.0.1. Автоматической отправки разработчику нет.
Сохранения принадлежат конкретному браузеру и адресу. Архив их не содержит.

В комплекте Python 3.14.6 для Windows x64. Установка не нужна.
Источник https://www.python.org/downloads/release/python-3146/
Лицензия в Runtime\\LICENSE.txt.
"""


def launcher(mode):
    lines = ["@echo off", "setlocal", 'pushd "%~dp0" || exit /b 1',
             f'".\\Runtime\\python.exe" -I -B -X utf8 ".\\Tools\\serve_input.py" --open {mode}',
             "if errorlevel 1 pause", "popd", "endlocal"]
    return ("\r\n".join(lines) + "\r\n").encode("ascii")


def package(runtime):
    if hashlib.sha256(runtime.read_bytes()).hexdigest() != PYTHON:
        raise SystemExit("Нужен официальный python-3.14.6-embed-amd64.zip с контрольной суммой из релиза.")
    output = BUILDS / "Abyssal-WebGL-Win64.zip"
    pending = output.with_suffix(".zip.tmp")
    with ZipFile(runtime) as python, ZipFile(pending, "w", ZIP_DEFLATED) as archive:
        for item in python.namelist():
            archive.writestr("Runtime/" + item, python.read(item))
        for subdir in ("docs", "Input/docs"):
            for name in FILES:
                path = BUILDS / subdir / name
                target = path.relative_to(BUILDS if subdir == "docs" else ROOT)
                if subdir == "docs" and (ROOT / target).read_bytes() != path.read_bytes():
                    raise SystemExit(f"Сначала синхронизируйте {target}.")
                archive.write(path, target)
        for name in ("Tools/serve_input.py", "Tools/input_trace.js"):
            archive.write(ROOT / name, name)
        archive.writestr("Play.cmd", launcher("normal"))
        archive.writestr("Play-with-log.cmd", launcher("trace"))
        archive.writestr("README-Windows.txt", HELP.replace("\n", "\r\n").encode("utf-8-sig"))
    with ZipFile(pending) as archive:
        if archive.testzip() is not None:
            raise SystemExit("Ошибка проверки архива.")
    pending.replace(output)
    print(output)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Собрать локальный WebGL-пакет для Windows x64")
    parser.add_argument("runtime", type=Path)
    package(parser.parse_args().runtime)
