#!/usr/bin/env python3
"""Add verified Godot/.NET notices beside the ORBITAL Windows executable in a new ZIP."""

import argparse
import hashlib
import io
import json
from pathlib import Path, PureWindowsPath
import shutil
import stat
import tempfile
from urllib.request import urlopen
import zipfile


GODOT = "4.7.2"
DOTNET = "11.0.0"
TFM = "net11.0"
RUNTIME_PACKAGE = f"Microsoft.NETCore.App.Runtime.win-x64/{DOTNET}"
RUNTIME_NUPKG = (
    "https://api.nuget.org/v3-flatcontainer/microsoft.netcore.app.runtime.win-x64/"
    f"{DOTNET}/microsoft.netcore.app.runtime.win-x64.{DOTNET}.nupkg"
)
RUNTIME_SHA = "1acb5da59cd994d3d50c9c52a9701bc8342948a1d8e4165f49bedf267c286b36"
GODOT_SOURCE = f"https://raw.githubusercontent.com/godotengine/godot/{GODOT}-stable/"
GODOT_FILES = {
    "LICENSE.txt": "b0435e3b3e4e55238f05f4b306f30524a1b2e20147810d436eaa554fa6855c80",
    "COPYRIGHT.txt": "cb1980c88089573bcacd7221d777c689bb8bbd778799f24c27fca0fe5f774d6d",
    "AUTHORS.md": "6ca51d335b9de108ea53c5621e820c187d98c6faf92e14c8413ddb946b5e56cf",
}
RUNTIME_FILES = {
    "LICENSE.TXT": "d7a68596ab69b06f51ca278a6545148e4269a9381c26d597c13df5d88e08cf5b",
    "THIRD-PARTY-NOTICES.TXT": "e3a241a6cf35167d82bf7e081de9641c59d10d2dbd8824409817bed31980d407",
}
INDEX = "THIRD-PARTY-NOTICES.txt"
DATA = "data_Ors.Game_windows_x86_64"


def require(condition, message):
    if not condition:
        raise ValueError(message)


def verify_bytes(data, expected, label):
    require(hashlib.sha256(data).hexdigest() == expected, f"SHA-256 mismatch: {label}")
    return data


def download(url, expected, limit):
    with urlopen(url, timeout=60) as response:
        payload = response.read(limit + 1)
    require(len(payload) <= limit, f"Source exceeds download limit: {url}")
    return verify_bytes(payload, expected, url)


def verified_notices():
    notices = {
        f"licenses/godot-{GODOT}/{name}": download(GODOT_SOURCE + name, digest, 2 * 1024**2)
        for name, digest in GODOT_FILES.items()
    }
    package = download(RUNTIME_NUPKG, RUNTIME_SHA, 128 * 1024**2)
    with zipfile.ZipFile(io.BytesIO(package)) as runtime:
        for name, digest in RUNTIME_FILES.items():
            notices[f"licenses/dotnet-{DOTNET}/{name}"] = verify_bytes(
                runtime.read(name), digest, name
            )
    notices[INDEX] = (
        "ORBITAL Windows x86_64 | Third-party notices\n\n"
        f"Godot Engine and GodotSharp {GODOT}: licenses/godot-{GODOT}/\n"
        "  LICENSE.txt, COPYRIGHT.txt and AUTHORS.md from the matching Godot tag.\n"
        f"Microsoft .NET Windows x64 runtime {DOTNET}: licenses/dotnet-{DOTNET}/\n"
        "  LICENSE.TXT and THIRD-PARTY-NOTICES.TXT from the matching runtime package.\n\n"
        "Scope: these notices cover the identified engine, binding and runtime.\n"
        "The PCK contents and project assets are not audited by this notice step.\n"
    ).encode("utf-8")
    return notices


def index_zip(archive):
    result = {}
    seen = {}
    directories = set()
    for entry in archive.infolist():
        name = entry.filename.removesuffix("/") if entry.is_dir() else entry.filename
        parts = name.split("/")
        require(
            entry.orig_filename == entry.filename
            and all(part not in ("", ".", "..") for part in parts)
            and all(not any(ord(c) < 32 or c in '\\:<>|"*?' for c in part) for part in parts)
            and all(part == part.rstrip(". ") and not PureWindowsPath(part).is_reserved() for part in parts),
            f"Unsafe Windows ZIP path: {entry.filename!r}",
        )
        mode = stat.S_IFMT(entry.external_attr >> 16)
        require(
            mode in (0, stat.S_IFDIR if entry.is_dir() else stat.S_IFREG),
            f"Unexpected ZIP entry type: {entry.filename!r}",
        )
        for n in range(1, len(parts) + 1):
            prefix = "/".join(parts[:n])
            previous = seen.setdefault(prefix.casefold(), prefix)
            require(previous == prefix, f"Case-conflicting path: {prefix!r}")
            if n < len(parts) or entry.is_dir():
                directories.add(prefix)
        if not entry.is_dir():
            require(name not in result, f"Duplicate ZIP entry: {name!r}")
            result[name] = entry
    require(not (directories & result.keys()), "ZIP contains a file/directory collision")
    return result


