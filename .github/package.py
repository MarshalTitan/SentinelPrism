"""Run from the project root. Publish only the exact ZIP produced by the validated job."""
import base64
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile
import shutil
import sys
import time
from urllib.request import urlopen
import xml.etree.ElementTree as ET
import zipfile

name = "SentinelPrism"
repo = f"MarshalTitan/{name}"
props = ET.parse(name + ".csproj").getroot()
version = props.findtext("PropertyGroup/Version")
if not re.fullmatch(r"\d+\.\d+\.\d+\.\d+", version):
    raise ValueError("Invalid four-part version")
tag = "v" + version
installer = Path("bin/Release") / name / "latest.zip"
pins = json.loads(Path("sentinelcore-packages.json").read_text())


def fetch(url):
    for attempt in range(6):
        try:
            with urlopen(url, timeout=60) as response:
                return response.read()
        except OSError:
            if attempt == 5:
                raise
            time.sleep(5)


def packages(prepare):
    folder = Path(".packages")
    folder.mkdir(exist_ok=True)
    libraries = {}
    for p in pins["packages"]:
        path = folder / p["file"]
        if prepare:
            path.write_bytes(fetch(p["url"]))
        if hashlib.sha256(path.read_bytes()).hexdigest() != p["sha256"]:
            raise ValueError("Core package digest mismatch")
        with zipfile.ZipFile(path) as z:
            entry, = [i for i in z.namelist() if i.startswith("lib/") and i.endswith("/" + p["assembly"])]
            libraries[p["assembly"]] = z.read(entry)
    if set(libraries) != {"SentinelCore.dll", "SentinelCore.UI.dll"}:
        raise ValueError("Unexpected Core libraries")
    return libraries


def stamp():
    commit = subprocess.check_output(["git","rev-parse","HEAD"], text=True).strip()
    if not re.fullmatch(r"[a-f0-9]{40}",commit) or commit != os.environ.get("GITHUB_SHA",commit):
        raise ValueError("Build commit mismatch")
    with zipfile.ZipFile(installer) as z:
        entries = [(i.filename.replace(chr(92),"/"), z.read(i)) for i in z.infolist() if i.filename != "SOURCE_COMMIT.txt"]
    entries.append(("SOURCE_COMMIT.txt", (commit+"\n").encode()))
    with zipfile.ZipFile(installer, "w") as z:
        for key, body in sorted(entries):
            if key == name + ".json":
                info = json.loads(body)
                for field in ("Name", "Author", "RepoUrl", "SupportsProfiles"):
                    value = props.findtext("PropertyGroup/" + field)
                    if field == "SupportsProfiles":
                        value = value == "true"
                    if info.get(field) is None:
                        print("Including explicit project setting", field)
                        info[field] = value
                    elif info[field] != value:
                        raise ValueError(f"Unexpected {field}: {info[field]!r}")
                body = (json.dumps(info, sort_keys=True, indent=2) + "\n").encode()
            entry=zipfile.ZipInfo(key, (2000,1,1,0,0,0))
            entry.create_system=0
            z.writestr(entry,body,compress_type=zipfile.ZIP_DEFLATED,compresslevel=9)


def validate(libraries):
    with zipfile.ZipFile(installer) as z:
        files = set(libraries) | {name + ext for ext in (".json", ".dll", ".deps.json")} | {"assets/icon.png", "SOURCE_COMMIT.txt"}
        paths = {key.replace(chr(92), "/"): key for key in z.namelist()}
        if len(paths) != len(z.namelist()) or files != set(paths) or z.testzip() is not None:
            raise ValueError(z.namelist())
        if z.read("SOURCE_COMMIT.txt").decode().strip() != subprocess.check_output(["git","rev-parse","HEAD"], text=True).strip():
            raise ValueError("Invalid installer source")
        for dll, expected in libraries.items():
            if z.read(dll) != expected:
                raise ValueError("Embedded " + dll + " differs from public package")
        if not z.read(name + ".dll").startswith(b"MZ") or z.read(paths["assets/icon.png"]) != Path("assets/icon.png").read_bytes():
            raise ValueError("Invalid plugin or icon")
        info = json.loads(z.read(name + ".json"))
        if (info["AssemblyVersion"], info["DalamudApiLevel"], info["InternalName"]) != (version, 15, name):
            raise ValueError("Wrong release identity")
        if (info.get("Name"),info.get("Author"),info.get("RepoUrl"),info.get("SupportsProfiles")) != ("Sentinel Prism","MTitan",f"https://github.com/{repo}", True):
            raise ValueError("Missing profile support or wrong manifest metadata")
        if info.get("IconUrl") != f"https://raw.githubusercontent.com/{repo}/main/assets/icon.png":
            raise ValueError("Wrong public icon URL")
        if hashlib.sha256(z.read(paths["assets/icon.png"])).hexdigest() != "aac643ff3b0839951c4b198ede16f30a70decd2497f4a0a4bf2897b8da4c03d4":
            raise ValueError("Unapproved installer artwork")
        print(name, version, hashlib.sha256(installer.read_bytes()).hexdigest())
        return info


