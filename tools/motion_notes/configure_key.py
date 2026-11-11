"""Set the GX10 account's Meta Model API key without shell history or terminal echo."""
import getpass
import os
from pathlib import Path
import tempfile

def main():
    key=getpass.getpass('Meta Model API key (hidden): ').strip()
    if not key or len(key)>4096 or any(c.isspace() or not c.isascii() for c in key):
        raise SystemExit('Enter one nonempty API key.')
    directory=Path.home()/'.config/ghostlab'
    directory.mkdir(mode=0o700,parents=True,exist_ok=True)
    fd,name=tempfile.mkstemp(dir=directory,prefix='.model-key-')
    try:
        with os.fdopen(fd,'w') as stream:
            stream.write(key+'\n');stream.flush();os.fsync(stream.fileno())
        os.replace(name,directory/'model-api.key')
    finally:
        if os.path.exists(name):os.unlink(name)
    print('Meta Model API key configured on GX10.')

if __name__=='__main__':main()
