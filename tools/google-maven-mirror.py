import http.server, subprocess, sys
class H(http.server.BaseHTTPRequestHandler):
    def do_GET(self):
        url = "https://dl.google.com/dl/android" + self.path
        r = subprocess.run(["curl","-s","-m","120","-w","\n%{http_code}",url], capture_output=True)
        body, _, code = r.stdout.rpartition(b"\n")
        code = int(code or 502)
        self.send_response(code)
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        if code == 200: self.wfile.write(body)
    def do_HEAD(self):
        url = "https://dl.google.com/dl/android" + self.path
        r = subprocess.run(["curl","-sI","-m","60",url], capture_output=True, text=True)
        code = 404
        for line in r.stdout.splitlines():
            if line.startswith("HTTP/") and "Connection" not in line:
                try: code = int(line.split()[1])
                except: pass
        self.send_response(code); self.end_headers()
    def log_message(self, *a): pass
http.server.ThreadingHTTPServer(("127.0.0.1",18099), H).serve_forever()