def zip_manifest(archive, entries):
    result = {}
    for name in sorted(entries):
        with archive.open(entries[name]) as stream:
            digest = hashlib.file_digest(stream, "sha256").hexdigest()
        result[name] = {"size": entries[name].file_size, "sha256": digest}
    return result


def confirm_versions(archive, entries):
    roots = [name for name in entries if "/" not in name]
    exe = [name for name in roots if name.endswith(".exe")]
    require(len(exe) == 1 and exe[0][:-4] + ".pck" in roots, "Expected matching root EXE and PCK")
    runtime = json.loads(archive.read(f"{DATA}/Ors.Game.runtimeconfig.json"))["runtimeOptions"]
    require(runtime.get("tfm") == TFM, f"Expected {TFM} runtime")
    require(
        runtime.get("includedFrameworks") == [{"name": "Microsoft.NETCore.App", "version": DOTNET}],
        "Bundled .NET version drift; review and re-pin notices before packaging",
    )
    deps = json.loads(archive.read(f"{DATA}/Ors.Game.deps.json"))
    target = deps["runtimeTarget"]["name"]
    require(target.endswith("/win-x64"), "Expected Windows x64 dependency target")
    require(
        set(deps["targets"][target]) == {
            "Ors.Game/1.0.0", "Ors.Core/1.0.0",
            f"runtimepack.{RUNTIME_PACKAGE}", f"GodotSharp/{GODOT}",
        },
        "Shipped dependency set drift; review and re-pin notices before packaging",
    )
    require(f"{DATA}/GodotSharp.dll" in entries, "Bundled GodotSharp.dll not found")


def transform(stream, staged, expected_zip_sha=None):
    source_sha = hashlib.file_digest(stream, "sha256").hexdigest()
    if expected_zip_sha is not None:
        require(source_sha == expected_zip_sha.lower(), "Original ZIP SHA-256 mismatch")
    stream.seek(0)
    with zipfile.ZipFile(stream) as archive:
        entries = index_zip(archive)
        confirm_versions(archive, entries)
        original = zip_manifest(archive, entries)
        notices = verified_notices()
        originals_by_case = {name.casefold() for name in entries}
        require(
            not originals_by_case.intersection(name.casefold() for name in notices),
            "Notice collision; start with an unstaged export",
        )
        with zipfile.ZipFile(staged, "w", zipfile.ZIP_DEFLATED) as out:
            for name, entry in sorted(entries.items()):
                with archive.open(entry) as inp, out.open(name, "w") as dest:
                    shutil.copyfileobj(inp, dest)
            for name, payload in sorted(notices.items()):
                info = zipfile.ZipInfo(name)
                out.writestr(info, payload, compress_type=zipfile.ZIP_DEFLATED)
    with zipfile.ZipFile(staged) as check:
        final = zip_manifest(check, index_zip(check))
    expected = original | {
        name: {"size": len(payload), "sha256": hashlib.sha256(payload).hexdigest()}
        for name, payload in notices.items()
    }
    require(final == expected, "Final ZIP manifest differs; do not use staged ZIP")
    staged.seek(0)
    final_sha = hashlib.file_digest(staged, "sha256").hexdigest()
    return {
        "scope": "Godot / GodotSharp and bundled .NET; PCK contents not audited",
        "original": {"zip_sha256": source_sha, "files": original},
        "final": {"zip_sha256": final_sha, "files": final},
    }


def stage(source, output, evidence, expected_zip_sha=None):
    require(source.resolve() not in (output.resolve(), evidence.resolve()), "Do not replace the input ZIP")
    require(output.resolve() != evidence.resolve(), "Use separate ZIP and manifest output paths")
    require(not output.exists() and not evidence.exists(), "Outputs must not already exist")
    with source.open("rb") as stream, tempfile.TemporaryFile(dir=output.parent) as staged:
        report = transform(stream, staged, expected_zip_sha)
        with evidence.open("x", encoding="utf-8") as record:
            json.dump(report, record, indent=2, sort_keys=True)
            record.write("\n")
        staged.seek(0)
        with output.open("xb") as dest:
            shutil.copyfileobj(staged, dest)
    before, after = (len(report[key]["files"]) for key in ("original", "final"))
    print(f"Verified {before} unchanged files + {after - before} notice files.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("original_zip", type=Path)
    parser.add_argument("output_zip", type=Path)
    parser.add_argument("manifest_json", type=Path)
    parser.add_argument("--expected-original-sha256")
    args = parser.parse_args()
    stage(args.original_zip, args.output_zip, args.manifest_json, args.expected_original_sha256)


if __name__ == "__main__":
    main()
