import argparse
import json
import logging
import math
import re
import shutil
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from logging.handlers import RotatingFileHandler
from pathlib import Path
from urllib.parse import urlsplit

ROOT = Path(__file__).resolve().parents[1]
NORMAL = ROOT / "docs"
DIAGNOSTIC = ROOT / "Abyssal Survival AI/Builds/Input/docs"
LOG = ROOT / "Logs/Input/pointer.jsonl"
MIME = {"docs.wasm": "application/wasm", "docs.loader.js": "application/javascript",
        "docs.framework.js": "application/javascript", "docs.data": "application/octet-stream"}
FIELDS = set("n ms type mode phase pointerId zone xy focus visible active lock drift capture buttons frame dt raw first age filtered command look delta aim outside pan returning clutch hover held action flags notes error mark rect view button hitCanvas".split())


def value_ok(value):
    if value is None or isinstance(value, bool):
        return True
    if isinstance(value, (int, float)):
        return math.isfinite(value) and abs(value) < 1e15
    if isinstance(value, list):
        return len(value) <= 8 and all(not isinstance(v, list) and value_ok(v) for v in value)
    return isinstance(value, str) and re.fullmatch(r"[a-zA-Z0-9_]{0,60}", value)


def decode(payload):
    data = json.loads(payload)
    if not isinstance(data, dict) or not re.fullmatch("[a-z0-9]{6,24}", str(data.get("session", ""))):
        raise ValueError()
    rows = data.get("rows")
    if not isinstance(rows, list) or not 1 <= len(rows) <= 48:
        raise ValueError()
    if type(data.get("started")) is not int or type(data.get("dropped")) is not int:
        raise ValueError()
    for row in rows:
        if not isinstance(row, dict) or not row.keys() <= FIELDS or not all(map(value_ok, row.values())):
            raise ValueError()
        if type(row.get("n")) is not int or type(row.get("ms")) not in (int, float) or not isinstance(row.get("type"), str):
            raise ValueError()
    result = []
    for i, row in enumerate(rows):
        if not i and data["dropped"]:
            row["dropped"] = data["dropped"]
        result.append(json.dumps(dict(session=data["session"], time=data["started"] + round(row["ms"]), **row),
                                 separators=(",", ":"), allow_nan=False))
    return result


class Game(BaseHTTPRequestHandler):
    def log_message(self, *_):
        pass

    def allowed(self):
        return self.headers.get("Host") == self.server.address

    def respond(self, kind, size):
        self.send_response(200)
        self.send_header("Content-Type", kind)
        self.send_header("Content-Length", str(size))
        self.send_header("Cache-Control", "no-store")
        self.send_header("X-Content-Type-Options", "nosniff")
        self.send_header("Cross-Origin-Resource-Policy", "same-origin")
        self.end_headers()

    def do_GET(self):
        if not self.allowed():
            return self.send_error(403)
        target = urlsplit(self.path)
        if target.path in ("/", "/index.html") and target.query == "trace=1":
            page = (DIAGNOSTIC / "index.html").read_text(encoding="utf-8")
            page = page.replace('"Build/', '"/_trace/Build/').replace(
                '<script src="/_trace/Build/docs.loader.js">',
                '<script src="/_trace/input_trace.js"></script><script src="/_trace/Build/docs.loader.js">')
            raw = page.encode()
            self.respond("text/html; charset=utf-8", len(raw))
            self.wfile.write(raw)
            return
        if target.path in ("/", "/index.html"):
            file, kind = NORMAL / "index.html", "text/html; charset=utf-8"
        elif target.path == "/_trace/input_trace.js":
            file, kind = ROOT / "Tools/input_trace.js", "application/javascript; charset=utf-8"
        elif target.path == "/.nojekyll":
            file, kind = NORMAL / ".nojekyll", "text/plain"
        else:
            name = target.path.split("/")[-1]
            if name not in MIME or target.path not in ("/Build/" + name, "/_trace/Build/" + name):
                return self.send_error(404)
            file = (DIAGNOSTIC if target.path.startswith("/_trace/") else NORMAL) / "Build" / name
            kind = MIME[name]
        if not file.is_file():
            return self.send_error(404)
        self.respond(kind, file.stat().st_size)
        with file.open("rb") as stream:
            shutil.copyfileobj(stream, self.wfile)

    def do_POST(self):
        if not self.allowed() or self.headers.get("Origin") != "http://" + self.server.address:
            return self.send_error(403)
        if self.path != "/_input" or self.headers.get_content_type() != "application/json":
            return self.send_error(404)
        try:
            size = int(self.headers.get("Content-Length", 0))
            if not 0 < size <= 60000:
                return self.send_error(413)
            lines = decode(self.rfile.read(size))
        except (ValueError, TypeError, RecursionError, OverflowError):
            return self.send_error(400)
        for line in lines:
            self.server.journal.info(line)
        self.send_response(204)
        self.end_headers()


def serve(port, log, launch=None):
    if not (DIAGNOSTIC / "index.html").is_file():
        raise SystemExit("Сначала выполните AbyssalBuild.TraceWebGL.")
    with ThreadingHTTPServer(("127.0.0.1", port), Game) as server:
        server.address = f"127.0.0.1:{server.server_port}"
        log.parent.mkdir(mode=0o700, parents=True, exist_ok=True)
        handler = RotatingFileHandler(log, maxBytes=16 * 1024 * 1024, backupCount=2, encoding="utf-8", delay=True)
        server.journal = logging.getLogger("input")
        server.journal.setLevel(logging.INFO)
        server.journal.addHandler(handler)
        url = f"http://{server.address}/"
        if launch != "trace":
            print(f"Игра без записи {url}", flush=True)
        if launch != "normal":
            print(f"Игра с записью {url}?trace=1  Журнал {log}", flush=True)
        if launch:
            import webbrowser
            webbrowser.open_new_tab(url + ("?trace=1" if launch == "trace" else ""))
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            pass
        finally:
            handler.close()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Локальный запуск диагностики мыши")
    parser.add_argument("--port", type=int, default=8080)
    parser.add_argument("--log", type=Path, default=LOG)
    parser.add_argument("--open", choices=["normal", "trace"])
    args = parser.parse_args()
    serve(args.port, args.log.resolve(), args.open)
