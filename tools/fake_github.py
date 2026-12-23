#!/usr/bin/env python3
"""Runs netkan on a .netkan against release zips on this disk, as if they were a GitHub release.

    fake_github.py --owner-type User|Organization --tag v0.1.0 --netkan-bin <netkan> <spec.netkan> <out dir> <zip>...

netkan always asks https://api.github.com, so this is an HTTPS proxy on localhost that answers for GitHub itself
(HTTPS_PROXY and SSL_CERT_FILE, for the netkan process only). Nothing reaches the internet. Needs openssl.
An Organization has no public members, like most: netkan then finds no author, and the spec has to name one.
"""
import argparse, json, os, re, ssl, subprocess, sys, tempfile, threading
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import urlsplit

ap = argparse.ArgumentParser()
ap.add_argument('--owner-type', choices=['User', 'Organization'], required=True)
ap.add_argument('--tag', required=True)
ap.add_argument('--netkan-bin', required=True)
ap.add_argument('spec')
ap.add_argument('out')
ap.add_argument('zips', nargs='+')
a = ap.parse_args()

owner, repo = re.search(r"#/ckan/github/([^/'\s]+)/([^/'\s]+)", open(a.spec, encoding='utf-8').read()).groups()
zips = {os.path.basename(z): os.path.abspath(z) for z in a.zips}
DAY = '2026-01-01T00:00:00Z'


def api(path, page):
    if path == f'/repos/{owner}/{repo}':
        return {'name': repo, 'full_name': f'{owner}/{repo}', 'description': None, 'html_url': f'https://github.com/{owner}/{repo}',
                'owner': {'login': owner, 'type': a.owner_type}, 'license': None, 'has_issues': True, 'has_wiki': False,
                'has_discussions': False, 'archived': False, 'default_branch': 'main'}
    if path == f'/repos/{owner}/{repo}/releases':
        if page != 1:
            return []
        # github-actions[bot] makes the release, so its author is a bot too.
        return [{'tag_name': a.tag, 'name': a.tag, 'prerelease': False, 'draft': False, 'published_at': DAY,
                 'author': {'login': 'github-actions[bot]', 'type': 'Bot'},
                 'assets': [{'name': n, 'updated_at': DAY, 'browser_download_url':
                             f'https://github.com/{owner}/{repo}/releases/download/{a.tag}/{n}'} for n in sorted(zips)]}]
    if path == f'/orgs/{owner}/public_members':
        return []
    return None


class Handler(BaseHTTPRequestHandler):
    def do_CONNECT(self):
        self.send_response(200)
        self.end_headers()
        self.connection = tls.wrap_socket(self.connection, server_side=True)
        self.rfile, self.wfile = self.connection.makefile('rb'), self.connection.makefile('wb', 0)
        self.close_connection = False

    def do_GET(self):
        u = urlsplit(self.path)
        page = re.search(r'\bpage=(\d+)$', u.query)
        body, kind = None, 'application/json'
        if self.headers.get('Host', '').startswith('api.github.com'):
            found = api(u.path, int(page.group(1)) if page else 1)
            body = None if found is None else json.dumps(found).encode()
        elif '/releases/download/' in u.path and os.path.basename(u.path) in zips:
            with open(zips[os.path.basename(u.path)], 'rb') as f:
                body, kind = f.read(), 'application/zip'
        self.send_response(404 if body is None else 200)
        self.send_header('Content-Type', kind)
        self.send_header('Content-Length', str(len(body or b'')))
        self.end_headers()
        if self.command != 'HEAD':
            self.wfile.write(body or b'')

    do_HEAD = do_GET

    def log_message(self, fmt, *args):
        print('  github:', fmt % args, file=sys.stderr)


with tempfile.TemporaryDirectory() as tmp:
    crt, key = os.path.join(tmp, 'crt.pem'), os.path.join(tmp, 'key.pem')
    subprocess.run(['openssl', 'req', '-x509', '-newkey', 'rsa:2048', '-nodes', '-days', '2', '-subj', '/CN=fake github',
                    '-addext', 'subjectAltName=DNS:api.github.com,DNS:github.com', '-keyout', key, '-out', crt],
                   check=True, stderr=subprocess.DEVNULL)
    tls = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
    tls.load_cert_chain(crt, key)
    server = ThreadingHTTPServer(('127.0.0.1', 0), Handler)
    server.daemon_threads = True
    threading.Thread(target=server.serve_forever, daemon=True).start()
    os.makedirs(a.out, exist_ok=True)
    env = {k: v for k, v in os.environ.items() if k.lower() not in ('no_proxy', 'http_proxy', 'https_proxy', 'all_proxy')}
    env.update(HTTPS_PROXY=f'http://127.0.0.1:{server.server_port}', SSL_CERT_FILE=crt, HOME=tmp, XDG_DATA_HOME=tmp)
    sys.exit(subprocess.run([os.path.abspath(a.netkan_bin), '--game', 'WobblyLife', '--cachedir', tmp, '--outputdir', a.out, a.spec],
                            env=env).returncode)
