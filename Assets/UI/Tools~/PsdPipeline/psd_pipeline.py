#!/usr/bin/env python3
"""Export layered PSD artwork to reviewable PNG files for the Unity UI.

The pipeline is deliberately non-destructive:

* ZIP inputs are safely extracted into ``Assets/UI/ArtSource~``.
* Every run gets its own output and report directory.
* Original PSD layer names, bounds, and export paths are recorded in JSON/CSV.
* A contact sheet is generated for quick visual triage.

This tool does not guess the final semantic role of an ambiguous image. It only
uses conservative name-based categories; final visual review is still required.
"""

from __future__ import annotations

import argparse
import csv
import hashlib
import json
import re
import shutil
import sys
import traceback
import unicodedata
import zipfile
from dataclasses import asdict, dataclass
from datetime import datetime
from pathlib import Path, PurePosixPath
from typing import Iterable, Iterator

from PIL import Image, ImageDraw, ImageFont
from psd_tools import PSDImage


CATEGORY_RULES: tuple[tuple[str, str, tuple[str, ...]], ...] = (
    ("Backgrounds", "bg", ("background", "背景", "底图", "场景", "backdrop", " bg", "bg_")),
    ("Buttons", "btn", ("button", "按钮", "按键", "btn")),
    ("Icons", "ico", ("icon", "图标", "标识", "ico")),
    ("Characters", "chr", ("character", "角色", "人物", "猫", "cat", "立绘")),
    ("Panels", "panel", ("panel", "面板", "弹窗", "窗口", "modal", "popup", "window", "框")),
    ("Text", "txt", ("text", "文字", "文本", "标题", "title", "label", "字体")),
    ("Decorations", "deco", ("decor", "装饰", "点缀", "花纹", "effect", "特效")),
)

CATEGORY_PREFIX = {category: prefix for category, prefix, _ in CATEGORY_RULES}
CATEGORY_PREFIX["Unsorted"] = "asset"


@dataclass
class ExportRecord:
    document_index: int
    document_name: str
    document_relative_path: str
    canvas_width: int
    canvas_height: int
    layer_index: int
    layer_depth: int
    layer_path: str
    layer_name: str
    layer_kind: str
    visible: bool
    left: int
    top: int
    right: int
    bottom: int
    exported_left: int
    exported_top: int
    exported_width: int
    exported_height: int
    category: str
    output_relative_path: str
    status: str
    warning: str


def find_unity_root(start: Path) -> Path:
    for candidate in (start, *start.parents):
        if (candidate / "Assets").is_dir() and (candidate / "ProjectSettings").is_dir():
            return candidate
    raise RuntimeError("找不到 Unity 工程根目录（缺少 Assets/ProjectSettings）。")


