"""Archive an already built Windows setup without building or publishing."""

import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
from tempfile import TemporaryDirectory
import xml.etree.ElementTree as ET


def file_hash(path):
    with path.open("rb") as file:
        return hashlib.file_digest(file, "sha256").hexdigest()


def windows_version(path):
    result = subprocess.run(
        [
            "powershell.exe", "-NoProfile", "-NonInteractive", "-Command",
            "$v = [Diagnostics.FileVersionInfo]::GetVersionInfo("
            "[Environment]::GetEnvironmentVariable('BIBLIOTECARIA_PACKAGE')); "
            "'{0}.{1}.{2}.{3}' -f $v.FileMajorPart,$v.FileMinorPart,$v.FileBuildPart,$v.FilePrivatePart",
        ],
        env={**os.environ, "BIBLIOTECARIA_PACKAGE": str(path)},
        capture_output=True, text=True, check=True,
    )
    return result.stdout.strip()


def prepare(root, version, setup, read_version=windows_version):
    if not re.fullmatch(r"(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)", version, re.ASCII):
        raise ValueError("Versione non valida.")
    source_version = ET.parse(root / "Directory.Build.props").findtext("./PropertyGroup/Version")
    if version != source_version:
        raise ValueError("La versione non coincide con Directory.Build.props.")
    setup = setup.resolve(strict=True)
    name = f"Bibliotecaria-Setup-{version}.exe"
    if setup.name != name or not setup.is_file():
        raise ValueError(f"È richiesto un file denominato {name}.")
    with setup.open("rb") as file:
        if file.read(2) != b"MZ":
            raise ValueError("Il file non è un eseguibile Windows.")
    if read_version(setup) != f"{version}.0":
        raise ValueError("I metadati dell'eseguibile non coincidono con la versione richiesta.")
    digest = file_hash(setup)
    size = setup.stat().st_size
    target = root / "dist" / "releases" / f"v{version}"
    metadata = {
        f"{name}.sha256": f"{digest}  {name}\n".encode("utf-8"),
        "release.json": (json.dumps({
            "version": version, "installer": name, "sha256": digest, "size_bytes": size,
            "source_commit": None,
        }, indent=2) + "\n").encode("utf-8"),
    }
    package = target / name
    if target.exists():
        if not package.is_file() or file_hash(package) != digest or any(
            not (target / filename).is_file() or (target / filename).read_bytes() != content
            for filename, content in metadata.items()
        ):
            raise ValueError(f"Archivio esistente incompleto o incompatibile: {target}")
        return target
    target.parent.mkdir(parents=True, exist_ok=True)
    with TemporaryDirectory(prefix=".prepare-", dir=target.parent) as temp:
        staging = Path(temp) / target.name
        staging.mkdir()
        shutil.copyfile(setup, staging / name)
        if file_hash(staging / name) != digest or (staging / name).stat().st_size != size:
            raise ValueError("Il setup è cambiato durante la copia.")
        for filename, content in metadata.items():
            (staging / filename).write_bytes(content)
        staging.rename(target)  # On Windows, rename refuses to replace an existing target.
    return target


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("version")
    parser.add_argument("setup", type=Path)
    args = parser.parse_args()
    try:
        print(prepare(Path(__file__).resolve().parents[1], args.version, args.setup))
    except (OSError, ValueError, ET.ParseError, subprocess.CalledProcessError) as error:
        parser.exit(1, f"Errore: {error}\n")


if __name__ == "__main__":
    main()
