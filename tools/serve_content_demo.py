"""仅绑定本机的资源演示服务器，不上传内容。Ctrl+C 停止。
python tools/serve_content_demo.py --version v1
更新版本：修改 work/active-version.txt 为 v2（必须先构建V2）。
"""
from http.server import ThreadingHTTPServer, BaseHTTPRequestHandler
from pathlib import Path
from urllib.parse import unquote, urlsplit
import argparse, json, time

parser = argparse.ArgumentParser()
parser.add_argument('--work', default='E:/UnityProjects/PlayerAnimationWork/ContentDelivery')
parser.add_argument('--version', choices=['v1', 'v2', 'offline', 'corrupt'], default='v1')
parser.add_argument('--port', type=int, default=18765)
args = parser.parse_args()
work = Path(args.work).resolve()
work.mkdir(parents=True, exist_ok=True)
(work / 'active-version.txt').write_text(args.version, encoding='utf-8')

class Handler(BaseHTTPRequestHandler):
    def do_GET(self):
        version = (work / 'active-version.txt').read_text(encoding='utf-8-sig').strip()
        raw = unquote(urlsplit(self.path).path).lstrip('/')
        root = (work / ('v2' if version == 'corrupt' else version)).resolve()
        target = (root / raw).resolve()
        if not target.is_relative_to(root) or version == 'offline' or not target.is_file():
            self.send_error(503 if version == 'offline' else 404)
            return
        payload = target.read_bytes()
        if version == 'corrupt' and target.suffix == '.bundle':
            payload = b'intentionally invalid bundle for local verification'
        self.send_response(200)
        self.send_header('Content-Type', 'application/json' if target.suffix == '.json' else 'application/octet-stream')
        self.send_header('Content-Length', str(len(payload)))
        self.send_header('Cache-Control', 'no-cache')
        self.end_headers()
        self.wfile.write(payload)
        with (work / 'requests.jsonl').open('a', encoding='utf-8') as log:
            log.write(json.dumps({'time':time.time(), 'version':version, 'path':raw, 'bytes':len(payload)})+'\n')

print(f'Local content server: http://127.0.0.1:{args.port}, version={args.version}', flush=True)
ThreadingHTTPServer(('127.0.0.1', args.port), Handler).serve_forever()
