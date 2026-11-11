"""Pair an installed Quest with the local notes gateway. No provider key enters the APK."""
import argparse
import json
import subprocess
import sys

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--adb',default='adb');parser.add_argument('--serial',required=True)
    parser.add_argument('--ssh',default='gx10');parser.add_argument('--host',default='192.168.50.27');parser.add_argument('--wsl',action='store_true')
    a=parser.parse_args()
    import re
    if not re.fullmatch(r'[A-Za-z0-9_.:-]+',a.serial) or not re.fullmatch(r'[a-zA-Z0-9@.:-]+',a.ssh):parser.error('Invalid device or SSH alias')
    import ipaddress
    host=str(ipaddress.IPv4Address(a.host))
    adb=[a.adb,'-s',a.serial]
    subprocess.run(adb+['get-state'],check=True,stdout=subprocess.DEVNULL)
    ssh=(['wsl','--'] if a.wsl else [])+['ssh','-o','BatchMode=yes',a.ssh]
    result=subprocess.run(ssh+['python3','workspace/ghostlab-so101/motion-notes/setup_gateway.py','pair','--host',host,'--device',a.serial],
        check=True,capture_output=True,timeout=20)
    config=json.loads(result.stdout.decode('utf-8'));assert config['host']==host and len(config['certificateSha256'])==64 and len(config['token'])>=32
    directory='/sdcard/Android/data/com.ghostlab.workbench/files/GhostLab';dest=directory+'/motion-notes-device.json'
    cmd=f'umask 077 && mkdir -p {directory} && cat > {dest}.tmp && mv {dest}.tmp {dest}'
    subprocess.run(adb+['shell','-T',cmd],input=json.dumps(config).encode(),capture_output=True,timeout=20,check=True)
    print('Paired headset with GhostLab motion notes on '+host)
if __name__=='__main__':main()
