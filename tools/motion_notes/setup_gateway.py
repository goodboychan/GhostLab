"""Install the user service on GX10, or provision one headset over trusted SSH."""
import argparse
import hashlib
import ipaddress
import json
import os
from pathlib import Path
import secrets
import ssl
import subprocess
import tempfile

CONFIG=Path.home()/'.config/ghostlab'

def private_file(path,text):
    fd,temp=tempfile.mkstemp(dir=path.parent)
    try:
        with os.fdopen(fd,'w') as f:f.write(text);f.flush();os.fsync(f.fileno())
        os.replace(temp,path)
    finally:
        if os.path.exists(temp):os.unlink(temp)

def install(args):
    host=str(ipaddress.IPv4Address(args.host))
    cert=CONFIG/'motion-gateway.crt';key=CONFIG/'motion-gateway.key'
    if not cert.exists() or not key.exists():
        with tempfile.TemporaryDirectory(dir=CONFIG) as temp:
            pem=Path(temp)/'cert';secret=Path(temp)/'key'
            subprocess.run(['openssl','req','-x509','-newkey','rsa:2048','-nodes','-sha256','-days','825','-subj','/CN=GhostLab Motion Notes',
                '-addext','subjectAltName=IP:'+host,'-keyout',str(secret),'-out',str(pem)],check=True,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
            secret.replace(key);pem.replace(cert)
    script=Path(__file__).resolve().with_name('gateway.py')
    unit=Path.home()/'.config/systemd/user/ghostlab-motion-notes.service';unit.parent.mkdir(parents=True,exist_ok=True)
    if not args.key_name.isidentifier():raise ValueError('Invalid key variable name')
    keypath=Path(args.key_file).expanduser().resolve() if args.key_file else CONFIG/'model-api.key'
    for value in (str(script),str(keypath)):
        if any(c in value for c in '\n\r"%'):raise ValueError('Unsupported service path')
    env=f'Environment="GHOSTLAB_KEY_NAME={args.key_name}"\n' if args.key_file else ''
    private_file(unit,'[Unit]\nDescription=GhostLab saved motion notes\nAfter=network-online.target\n\n[Service]\n'
        +f'ExecStart=/usr/bin/python3 "{script}"\nEnvironment=GHOSTLAB_BIND={host}\nEnvironment="GHOSTLAB_KEY_FILE={keypath}"\n'+env+
        'Restart=on-failure\nRestartSec=5\nUMask=0077\nNoNewPrivileges=yes\n\n[Install]\nWantedBy=default.target\n')
    for cmd in (['daemon-reload'],['enable','--now',unit.name],['restart',unit.name],['is-active',unit.name]):
        subprocess.run(['systemctl','--user',*cmd],check=True)

def pairing(args):
    host=str(ipaddress.IPv4Address(args.host))
    devices=CONFIG/'motion-devices';clients=CONFIG/'motion-clients'
    for d in (devices,clients):d.mkdir(mode=0o700,exist_ok=True)
    device=devices/hashlib.sha256(args.device.encode()).hexdigest()
    if not device.is_file():private_file(device,secrets.token_urlsafe(32))
    token=device.read_text().strip()
    private_file(clients/hashlib.sha256(token.encode()).hexdigest(),'paired\n')
    der=ssl.PEM_cert_to_DER_cert((CONFIG/'motion-gateway.crt').read_text())
    # Stdout is consumed by pair_quest.py and never logged or stored by the PC.
    print(json.dumps({'version':1,'host':host,'port':48712,'certificateSha256':hashlib.sha256(der).hexdigest(),'token':token}))

if __name__=='__main__':
    os.umask(0o077);CONFIG.mkdir(mode=0o700,parents=True,exist_ok=True)
    parser=argparse.ArgumentParser();parser.add_argument('action',choices=['install','pair']);parser.add_argument('--host',required=True)
    parser.add_argument('--device');parser.add_argument('--key-file');parser.add_argument('--key-name',default='META_API_KEY')
    a=parser.parse_args()
    if a.action=='pair' and not a.device:parser.error('--device is required for pairing')
    (install if a.action=='install' else pairing)(a)