def install_smoke():
    # Simulated flat plugin extraction, update and removal, independent of Dalamud.
    with tempfile.TemporaryDirectory() as tmp:
        root = Path(tmp)
        config = root / "pluginConfigs" / (name + ".json")
        config.parent.mkdir()
        fixture = b'{"Enabled":false,"EnabledGroups":[]}'
        config.write_bytes(fixture)
        install = root / "installedPlugins" / name / version
        for repeat in range(2):
            with zipfile.ZipFile(installer) as z:
                z.extractall(install)
                for key in z.namelist():
                    if (install / key).read_bytes() != z.read(key):
                        raise ValueError("Install extraction mismatch")
            if config.read_bytes() != fixture:
                raise ValueError("Install changed configuration")
        shutil.rmtree(install)
        if not config.is_file() or config.read_bytes() != fixture or install.exists():
            raise ValueError("Unexpected simulated removal")
        print("PASS clean extraction, repeated extraction and removal fixture")


def publish(info):
    if os.environ["GITHUB_REPOSITORY"] != repo or os.environ["GITHUB_REF"] != "refs/heads/main":
        raise ValueError("Distribution is restricted to the owning repository")
    if subprocess.check_output(["gh","api",f"repos/{repo}/git/ref/heads/main","--jq",".object.sha"],text=True).strip() != os.environ["GITHUB_SHA"]:
        raise ValueError("A newer build superseded this revision")
    path = Path(os.environ["RUNNER_TEMP"]) / (name + ".zip")
    path.write_bytes(installer.read_bytes())
    # No edit or clobber path. A version collision fails closed.
    subprocess.run(["gh", "release", "create", tag, str(path), "--repo", repo,
                    "--target", os.environ["GITHUB_SHA"], "--title", info["Name"] + " " + version,
                    "--notes", info["Description"]], check=True)
    url = f"https://github.com/{repo}/releases/download/{tag}/{name}.zip"
    if fetch(url) != installer.read_bytes():
        raise ValueError("Public asset changed")
    manifest = Path("repo.json")
    remote = None
    if manifest.exists():
        remote = json.loads(subprocess.check_output(["gh","api",f"repos/{repo}/contents/repo.json"]))
        if json.loads(base64.b64decode(remote["content"])) != json.loads(manifest.read_bytes()):
            raise ValueError("Parallel manifest edit")
    info.update(TestingAssemblyVersion=version, TestingDalamudApiLevel=15, SupportsProfiles=True,
                DownloadLinkInstall=url, DownloadLinkUpdate=url, DownloadLinkTesting=url,
                IsHide=False, IsTestingExclusive=False, LastUpdate=int(time.time()))
    manifest.write_bytes((json.dumps([info], indent=2) + "\n").encode())
    data = dict(message=f"Bootstrap validated {name} {version} [skip ci]", branch="main",
                content=base64.b64encode(manifest.read_bytes()).decode())
    if remote: data["sha"] = remote["sha"]
    subprocess.run(["gh", "api", "--method", "PUT", f"repos/{repo}/contents/repo.json", "--input", "-"],
                   input=json.dumps(data).encode(), check=True)


if __name__ == "__main__":
    mode, = sys.argv[1:]
    libs = packages(mode in ("prepare", "publish"))
    if mode == "check":
        stamp()
        validate(libs)
        install_smoke()
        if "GITHUB_OUTPUT" in os.environ:
            with open(os.environ["GITHUB_OUTPUT"], "a") as output:
                print("version=" + version, file=output)
    elif mode == "publish":
        publish(validate(libs))
    elif mode != "prepare":
        raise ValueError(mode)
