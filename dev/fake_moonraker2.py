# -*- coding: utf-8 -*-
"""Fake Moonraker that also serves printer_gcode_macro.cfg, records every upload."""
import http.server
import json
import re
import socketserver
import threading
import urllib.parse

PORT = 18110
REMOTE_MACRO = b"#OLD MACRO FILE ON PRINTER\n[gcode_macro GLOBAL_PARAM]\nvariable_x: 1\n"
STATE = {"printer_cfg": b"[[[startup_gcode]]]\nG28\n", "macro": REMOTE_MACRO,
         "uploads": [], "gcode": [], "restarts": 0}


class H(http.server.BaseHTTPRequestHandler):
    def log_message(self, *a):
        pass

    def _send(self, body: bytes, ctype="application/json", code=200):
        self.send_response(code)
        self.send_header("Content-Type", ctype)
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self):
        p = urllib.parse.urlparse(self.path)
        if p.path == "/server/info":
            return self._send(json.dumps({"result": {"klippy_state": "ready"}}).encode())
        if p.path == "/printer/objects/query":
            return self._send(json.dumps({"result": {"status": {"print_stats": {"state": "standby"}}}}).encode())
        if p.path == "/server/files/config/printer.cfg":
            return self._send(STATE["printer_cfg"], "text/plain")
        if p.path == "/server/files/config/printer_gcode_macro.cfg":
            return self._send(STATE["macro"], "text/plain")
        if p.path == "/__state":
            return self._send(json.dumps({
                "uploads": STATE["uploads"],
                "gcode": STATE["gcode"],
                "restarts": STATE["restarts"],
                "printer_cfg": STATE["printer_cfg"].decode("utf-8", "replace"),
            }).encode())
        return self._send(b'{"error":"nf"}', code=404)

    def do_POST(self):
        p = urllib.parse.urlparse(self.path)
        n = int(self.headers.get("Content-Length") or 0)
        raw = self.rfile.read(n) if n else b""
        if p.path == "/server/files/upload":
            ctype = self.headers.get("Content-Type", "")
            boundary = ctype.split("boundary=")[-1].strip().encode()
            name, data, root = None, b"", "gcodes"
            for part in raw.split(b"--" + boundary):
                if b"Content-Disposition" not in part:
                    continue
                head, _, body = part.partition(b"\r\n\r\n")
                head_s = head.decode("utf-8", "replace")
                body = body.rstrip(b"\r\n")
                if 'name="file"' in head_s:
                    m = re.search(r'filename="([^"]*)"', head_s)
                    if m:
                        name = m.group(1)
                    data = body
                elif 'name="root"' in head_s:
                    root = body.decode(errors="replace").strip()
            STATE["uploads"].append({"name": name, "root": root, "size": len(data)})
            if name == "printer.cfg":
                STATE["printer_cfg"] = data
            if name == "printer_gcode_macro.cfg":
                STATE["macro"] = data
            return self._send(b'{"action":"create_file"}')
        if p.path == "/printer/gcode/script":
            script = urllib.parse.parse_qs(p.query).get("script", [""])[0]
            STATE["gcode"].append(script)
            if script == "FIRMWARE_RESTART":
                STATE["restarts"] += 1
            return self._send(b'{"result":"ok"}')
        return self._send(b'{"error":"nf"}', code=404)


class S(socketserver.ThreadingTCPServer):
    allow_reuse_address = True


if __name__ == "__main__":
    print(f"fake on {PORT}", flush=True)
    S(("127.0.0.1", PORT), H).serve_forever()
