"""Install the verified Greymarsh payload with backups, or restore the original."""
import argparse
import os
import shutil
import subprocess
from pathlib import Path, PurePosixPath
from tempfile import NamedTemporaryFile

from build_patch import PROJECT, json_file, sha


def game_running():
    listing = subprocess.run(
        ["tasklist", "/FI", "IMAGENAME eq Greymarsh.exe", "/FO", "CSV", "/NH"],
        check=True, capture_output=True, text=True, errors="replace",
    )
    return '"greymarsh.exe"' in listing.stdout.lower()


def replace_file(source, target):
    with NamedTemporaryFile(prefix=".greymarsh-", suffix=".tmp", dir=target.parent, delete=False) as handle:
        stage = Path(handle.name)
    try:
        shutil.copyfile(source, stage)
        os.replace(stage, target)
    finally:
        stage.unlink(missing_ok=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--payload", type=Path, required=True)
    parser.add_argument("--restore", action="store_true")
    args = parser.parse_args()
    game = (PROJECT / "Game").resolve(strict=True)
    payload = args.payload.resolve(strict=True)
    manifest = json_file(payload / "manifest.json")
    backup = PROJECT / "Work/original-build-22208557"
    allowlist = {
        "Greymarsh_Data/level1", "Greymarsh_Data/sharedassets1.assets",
        "Greymarsh_Data/Managed/Assembly-CSharp.dll",
        "Greymarsh_Data/Managed/GreymarshChinese.dll", "Greymarsh_Data/GreymarshChinese.ttf",
    }
    rows = manifest["files"]
    if len(rows) != len(allowlist) or {row["path"] for row in rows} != allowlist:
        raise ValueError("Unexpected install payload")
    if game_running():
        raise RuntimeError("Exit Greymarsh before installing or restoring files.")
    pending = []
    for row in rows:
        relative = PurePosixPath(row["path"])
        target = game / relative
        if not target.resolve().is_relative_to(game):
            raise ValueError(f"Target escapes game directory: {relative}")
        new = payload / relative
        original = row.get("original_sha256")
        current = sha(target) if target.is_file() else None
        if sha(new) != row["sha256"] or current not in {original, row["sha256"]}:
            raise ValueError(f"Unrecognized file or modified payload: {relative}")
        saved = backup / relative
        if original is not None:
            if not saved.exists() and current == original and not args.restore:
                saved.parent.mkdir(parents=True, exist_ok=True)
                replace_file(target, saved)
            if (current != original or saved.exists()) and sha(saved) != original:
                raise ValueError(f"Original backup missing or changed: {relative}")
        desired = original if args.restore else row["sha256"]
        if current != desired:
            pending.append((target, saved if args.restore else new, current, desired, saved, new, original))
    applied = []
    try:
        if game_running():
            raise RuntimeError("Exit Greymarsh before installing or restoring files.")
        for target, source, current, desired, saved, new, original in pending:
            if desired is None:
                target.unlink()
            else:
                replace_file(source, target)
            applied.append((target, current, saved if current == original else new))
            if (sha(target) if target.is_file() else None) != desired:
                raise ValueError(f"Deployment verification failed: {target}")
    except BaseException:
        for target, previous, source in reversed(applied):
            if previous is None:
                target.unlink(missing_ok=True)
            else:
                replace_file(source, target)
        raise
    print(f"{'Restored' if args.restore else 'Installed'} {len(pending)} files. Verified {len(rows)} targets.")


if __name__ == "__main__":
    main()
