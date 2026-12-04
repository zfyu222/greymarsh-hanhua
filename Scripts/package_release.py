"""Stage and verify Greymarsh's Windows delta installer."""
import argparse
import json
import shutil
import subprocess
import sys
import zipfile
from pathlib import Path, PurePosixPath
from tempfile import TemporaryDirectory
from types import SimpleNamespace

PROJECT = Path(__file__).resolve().parents[1]
WORKSPACE = PROJECT.parents[1]
TOOLS = WORKSPACE / ".agents/skills/game-release-patch/scripts"
DELTA_TOOLS = WORKSPACE / "Projects/ctrl-alt-ego"
DISPATCH = PROJECT / "Dispatch"
ORIGINAL = PROJECT / "Work/original-build-22208557"
GAME = PROJECT / "Game"
PLATFORM = "Steam Windows 版"
VERSION = "Build 22208557"
sys.path[:0] = [str(TOOLS), str(DELTA_TOOLS)]
from create_release_patch import check_custom_quality, make_guide, next_version, previous_changelog, sha256
from prepare_release_installer import installer_script


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def write_json(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def stage(root, manifest, payload):
    helper = root / "汉化工具"
    helper.mkdir(parents=True)
    delta_tool = helper / "asset_delta.ps1"
    shutil.copyfile(DELTA_TOOLS / "release_asset_delta.ps1", delta_tool)
    template = (TOOLS / "player_installer.ps1").read_text(encoding="utf-8-sig")
    (helper / "patch.ps1").write_text(installer_script(template), encoding="utf-8-sig")
    config = dict(exe="Greymarsh.exe", exe_sha256=sha256(GAME / "Greymarsh.exe"),
                  steam_app_id=2367690, strict_original_hashes=True,
                  originals=[], legacy=[])
    with TemporaryDirectory() as replay_dir:
        replay = Path(replay_dir)
        for index, item in enumerate(manifest["files"], 1):
            relative = item["path"]
            target = payload / relative
            stock_hash = item["original_sha256"]
            if sha256(target) != item["sha256"]:
                raise ValueError(f"Modified payload: {relative}")
            name = f"汉化文件/{index}.delta" if stock_hash else f"汉化文件/{relative}"
            destination = root / name
            destination.parent.mkdir(parents=True, exist_ok=True)
            row = dict(path=relative, archive_path=name, sha256=item["sha256"])
            if stock_hash:
                stock = ORIGINAL / relative
                if sha256(stock) != stock_hash:
                    raise ValueError(f"Modified original: {relative}")
                config["originals"].append(dict(path=relative, sha256=stock_hash))
                base = ["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass",
                        "-File", str(delta_tool)]
                subprocess.run([*base, "-Action", "create", "-Original", str(stock),
                                "-InputPath", str(target), "-OutputPath", str(destination)], check=True)
                rebuilt = replay / f"{index}.bin"
                subprocess.run([*base, "-Action", "apply", "-Original", str(stock),
                                "-InputPath", str(destination), "-OutputPath", str(rebuilt)], check=True)
                if sha256(rebuilt) != item["sha256"]:
                    raise ValueError(f"Delta roundtrip failed: {relative}")
                row["delta_sha256"] = sha256(destination)
            else:
                shutil.copyfile(target, destination)
            row["size"] = destination.stat().st_size
            manifest["staged_files"].append(row)
    write_json(helper / "config.json", config)
    shutil.copyfile(PROJECT / "Scripts/NotoSerifSC-OFL.txt", helper / "NotoSerifSC-OFL.txt")
    for action, label in (("install", "安装汉化"), ("uninstall", "卸载汉化")):
        (root / f"{label}.cmd").write_text(
            '@echo off\nchcp 65001 >nul\n'
            f'powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0汉化工具\\patch.ps1" -Action {action}\n'
            'set "patchExit=%errorlevel%"\npause\nexit /b %patchExit%\n',
            encoding="utf-8", newline="\r\n")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--release-date", required=True)
    parser.add_argument("--payload", type=Path, required=True)
    parser.add_argument("--changes")
    parser.add_argument("--dry-run", action="store_true")
    parser.add_argument("--stage", type=Path)
    parser.add_argument("--archive", action="store_true")
    args = parser.parse_args()
    if sum(bool(mode) for mode in (args.stage, args.archive, args.dry_run)) != 1:
        parser.error("Use --dry-run, --stage or --archive.")
    payload = args.payload.resolve()
    manifest = read_json(payload / "manifest.json")
    entries = [(payload / r["path"], PurePosixPath(r["path"])) for r in manifest["files"]]
    check_custom_quality(PROJECT, entries, VERSION, PLATFORM)
    version = next_version(DISPATCH, "Greymarsh")
    archive = DISPATCH / f"Greymarsh_子非鱼汉化{version}.zip"
    links = read_json(DISPATCH / "release_links.json")
    if not all(links.get(key) for key in ("download_url", "mirror_url", "share_name")):
        raise ValueError("Configure the release and mirror links before packaging.")
    if version != "1.0" and not args.changes:
        parser.error("Provide --changes for an updated release.")
    if args.dry_run:
        print(archive)
        for source, destination in entries:
            print(f"{destination}  {sha256(source)}")
        return
    root = DISPATCH / "Files" if args.archive else args.stage.resolve()
    manifest["staged_files"] = []
    stage(root, manifest, payload)
    auxiliary = [
        dict(path=p.relative_to(root).as_posix(), sha256=sha256(p), size=p.stat().st_size)
        for p in sorted(root.rglob("*")) if p.is_file()
        and p.relative_to(root).parts[0] != "汉化文件"
    ]
    write_json(root / "PATCH_MANIFEST.json",
               dict(archive=archive.name, created=args.release_date, install_mode="script",
                    files=manifest["staged_files"], auxiliary=auxiliary))
    guide = SimpleNamespace(
            title="[子非鱼Ai汉化]《灰沼》/《Greymarsh》",
            steam_url="https://store.steampowered.com/app/2367690/",
            introduction="《灰沼》是一款黑暗奇幻文字冒险 RPG。阅读剧情并作出选择，在灰沼城探索街巷、遗迹和竞技场，通过回合制战斗与物品管理推进分支故事。",
            install="解压到 Greymarsh.exe 所在目录，双击“安装汉化.cmd”。",
            upgrade="覆盖解压新版补丁后，双击“安装汉化.cmd”。",
            uninstall="双击“卸载汉化.cmd”。", game_version=VERSION, platform=PLATFORM,
            coverage="简体中文剧情、对话、选项、战斗提示、地图、设置和主菜单标题。",
            release_date=args.release_date, changes=args.changes or "首次发布",
            download_url=links["download_url"], mirror_url=links["mirror_url"],
            share_name=links["share_name"], feedback_url=links.get("feedback_url"),
            feedback_name=links.get("feedback_name"))
    (root / "补丁说明.txt").write_text(
        make_guide(guide, version, previous_changelog(DISPATCH, "Greymarsh", version)),
        encoding="utf-8-sig")
    checksums = {p.relative_to(root).as_posix(): sha256(p) for p in sorted(root.rglob("*")) if p.is_file()}
    (root / "SHA256SUMS.txt").write_text(
        "".join(f"{digest}  {name}\n" for name, digest in checksums.items()), encoding="utf-8")
    if args.archive:
        with zipfile.ZipFile(archive, "x", compression=zipfile.ZIP_DEFLATED) as output:
            for name in [*checksums, "SHA256SUMS.txt"]:
                output.write(root / name, name)
        with zipfile.ZipFile(archive) as output:
            if output.testzip() or set(output.namelist()) != {*checksums, "SHA256SUMS.txt"}:
                raise ValueError("ZIP verification failed.")
    print(archive if args.archive else root)


if __name__ == "__main__":
    main()
