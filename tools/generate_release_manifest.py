#!/usr/bin/env python3
"""
Automated Release Packager & version_manifest.json Generator for ShenbingLegend.
Used both locally and inside GitHub Actions (.github/workflows/build-windows.yml) to:
1. Stamp build_dir/update_config.json with the exact GitHub repo slug & release version.
2. Package:
   - ShenbingLegend_Windows_x64.zip (Full self-contained Windows x64 client)
   - ShenbingLegend_Patch_v<ver>.zip (Lightweight incremental patch: .pck + ShenbingLegend.dll + update_config.json)
   - Optional ShenbingLegend_CodeHotfix_v<ver>.zip (0.4 MB pure C# logic & SaveMigrator hotfix when --code-hotfix-only is set)
3. Verify ZIP CRCs in a separate read-only handle (Windows Python 3.11+ safe!) and write version_manifest.json.
"""

import argparse
import datetime
import hashlib
import json
import os
import re
import zipfile
from pathlib import Path


def parse_game_models_constants(repo_root: Path) -> tuple[str, int, int]:
    gm_path = repo_root / "src" / "Core.Simulation" / "GameModels.cs"
    app_ver = "1.0.0"
    schema_ver = 3
    min_compat_schema = 1
    if gm_path.exists():
        text = gm_path.read_text(encoding="utf-8")
        m_ver = re.search(r'CurrentAppVersion\s*=\s*"([^"]+)"', text)
        if m_ver:
            app_ver = m_ver.group(1).strip()
        m_sch = re.search(r"LatestSchemaVersion\s*=\s*(\d+)", text)
        if m_sch:
            schema_ver = int(m_sch.group(1))
        m_min = re.search(r"MinCompatibleSchemaVersion\s*\{\s*get;\s*set;\s*\}\s*=\s*(\d+)", text)
        if m_min:
            min_compat_schema = int(m_min.group(1))
    return app_ver, schema_ver, min_compat_schema


def normalize_version(raw: str) -> str:
    s = raw.strip()
    if s.lower().startswith("v"):
        s = s[1:].strip()
    return s or "1.0.0"