def sha256_file(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as handle:
        for chunk in iter(lambda: handle.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def cjk_score(value: str) -> int:
    score = 0
    for char in value:
        codepoint = ord(char)
        if 0x4E00 <= codepoint <= 0x9FFF:
            score += 4
        elif char == "\ufffd" or unicodedata.category(char).startswith("C"):
            score -= 8
    return score


def recover_legacy_zip_name(info: zipfile.ZipInfo) -> str:
    """Recover common Chinese ZIP names when the UTF-8 flag was not written."""
    original = info.filename
    if info.flag_bits & 0x800:
        return original

    try:
        raw_name = original.encode("cp437")
    except UnicodeEncodeError:
        return original

    candidates = [original]
    for encoding in ("utf-8", "gb18030"):
        try:
            candidates.append(raw_name.decode(encoding))
        except UnicodeDecodeError:
            continue
    return max(candidates, key=cjk_score)


def safe_extract_zip(archive: Path, destination: Path) -> list[Path]:
    destination.mkdir(parents=True, exist_ok=False)
    destination_root = destination.resolve()
    extracted: list[Path] = []

    with zipfile.ZipFile(archive, "r") as bundle:
        for info in bundle.infolist():
            recovered_name = recover_legacy_zip_name(info).replace("\\", "/")
            relative = PurePosixPath(recovered_name)
            if relative.is_absolute() or ".." in relative.parts:
                raise RuntimeError(f"ZIP 包含不安全路径，已停止：{recovered_name}")

            target = destination.joinpath(*relative.parts).resolve()
            if target != destination_root and destination_root not in target.parents:
                raise RuntimeError(f"ZIP 路径越界，已停止：{recovered_name}")

            if info.is_dir():
                target.mkdir(parents=True, exist_ok=True)
                continue

            target.parent.mkdir(parents=True, exist_ok=True)
            with bundle.open(info, "r") as source, target.open("wb") as output:
                shutil.copyfileobj(source, output)
            extracted.append(target)

    return extracted


def iter_psd_files(source: Path) -> list[Path]:
    if source.is_file() and source.suffix.lower() in {".psd", ".psb"}:
        return [source]
    return sorted(
        (
            path
            for path in source.rglob("*")
            if path.is_file() and path.suffix.lower() in {".psd", ".psb"}
        ),
        key=lambda item: str(item).casefold(),
    )


def ascii_slug(value: str, fallback: str) -> str:
    normalized = unicodedata.normalize("NFKD", value)
    ascii_value = normalized.encode("ascii", "ignore").decode("ascii").lower()
    ascii_value = re.sub(r"[^a-z0-9]+", "_", ascii_value).strip("_")
    return ascii_value[:48] or fallback


def categorize(layer_path: str) -> tuple[str, str]:
    lowered = f" {layer_path.casefold()} "
    for category, prefix, keywords in CATEGORY_RULES:
        if any(keyword.casefold() in lowered for keyword in keywords):
            return category, prefix
    return "Unsorted", CATEGORY_PREFIX["Unsorted"]


def layer_is_visible(layer: object) -> bool:
    checker = getattr(layer, "is_visible", None)
    if callable(checker):
        try:
            return bool(checker())
        except Exception:
            pass
    return bool(getattr(layer, "visible", True))


def walk_layers(container: Iterable[object], depth: int = 0, names: tuple[str, ...] = ()) -> Iterator:
    for layer in container:
        layer_name = str(getattr(layer, "name", "") or "(unnamed)")
        current_names = (*names, layer_name)
        yield layer, depth, current_names
        if bool(getattr(layer, "is_group", lambda: False)()):
            yield from walk_layers(layer, depth + 1, current_names)


def should_export(layer: object, depth: int, export_level: str) -> bool:
    is_group = bool(getattr(layer, "is_group", lambda: False)())
    if export_level == "top":
        return depth == 0
    if export_level == "leaf":
        return not is_group
    return True


def image_with_alpha(image: Image.Image) -> Image.Image:
    if image.mode == "RGBA":
        return image
    if image.mode in {"LA", "PA"} or "transparency" in image.info:
        return image.convert("RGBA")
    converted = image.convert("RGBA")
    if image.mode in {"RGB", "CMYK", "L"}:
        converted.putalpha(255)
    return converted


def trim_transparent(image: Image.Image) -> tuple[Image.Image | None, tuple[int, int, int, int] | None]:
    rgba = image_with_alpha(image)
    bounds = rgba.getchannel("A").getbbox()
    if bounds is None:
        return None, None
    return rgba.crop(bounds), bounds


def save_png(image: Image.Image, path: Path) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    image.save(path, "PNG", optimize=True)


def export_document(
    psd_path: Path,
    source_root: Path,
    output_root: Path,
    document_index: int,
    export_level: str,
    include_hidden: bool,
    resume: bool,
) -> tuple[list[ExportRecord], list[Path], dict]:
    records: list[ExportRecord] = []
    exported_images: list[Path] = []
    document_slug = ascii_slug(psd_path.stem, f"doc_{document_index:03d}")
    document_dir = output_root / f"{document_index:03d}_{document_slug}"
    psd = PSDImage.open(psd_path)

    document_info = {
        "index": document_index,
        "name": psd_path.name,
        "relative_path": psd_path.relative_to(source_root).as_posix(),
        "width": int(psd.width),
        "height": int(psd.height),
        "layer_count": 0,
        "exported_layer_count": 0,
        "error_count": 0,
    }

    preview_path = document_dir / "Previews" / f"ui_preview_{document_slug}.png"
    if not (resume and preview_path.exists()):
        try:
            preview = image_with_alpha(psd.composite(apply_icc=True))
            save_png(preview, preview_path)
        except Exception as exc:
            document_info["preview_error"] = f"{type(exc).__name__}: {exc}"

    for layer_index, (layer, depth, name_parts) in enumerate(walk_layers(psd), start=1):
        document_info["layer_count"] += 1
        if not should_export(layer, depth, export_level):
            continue

        visible = layer_is_visible(layer)
        if not include_hidden and not visible:
            continue

        bbox = tuple(int(value) for value in getattr(layer, "bbox", (0, 0, 0, 0)))
        left, top, right, bottom = bbox
        layer_name = str(getattr(layer, "name", "") or "(unnamed)")
        layer_path = "/".join(name_parts)
        layer_kind = str(getattr(layer, "kind", "unknown"))
        category, prefix = categorize(layer_path)
        layer_slug = ascii_slug(layer_name, f"layer_{layer_index:03d}")
        filename = f"ui_{prefix}_{document_slug}_{layer_index:03d}_{layer_slug}.png"
        output_path = document_dir / category / filename

        record = ExportRecord(
            document_index=document_index,
            document_name=psd_path.name,
            document_relative_path=psd_path.relative_to(source_root).as_posix(),
            canvas_width=int(psd.width),
            canvas_height=int(psd.height),
            layer_index=layer_index,
            layer_depth=depth,
            layer_path=layer_path,
            layer_name=layer_name,
            layer_kind=layer_kind,
            visible=visible,
            left=left,
            top=top,
            right=right,
            bottom=bottom,
            exported_left=left,
            exported_top=top,
            exported_width=0,
            exported_height=0,
            category=category,
            output_relative_path="",
            status="pending",
            warning="",
        )

        if right <= left or bottom <= top:
            record.status = "skipped_empty_bounds"
            records.append(record)
            continue

        if resume and output_path.exists():
            try:
                with Image.open(output_path) as existing:
                    record.exported_width = int(existing.width)
                    record.exported_height = int(existing.height)
                record.output_relative_path = output_path.relative_to(output_root).as_posix()
                record.status = "exported"
                record.warning = "resumed_existing_png"
                records.append(record)
                exported_images.append(output_path)
                document_info["exported_layer_count"] += 1
                continue
            except Exception as exc:
                record.warning = f"existing_png_unreadable: {type(exc).__name__}: {exc}"

        try:
            image = layer.composite(apply_icc=True)
            if image is None:
                record.status = "skipped_no_pixels"
                records.append(record)
                continue

            trimmed, trim_bounds = trim_transparent(image)
            if trimmed is None or trim_bounds is None:
                record.status = "skipped_transparent"
                records.append(record)
                continue

            trim_left, trim_top, _, _ = trim_bounds
            record.exported_left = left + trim_left
            record.exported_top = top + trim_top
            record.exported_width = int(trimmed.width)
            record.exported_height = int(trimmed.height)
            save_png(trimmed, output_path)
            record.output_relative_path = output_path.relative_to(output_root).as_posix()
            record.status = "exported"
            records.append(record)
            exported_images.append(output_path)
            document_info["exported_layer_count"] += 1
        except Exception as exc:
            record.status = "error"
            record.warning = f"{type(exc).__name__}: {exc}"
            records.append(record)
            document_info["error_count"] += 1

    return records, exported_images, document_info


def create_contact_sheets(
    images: list[Path],
    output_root: Path,
    report_root: Path,
    columns: int = 5,
    rows: int = 5,
) -> list[Path]:
    if not images:
        return []

    thumb_width, thumb_height = 240, 180
    label_height = 44
    padding = 12
    cell_width = thumb_width + padding * 2
    cell_height = thumb_height + label_height + padding * 2
    page_size = columns * rows
    font = ImageFont.load_default()
    created: list[Path] = []

    for page_index in range(0, len(images), page_size):
        page_images = images[page_index : page_index + page_size]
        sheet = Image.new("RGB", (cell_width * columns, cell_height * rows), (36, 39, 46))
        draw = ImageDraw.Draw(sheet)

        for local_index, image_path in enumerate(page_images):
            column = local_index % columns
            row = local_index // columns
            x = column * cell_width + padding
            y = row * cell_height + padding
            try:
                with Image.open(image_path) as source:
                    preview = image_with_alpha(source)
                    backdrop = Image.new("RGBA", preview.size, (230, 230, 230, 255))
                    backdrop.alpha_composite(preview)
                    backdrop.thumbnail((thumb_width, thumb_height), Image.Resampling.LANCZOS)
                    px = x + (thumb_width - backdrop.width) // 2
                    py = y + (thumb_height - backdrop.height) // 2
                    sheet.paste(backdrop.convert("RGB"), (px, py))
            except Exception:
                draw.rectangle((x, y, x + thumb_width, y + thumb_height), fill=(90, 35, 35))

            absolute_index = page_index + local_index + 1
            relative = image_path.relative_to(output_root).as_posix()
            label = f"{absolute_index:04d}  {relative}"
            if len(label) > 48:
                label = label[:45] + "..."
            draw.text(
                (x, y + thumb_height + 8),
                label,
                font=font,
                fill=(245, 245, 245),
            )

        page_number = page_index // page_size + 1
        sheet_path = report_root / f"contact_sheet_{page_number:03d}.jpg"
        sheet.save(sheet_path, "JPEG", quality=90, optimize=True)
        created.append(sheet_path)

    return created


def write_reports(
    report_root: Path,
    output_root: Path,
    source_input: Path,
    source_root: Path,
    input_sha256: str | None,
    records: list[ExportRecord],
    documents: list[dict],
    contact_sheets: list[Path],
    started_at: datetime,
) -> None:
    report_root.mkdir(parents=True, exist_ok=True)
    finished_at = datetime.now().astimezone()
    exported = [record for record in records if record.status == "exported"]
    errors = [record for record in records if record.status == "error"]

    payload = {
        "pipeline_version": 1,
        "started_at": started_at.isoformat(timespec="seconds"),
        "finished_at": finished_at.isoformat(timespec="seconds"),
        "python": sys.version,
        "source_input": str(source_input),
        "source_sha256": input_sha256,
        "source_root": str(source_root),
        "output_root": str(output_root),
        "document_count": len(documents),
        "exported_png_count": len(exported),
        "error_count": len(errors),
        "contact_sheets": [path.name for path in contact_sheets],
        "documents": documents,
        "layers": [asdict(record) for record in records],
    }
    (report_root / "manifest.json").write_text(
        json.dumps(payload, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )

    csv_path = report_root / "manifest.csv"
    if records:
        with csv_path.open("w", encoding="utf-8-sig", newline="") as handle:
            writer = csv.DictWriter(handle, fieldnames=list(asdict(records[0]).keys()))
            writer.writeheader()
            writer.writerows(asdict(record) for record in records)

    category_counts: dict[str, int] = {}
    for record in exported:
        category_counts[record.category] = category_counts.get(record.category, 0) + 1

    lines = [
        "# PSD Pipeline Run",
        "",
        f"- 开始时间：{started_at.isoformat(timespec='seconds')}",
        f"- 完成时间：{finished_at.isoformat(timespec='seconds')}",
        f"- 输入：`{source_input}`",
        f"- 输入 SHA-256：`{input_sha256 or 'directory input'}`",
        f"- PSD/PSB 数量：{len(documents)}",
        f"- 导出 PNG 数量：{len(exported)}",
        f"- 导出错误：{len(errors)}",
        f"- PNG 目录：`{output_root}`",
        f"- 原始文件目录：`{source_root}`",
        "",
        "## 初步分类",
        "",
    ]
    if category_counts:
        lines.extend(f"- {category}: {count}" for category, count in sorted(category_counts.items()))
    else:
        lines.append("- 没有成功导出的图层。")

    lines.extend(
        [
            "",
            "## 注意",
            "",
            "- 分类仅根据 PSD/图层名称保守判断，必须结合缩略图进行视觉复核。",
            "- PNG 保留在原始画布中的坐标，详见 `manifest.json` 的 `exported_left/exported_top`。",
            "- `ArtSource~` 和 `ArtPipelineLogs~` 以 `~` 结尾，Unity 会忽略导入。",
            "- 原始 PSD 未被修改。",
            "",
        ]
    )
    if errors:
        lines.extend(
            [
                "## 导出错误",
                "",
                *[
                    f"- `{record.document_name}` / `{record.layer_path}`：{record.warning}"
                    for record in errors
                ],
                "",
            ]
        )
    (report_root / "RUN_LOG.md").write_text("\n".join(lines), encoding="utf-8")


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="安全解压 PSD，并批量导出 Unity UI 候选 PNG、清单和缩略图总览。"
    )
    parser.add_argument("input", type=Path, help="PSD/PSB、包含 PSD 的目录，或 ZIP 压缩包")
    parser.add_argument(
        "--export-level",
        choices=("top", "leaf", "all"),
        default="all",
        help="导出顶层、叶子图层或全部图层；默认 all",
    )
    parser.add_argument(
        "--include-hidden",
        action="store_true",
        help="同时导出 PSD 中隐藏的图层",
    )
    parser.add_argument("--source-dir", type=Path, help="ZIP 解压位置；默认 ArtSource~/Imported_时间")
    parser.add_argument("--output-dir", type=Path, help="PNG 输出位置；默认 Art/Generated/时间")
    parser.add_argument("--report-dir", type=Path, help="报告位置；默认 ArtPipelineLogs~/时间")
    parser.add_argument(
        "--resume",
        action="store_true",
        help="Reuse an existing output directory and skip PNG files already exported.",
    )
    return parser.parse_args()


def main() -> int:
    for stream in (sys.stdout, sys.stderr):
        reconfigure = getattr(stream, "reconfigure", None)
        if callable(reconfigure):
            reconfigure(errors="backslashreplace")

    args = parse_args()
    started_at = datetime.now().astimezone()
    run_id = started_at.strftime("%Y%m%d_%H%M%S")
    unity_root = find_unity_root(Path(__file__).resolve())
    source_input = args.input.expanduser().resolve()
    if not source_input.exists():
        print(f"[ERROR] 输入不存在：{source_input}", file=sys.stderr)
        return 2

    source_dir = (args.source_dir or unity_root / "Assets/UI/ArtSource~" / f"Imported_{run_id}").resolve()
    output_root = (args.output_dir or unity_root / "Assets/UI/Art/Generated" / run_id).resolve()
    report_root = (args.report_dir or unity_root / "Assets/UI/ArtPipelineLogs~" / run_id).resolve()

    for target in (output_root, report_root):
        if target.exists():
            if not args.resume:
                print(f"[ERROR] Output already exists: {target}", file=sys.stderr)
                return 2
        else:
            target.mkdir(parents=True, exist_ok=False)

    input_sha256: str | None = None
    if source_input.is_file() and source_input.suffix.lower() == ".zip":
        input_sha256 = sha256_file(source_input)
        print(f"[INFO] 安全解压：{source_input}")
        safe_extract_zip(source_input, source_dir)
        source_root = source_dir
    elif source_input.is_dir():
        source_root = source_input
    elif source_input.suffix.lower() in {".psd", ".psb"}:
        source_root = source_input.parent
        input_sha256 = sha256_file(source_input)
    else:
        print("[ERROR] 仅支持 ZIP、PSD、PSB 或目录输入。", file=sys.stderr)
        return 2

    psd_files = iter_psd_files(source_input if source_input.suffix.lower() in {".psd", ".psb"} else source_root)
    if not psd_files:
        print(f"[ERROR] 未找到 PSD/PSB：{source_root}", file=sys.stderr)
        return 3

    all_records: list[ExportRecord] = []
    all_images: list[Path] = []
    document_reports: list[dict] = []
    for document_index, psd_path in enumerate(psd_files, start=1):
        print(f"[INFO] ({document_index}/{len(psd_files)}) {psd_path.name}")
        try:
            records, images, document_info = export_document(
                psd_path=psd_path,
                source_root=source_root,
                output_root=output_root,
                document_index=document_index,
                export_level=args.export_level,
                include_hidden=args.include_hidden,
                resume=args.resume,
            )
            all_records.extend(records)
            all_images.extend(images)
            document_reports.append(document_info)
        except Exception as exc:
            document_reports.append(
                {
                    "index": document_index,
                    "name": psd_path.name,
                    "relative_path": psd_path.relative_to(source_root).as_posix(),
                    "fatal_error": f"{type(exc).__name__}: {exc}",
                    "traceback": traceback.format_exc(),
                }
            )
            print(f"[WARN] 文档解析失败：{type(exc).__name__}: {exc}", file=sys.stderr)

    contact_sheets = create_contact_sheets(
        images=all_images,
        output_root=output_root,
        report_root=report_root,
    )
    write_reports(
        report_root=report_root,
        output_root=output_root,
        source_input=source_input,
        source_root=source_root,
        input_sha256=input_sha256,
        records=all_records,
        documents=document_reports,
        contact_sheets=contact_sheets,
        started_at=started_at,
    )

    error_count = sum(1 for record in all_records if record.status == "error")
    print(f"[DONE] PSD：{len(psd_files)}，PNG：{len(all_images)}，图层错误：{error_count}")
    print(f"[DONE] PNG：{output_root}")
    print(f"[DONE] 报告：{report_root}")
    return 1 if error_count else 0


if __name__ == "__main__":
    raise SystemExit(main())
