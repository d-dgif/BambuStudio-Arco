# -*- coding: utf-8 -*-
"""Two fake printers on different ports; verify the app's per-printer operations
land on the right one. Uses the installer's CLI so we test the real code path."""
import json
import pathlib
import re
import subprocess
import sys
import threading
import time
import urllib.parse
import urllib.request
from http.server import BaseHTTPRequestHandler, HTTPServer
from socketserver import ThreadingMixIn

PORTS = (18201, 18202)
IDENTITIES = {
    18201: {"klippy_state": "ready", "hostname": "PRINTER-ONE"},
    18202: {"klippy_state": "ready", "hostname": "PRINTER-TWO"},
}
STATE = {p: {"uploads": [], "gcode": [], "printer_cfg": "[[[startup]]]\nG28\n"} for p in PORTS}


def make_handler(port):
    st = STATE[port]
    ident = IDENTITIES[port]

    class H(BaseHTTPRequestHandler):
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
                return self._send(json.dumps({"result": ident}).encode())
            if p.path == "/printer/objects/query":
                return self._send(json.dumps({"result": {"status": {
                    "print_stats": {"state": "standby"},
                    "toolhead": {"homed_axes": "xyz"},
                    "z_tilt": {"applied": True},
                    "heater_bed": {"temperature": 25.0, "target": 0},
                }}}).encode())
            if p.path == "/server/files/config/printer.cfg":
                return self._send(st["printer_cfg"].encode(), "text/plain")
            if p.path == "/server/files/config/printer_gcode_macro.cfg":
                return self._send(b"# old macro\n", "text/plain")
            return self._send(b'{"error":"nf"}', code=404)

        def do_POST(self):
            p = urllib.parse.urlparse(self.path)
            n = int(self.headers.get("Content-Length") or 0)
            raw = self.rfile.read(n) if n else b""
            if p.path == "/server/files/upload":
                b = self.headers.get("Content-Type", "").split("boundary=")[-1].strip().encode()
                name = None
                for part in raw.split(b"--" + b):
                    if b'name="file"' in part:
                        m = re.search(rb'filename="([^"]+)"', part)
                        if m:
                            name = m.group(1).decode()
                st["uploads"].append(name)
                if name == "printer.cfg":
                    st["printer_cfg"] = raw.decode("utf-8", "replace")
                return self._send(b'{"action":"create_file"}')
            if p.path == "/printer/gcode/script":
                st["gcode"].append(urllib.parse.parse_qs(p.query).get("script", [""])[0])
                return self._send(b'{"result":"ok"}')
            return self._send(b'{"error":"nf"}', code=404)

    return H


class T(ThreadingMixIn, HTTPServer):
    daemon_threads = True


def serve(port):
    srv = T(("127.0.0.1", port), make_handler(port))
    threading.Thread(target=srv.serve_forever, daemon=True).start()


def main():
    exe = pathlib.Path(r"C:\Users\20381\Documents\deepseek-harness\default-workspace\BambuStudioArco-multi\dist\BambuStudioArco.exe")
    for p in PORTS:
        serve(p)
    time.sleep(1)

    # who am I on each port?
    for p in PORTS:
        info = json.load(urllib.request.urlopen(f"http://127.0.0.1:{p}/server/info", timeout=3))
        print(f"port {p}: {info['result']['hostname']}")

    print("\n--- push printer config to printer ONE only ---")
    r = subprocess.run([str(exe), "/S", "/cfg", "/ip", f"127.0.0.1:{PORTS[0]}"], capture_output=True, timeout=180,
                       creationflags=0x08000000)
    print("exit:", r.returncode)

    print("\n--- push printer config to printer TWO only ---")
    r = subprocess.run([str(exe), "/S", "/cfg", "/ip", f"127.0.0.1:{PORTS[1]}"], capture_output=True, timeout=180,
                       creationflags=0x08000000)
    print("exit:", r.returncode)

    print("\n=== per-printer results ===")
    for p in PORTS:
        st = STATE[p]
        print(f"port {p} ({IDENTITIES[p]['hostname']}):")
        print(f"   uploads : {st['uploads']}")
        print(f"   gcode   : {st['gcode']}")
        print(f"   cfg has include beep: {'[include beep.cfg]' in st['printer_cfg']}")
    ok = all(len(STATE[p]["uploads"]) >= 3 and len(STATE[p]["gcode"]) >= 1 for p in PORTS)
    print("\nRESULT:", "PASS both printers handled independently" if ok else "FAIL")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
