"""Package the English first-use kit from the current Unity build."""
import hashlib
from pathlib import Path
import re
import sys
import zipfile


def package(directory):
    guides = Path(__file__).resolve().parent
    project = guides.parents[1]
    settings = (project / "ProjectSettings/ProjectSettings.asset").read_text(encoding="utf-8")
    version = re.search(r"^  bundleVersion: (\S+)$", settings, re.M).group(1)
    apk = project / "Builds/GhostLab.apk"
    name = f"GhostLab-{version}.apk"
    digest = hashlib.sha256(apk.read_bytes()).hexdigest()
    directory.mkdir(parents=True, exist_ok=True)
    destination = directory / f"GhostLab-Quest3-FirstUse-{version}.zip"
    pending = destination.with_suffix(".pending.zip")
    files = ("START-EN.txt", "PARTICIPANT-EN.txt", "OBSERVER-EN.txt", "JUDGE-EN.txt", "Quest-FirstUse.ps1")
    with zipfile.ZipFile(pending, "w", zipfile.ZIP_DEFLATED, compresslevel=5) as archive:
        for item in files:
            text = (guides / item).read_text(encoding="utf-8-sig")
            archive.writestr(item, text.replace("\n", "\r\n").encode("utf-8-sig"))
        archive.writestr("APK.sha256", f"{digest}  {name}\n")
        archive.write(apk, name)
    with zipfile.ZipFile(pending) as archive:
        if archive.testzip() or hashlib.sha256(archive.read(name)).hexdigest() != digest:
            raise ValueError("Packaged APK failed verification")
    pending.replace(destination)
    print(destination, digest)


if __name__ == "__main__":
    package(Path(sys.argv[1]) if len(sys.argv) > 1 else Path.cwd())