def sha256_file(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        while chunk := f.read(1024 * 1024):
            h.update(chunk)
    return h.hexdigest().lower()


def verify_zip_readonly(zip_path: Path) -> None:
    """Verify CRC-32 of every entry AFTER the write handle has completely flushed & closed."""
    with zipfile.ZipFile(zip_path, "r") as zf_verify:
        bad = zf_verify.testzip()
        if bad is not None:
            raise RuntimeError(f"CRC check failed in {zip_path}: {bad}")


def build_full_zip(build_dir: Path, out_zip: Path, wrap_folder: str = "ShenbingLegend_Windows_x64") -> None:
    if out_zip.exists():
        out_zip.unlink()
    with zipfile.ZipFile(out_zip, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as zf:
        for file_path in sorted(build_dir.rglob("*")):
            if file_path.is_file():
                rel = file_path.relative_to(build_dir).as_posix()
                arcname = f"{wrap_folder}/{rel}" if wrap_folder else rel
                zf.write(file_path, arcname)
    verify_zip_readonly(out_zip)


def build_patch_zip(build_dir: Path, out_zip: Path, include_pck: bool = True) -> None:
    if out_zip.exists():
        out_zip.unlink()

    required_patterns = [
        "update_config.json",
        "data_*/ShenbingLegend.dll",
        "data_*/ShenbingLegend.deps.json",
        "data_*/ShenbingLegend.runtimeconfig.json",
    ]
    if include_pck:
        required_patterns.insert(0, "ShenbingLegend.pck")

    matched_files: list[Path] = []
    for pat in required_patterns:
        for p in sorted(build_dir.glob(pat)):
            if p.is_file() and p not in matched_files:
                matched_files.append(p)

    if not any(p.name == "ShenbingLegend.dll" for p in matched_files):
        raise RuntimeError(f"Missing ShenbingLegend.dll under {build_dir}")
    if include_pck and not any(p.name == "ShenbingLegend.pck" for p in matched_files):
        raise RuntimeError(f"Missing ShenbingLegend.pck under {build_dir}")

    with zipfile.ZipFile(out_zip, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as zf:
        for file_path in matched_files:
            rel = file_path.relative_to(build_dir).as_posix()
            zf.write(file_path, rel)
    verify_zip_readonly(out_zip)


def main() -> None:
    parser = argparse.ArgumentParser(description="Package ShenbingLegend release zips & version_manifest.json")
    parser.add_argument("--repo-root", default=".", help="Project root containing src/Core.Simulation/GameModels.cs")
    parser.add_argument("--build-dir", required=True, help="Exported Windows Desktop directory containing ShenbingLegend.exe")
    parser.add_argument("--out-dir", required=True, help="Output directory for release zips and version_manifest.json")
    parser.add_argument("--repo-slug", default="wangkaizhuang/shenbing-legend-godot4", help="GitHub owner/repo slug")
    parser.add_argument("--version", default="", help="Release version or git tag (e.g. v1.1.0); defaults to GameModels.cs")
    parser.add_argument("--min-patchable-version", default="1.0.0", help="Minimum client version eligible for incremental patch")
    parser.add_argument("--title", default="", help="Release title displayed inside in-game Update Modal")
    parser.add_argument("--changelog", action="append", default=[], help="Changelog bullet line (repeatable)")
    parser.add_argument("--code-hotfix-only", action="store_true", help="Also emit 0.4MB DLL-only hotfix entry when assets did not change")
    args = parser.parse_args()

    repo_root = Path(args.repo_root).resolve()
    build_dir = Path(args.build_dir).resolve()
    out_dir = Path(args.out_dir).resolve()
    out_dir.mkdir(parents=True, exist_ok=True)

    code_ver, schema_ver, min_compat_schema = parse_game_models_constants(repo_root)
    eff_ver = normalize_version(args.version) if args.version.strip() else normalize_version(code_ver)
    tag_name = f"v{eff_ver}"
    repo_slug = args.repo_slug.strip().strip("/") or "wangkaizhuang/shenbing-legend-godot4"

    # 1. Stamp update_config.json into build_dir BEFORE packaging zips!
    update_cfg = {
        "repo": repo_slug,
        "app_version": eff_ver,
        "mirror_mode": 0,
    }
    (build_dir / "update_config.json").write_text(
        json.dumps(update_cfg, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )

    # 2. Build Full zip & Incremental Patch zip
    full_zip_name = "ShenbingLegend_Windows_x64.zip"
    patch_zip_name = f"ShenbingLegend_Patch_{tag_name}.zip"
    full_zip_path = out_dir / full_zip_name
    patch_zip_path = out_dir / patch_zip_name

    build_full_zip(build_dir, full_zip_path, wrap_folder="ShenbingLegend_Windows_x64")
    build_patch_zip(build_dir, patch_zip_path, include_pck=True)

    base_dl = f"https://github.com/{repo_slug}/releases/download/{tag_name}"

    dll_url = ""
    dll_sha = ""
    dll_size = 0
    if args.code_hotfix_only:
        hotfix_name = f"ShenbingLegend_CodeHotfix_{tag_name}.zip"
        hotfix_path = out_dir / hotfix_name
        build_patch_zip(build_dir, hotfix_path, include_pck=False)
        dll_url = f"{base_dl}/{hotfix_name}"
        dll_sha = sha256_file(hotfix_path)
        dll_size = hotfix_path.stat().st_size

    changelog_lines = [line.strip() for line in args.changelog if line.strip()]
    if not changelog_lines:
        env_notes = os.environ.get("RELEASE_NOTES_BODY", "").strip()
        if env_notes:
            for raw_line in env_notes.splitlines():
                cleaned = raw_line.strip().lstrip("-*• ").strip()
                if cleaned:
                    changelog_lines.append(cleaned)
    if not changelog_lines:
        changelog_lines = [
            f"同步客户端版本至 {tag_name}（存档协议 Schema v{schema_ver}）",
            "包含最新功能特性、战斗体验优化与用户存档自动无损升级支持",
        ]

    manifest = {
        "app_version": eff_ver,
        "schema_version": schema_ver,
        "min_compatible_schema_version": min_compat_schema,
        "min_patchable_app_version": normalize_version(args.min_patchable_version),
        "published_at_utc": datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "title": args.title.strip() or f"冒险王之神兵传奇 {tag_name} 正式版",
        "changelog": changelog_lines[:6],
        "dll_only_url": dll_url,
        "dll_only_sha256": dll_sha,
        "dll_only_size_bytes": dll_size,
        "patch_url": f"{base_dl}/{patch_zip_name}",
        "patch_sha256": sha256_file(patch_zip_path),
        "patch_size_bytes": patch_zip_path.stat().st_size,
        "full_url": f"{base_dl}/{full_zip_name}",
        "full_sha256": sha256_file(full_zip_path),
        "full_size_bytes": full_zip_path.stat().st_size,
    }

    manifest_path = out_dir / "version_manifest.json"
    manifest_path.write_text(
        json.dumps(manifest, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )

    print(f"[OK] Stamped update_config.json -> repo={repo_slug}, app_version={eff_ver}")
    print(f"[OK] Full package : {full_zip_path.name} ({manifest['full_size_bytes'] / (1024*1024):.2f} MB, sha256={manifest['full_sha256'][:16]}...)")
    print(f"[OK] Patch package: {patch_zip_path.name} ({manifest['patch_size_bytes'] / (1024*1024):.2f} MB, sha256={manifest['patch_sha256'][:16]}...)")
    if dll_size > 0:
        print(f"[OK] CodeHotfix   : {dll_size / 1024:.1f} KB, sha256={dll_sha[:16]}...")
    print(f"[OK] Manifest     : {manifest_path}")


if __name__ == "__main__":
    main()
