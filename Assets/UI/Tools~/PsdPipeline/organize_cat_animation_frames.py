#!/usr/bin/env python3
"""将分层 PSD 中的猫动画帧整理为 Unity 可直接使用的 PNG 序列。"""

from __future__ import annotations

import argparse
import csv
import hashlib
import json
from dataclasses import asdict, dataclass
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from psd_tools import PSDImage


ACTION_NAMES = {
    "伸懒腰": ("Stretch", "stretch"),
    "出场": ("JumpFence", "jump_fence"),
    "炸毛": ("Scare", "scare"),
    "舔毛": ("Groom", "groom"),
    "走路": ("IdleToMove", "idle_to_move"),
}

COLOR_MARKERS = (
    ("奶牛", "Cow", "cow"),
    ("暹罗", "Siamese", "siamese"),
    ("白", "White", "white"),
    ("蓝", "Blue", "blue"),
    ("耄耋", "Senior", "senior"),
)


@dataclass
class FrameRecord:
    source_psd: str
    source_layer_index: int
    source_layer_name: str
    source_left: int
    source_top: int
    source_width: int
    source_height: int
    output_path: str
    output_width: int
    output_height: int
    sha256: str


@dataclass
class CandidateFrame:
    layer_index: int
    layer_name: str
    left: int
    top: int
    image: Image.Image

    @property
    def width(self) -> int:
        return self.image.width

    @property
    def height(self) -> int:
        return self.image.height

    @property
    def center_y(self) -> float:
        return self.top + self.height * 0.5


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="将猫动画 PSD 中的完整帧整理为统一画布的 PNG 序列。"
    )
    parser.add_argument("input", type=Path, help="“滴答猫美术素材整理”目录")
    parser.add_argument(
        "output",
        type=Path,
        help="猫动画序列输出根目录",
    )
    parser.add_argument(
        "--replace-existing",
        action="store_true",
        help="替换已存在的动作目录；默认跳过，避免覆盖人工调整。",
    )
    parser.add_argument(
        "--dry-run",
        action="store_true",
        help="只分析候选帧和帧数，不写入 PNG。",
    )
    parser.add_argument(
        "--action",
        action="append",
        choices=list(ACTION_NAMES),
        help="只处理指定动作目录；可重复填写。默认处理全部动作。",
    )
    return parser.parse_args()


def detect_color(stem: str) -> tuple[str, str]:
    for marker, directory_name, file_slug in COLOR_MARKERS:
        if marker in stem:
            return directory_name, file_slug
    raise ValueError(f"无法从文件名识别猫配色：{stem}")


def trim_layer(layer) -> tuple[Image.Image, int, int] | None:
    image = layer.composite(apply_icc=True)
    if image is None:
        return None

    rgba = image.convert("RGBA")
    alpha_bounds = rgba.getchannel("A").getbbox()
    if alpha_bounds is None:
        return None

    layer_left, layer_top, _, _ = tuple(
        int(value) for value in getattr(layer, "bbox", (0, 0, 0, 0))
    )
    crop_left, crop_top, crop_right, crop_bottom = alpha_bounds
    cropped = rgba.crop(alpha_bounds)
    return cropped, layer_left + crop_left, layer_top + crop_top


def find_occupied_intervals(
    occupied: list[bool],
    minimum_gap: int = 2,
) -> list[tuple[int, int]]:
    indices = [index for index, value in enumerate(occupied) if value]
    if not indices:
        return []

    intervals: list[tuple[int, int]] = []
    start = indices[0]
    previous = indices[0]
    for index in indices[1:]:
        if index - previous > minimum_gap:
            intervals.append((start, previous + 1))
            start = index
        previous = index
    intervals.append((start, previous + 1))
    return intervals


def split_sheet_layer(
    image: Image.Image,
    source_left: int,
    source_top: int,
    layer_index: int,
    layer_name: str,
) -> list[CandidateFrame]:
    alpha = image.getchannel("A")
    alpha_pixels = alpha.load()
    row_occupied = [
        any(alpha_pixels[x, y] > 8 for x in range(alpha.width))
        for y in range(alpha.height)
    ]
    row_intervals = find_occupied_intervals(row_occupied)
    frames: list[CandidateFrame] = []

    for row_start, row_end in row_intervals:
        column_occupied = [
            any(
                alpha_pixels[x, y] > 8
                for y in range(row_start, row_end)
            )
            for x in range(alpha.width)
        ]
        column_intervals = find_occupied_intervals(column_occupied)
        for column_start, column_end in column_intervals:
            rough_bounds = (
                column_start,
                row_start,
                column_end,
                row_end,
            )
            rough_crop = image.crop(rough_bounds)
            exact_bounds = rough_crop.getchannel("A").getbbox()
            if exact_bounds is None:
                continue

            exact_left, exact_top, exact_right, exact_bottom = (
                exact_bounds
            )
            frame_image = rough_crop.crop(exact_bounds)
            frames.append(
                CandidateFrame(
                    layer_index=layer_index,
                    layer_name=(
                        f"{layer_name}/分帧{len(frames) + 1:03d}"
                    ),
                    left=(
                        source_left
                        + column_start
                        + exact_left
                    ),
                    top=source_top + row_start + exact_top,
                    image=frame_image,
                )
            )
    return frames


def remove_connected_white_background(image: Image.Image) -> Image.Image:
    padded = Image.new(
        "RGBA",
        (image.width + 4, image.height + 4),
        (255, 255, 255, 255),
    )
    padded.alpha_composite(image.convert("RGBA"), (2, 2))
    ImageDraw.floodfill(
        padded,
        (0, 0),
        (255, 255, 255, 0),
        thresh=14,
    )
    alpha_bounds = padded.getchannel("A").getbbox()
    return (
        padded.crop(alpha_bounds)
        if alpha_bounds is not None
        else Image.new("RGBA", (1, 1), (0, 0, 0, 0))
    )


def split_document_composite(psd: PSDImage) -> list[CandidateFrame]:
    composite = psd.composite(apply_icc=True)
    if composite is None:
        return []

    rgba = composite.convert("RGBA")
    pixels = np.asarray(rgba)
    # 原画使用白色画布；深于近白色的像素用于定位每个独立帧。
    foreground = np.min(pixels[:, :, :3], axis=2) < 245
    row_intervals = find_occupied_intervals(
        foreground.any(axis=1).tolist()
    )
    frames: list[CandidateFrame] = []

    for row_start, row_end in row_intervals:
        row_mask = foreground[row_start:row_end, :]
        column_intervals = find_occupied_intervals(
            row_mask.any(axis=0).tolist()
        )
        for column_start, column_end in column_intervals:
            rough_crop = rgba.crop(
                (
                    column_start,
                    row_start,
                    column_end,
                    row_end,
                )
            )
            transparent_frame = remove_connected_white_background(
                rough_crop
            )
            if transparent_frame.width <= 1 or transparent_frame.height <= 1:
                continue
            frames.append(
                CandidateFrame(
                    layer_index=0,
                    layer_name=f"最终合成/分帧{len(frames) + 1:03d}",
                    left=column_start,
                    top=row_start,
                    image=transparent_frame,
                )
            )
    return frames


def color_pixel_ratio(image: Image.Image) -> float:
    sample = image.copy()
    sample.thumbnail((96, 96), Image.Resampling.BILINEAR)
    rgba = sample.convert("RGBA")
    hsv = sample.convert("RGB").convert("HSV")
    colored = 0
    visible = 0
    for (_, saturation, _), (_, _, _, alpha) in zip(
        hsv.get_flattened_data(),
        rgba.get_flattened_data(),
    ):
        if alpha <= 24:
            continue
        visible += 1
        if saturation >= 32:
            colored += 1
    return colored / visible if visible else 0.0


def intersection_over_union(
    first: CandidateFrame,
    second: CandidateFrame,
) -> float:
    left = max(first.left, second.left)
    top = max(first.top, second.top)
    right = min(
        first.left + first.width,
        second.left + second.width,
    )
    bottom = min(
        first.top + first.height,
        second.top + second.height,
    )
    intersection = max(0, right - left) * max(0, bottom - top)
    if intersection <= 0:
        return 0.0
    union = (
        first.width * first.height
        + second.width * second.height
        - intersection
    )
    return intersection / union if union else 0.0


def remove_spatial_duplicates(
    candidates: list[CandidateFrame],
    rejected: list[str],
) -> list[CandidateFrame]:
    groups: list[list[CandidateFrame]] = []
    for frame in candidates:
        matching_group = None
        for group in groups:
            if any(
                intersection_over_union(frame, existing) >= 0.5
                for existing in group
            ):
                matching_group = group
                break
        if matching_group is None:
            groups.append([frame])
        else:
            matching_group.append(frame)

    selected: list[CandidateFrame] = []
    for group in groups:
        ranked = sorted(
            group,
            key=lambda frame: (
                color_pixel_ratio(frame.image),
                frame.width * frame.height,
            ),
            reverse=True,
        )
        selected.append(ranked[0])
        for duplicate in ranked[1:]:
            rejected.append(
                f"{duplicate.layer_index}:{duplicate.layer_name}"
                f"({duplicate.width}x{duplicate.height},重复位置辅助层)"
            )
    return selected


def collect_candidates(psd: PSDImage) -> tuple[list[CandidateFrame], list[str]]:
    composite_frames = split_document_composite(psd)
    if len(composite_frames) >= 2:
        return composite_frames, []

    candidates: list[CandidateFrame] = []
    sheet_layers: list[tuple[int, str, int, int, Image.Image]] = []
    rejected: list[str] = []

    # 顶层组已经是完整合成帧，不能再把其中的填色、线稿子层重复导出。
    for layer_index, layer in enumerate(psd, start=1):
        if not layer.is_visible():
            continue

        rendered = trim_layer(layer)
        if rendered is None:
            continue

        image, left, top = rendered
        width, height = image.size

        # 部分配色把所有完整上色帧放在一个大图层中，下面的小图层只是线稿。
        if width > 700 or height > 700 or width * height > 350_000:
            split_frames = split_sheet_layer(
                image=image,
                source_left=left,
                source_top=top,
                layer_index=layer_index,
                layer_name=str(layer.name or "(未命名)"),
            )
            if len(split_frames) >= 2:
                sheet_layers.append(
                    (
                        layer_index,
                        str(layer.name or "(未命名)"),
                        left,
                        top,
                        image,
                    )
                )
            else:
                rejected.append(
                    f"{layer_index}:{layer.name}({width}x{height})"
                )
            continue

        candidates.append(
            CandidateFrame(
                layer_index=layer_index,
                layer_name=str(layer.name or "(未命名)"),
                left=left,
                top=top,
                image=image,
            )
        )

    if sheet_layers:
        combined_sheet = Image.new(
            "RGBA",
            (int(psd.width), int(psd.height)),
            (0, 0, 0, 0),
        )
        for _, _, left, top, image in sheet_layers:
            combined_sheet.alpha_composite(image, (left, top))

        combined_bounds = combined_sheet.getchannel("A").getbbox()
        if combined_bounds is None:
            return [], rejected
        combined_left, combined_top, _, _ = combined_bounds
        combined_crop = combined_sheet.crop(combined_bounds)
        first_layer_index = sheet_layers[0][0]
        sheet_candidates = split_sheet_layer(
            image=combined_crop,
            source_left=combined_left,
            source_top=combined_top,
            layer_index=first_layer_index,
            layer_name="合成彩图层",
        )
        candidates.extend(sheet_candidates)

    if not candidates:
        return [], rejected

    candidates = remove_spatial_duplicates(candidates, rejected)
    color_ratios = [color_pixel_ratio(frame.image) for frame in candidates]
    colored_count = sum(ratio >= 0.08 for ratio in color_ratios)
    if colored_count >= max(2, len(candidates) // 2):
        filtered_by_color: list[CandidateFrame] = []
        for frame, ratio in zip(candidates, color_ratios):
            if ratio < 0.02:
                rejected.append(
                    f"{frame.layer_index}:{frame.layer_name}"
                    f"({frame.width}x{frame.height},未上色参考层)"
                )
                continue
            filtered_by_color.append(frame)
        candidates = filtered_by_color

    areas = sorted(frame.width * frame.height for frame in candidates)
    median_area = areas[len(areas) // 2]
    minimum_area = median_area * 0.35

    complete_frames: list[CandidateFrame] = []
    for frame in candidates:
        if frame.width * frame.height < minimum_area:
            rejected.append(
                f"{frame.layer_index}:{frame.layer_name}"
                f"({frame.width}x{frame.height},疑似辅助层)"
            )
            continue
        complete_frames.append(frame)

    return complete_frames, rejected


def sort_in_sheet_order(
    frames: list[CandidateFrame],
) -> list[CandidateFrame]:
    if not frames:
        return []

    median_height = sorted(frame.height for frame in frames)[
        len(frames) // 2
    ]
    row_tolerance = max(24.0, median_height * 0.55)
    rows: list[list[CandidateFrame]] = []

    for frame in sorted(frames, key=lambda item: item.center_y):
        matching_row = None
        for row in rows:
            row_center = sum(item.center_y for item in row) / len(row)
            if abs(frame.center_y - row_center) <= row_tolerance:
                matching_row = row
                break

        if matching_row is None:
            rows.append([frame])
        else:
            matching_row.append(frame)

    rows.sort(
        key=lambda row: sum(item.center_y for item in row) / len(row)
    )

    ordered: list[CandidateFrame] = []
    for row in rows:
        ordered.extend(sorted(row, key=lambda item: item.left))
    return ordered


def normalize_bottom_center(
    image: Image.Image,
    output_width: int,
    output_height: int,
) -> Image.Image:
    normalized = Image.new(
        "RGBA",
        (output_width, output_height),
        (0, 0, 0, 0),
    )
    x = (output_width - image.width) // 2
    y = output_height - image.height
    normalized.alpha_composite(image, (x, y))
    return normalized


def hash_file(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as handle:
        for block in iter(lambda: handle.read(1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


def export_sequence(
    psd_path: Path,
    action_directory: str,
    action_slug: str,
    color_directory: str,
    color_slug: str,
    output_root: Path,
    replace_existing: bool,
    dry_run: bool,
) -> tuple[dict, list[FrameRecord]]:
    psd = PSDImage.open(psd_path)
    candidates, rejected = collect_candidates(psd)
    ordered = sort_in_sheet_order(candidates)
    if not ordered:
        raise RuntimeError(f"{psd_path.name} 没有识别到完整动画帧")

    output_width = max(frame.width for frame in ordered)
    output_height = max(frame.height for frame in ordered)
    sequence_directory = (
        output_root
        / color_directory
        / action_directory
    )

    existing_pngs = list(sequence_directory.glob("*.png"))
    skipped_existing = bool(existing_pngs and not replace_existing)
    records: list[FrameRecord] = []

    if not dry_run and not skipped_existing:
        sequence_directory.mkdir(parents=True, exist_ok=True)
        for old_png in existing_pngs:
            old_png.unlink()

        for frame_number, frame in enumerate(ordered, start=1):
            filename = (
                f"chr_cat_{color_slug}_{action_slug}_"
                f"{frame_number:03d}.png"
            )
            output_path = sequence_directory / filename
            normalized = normalize_bottom_center(
                frame.image,
                output_width,
                output_height,
            )
            normalized.save(output_path, "PNG", optimize=True)
            records.append(
                FrameRecord(
                    source_psd=psd_path.name,
                    source_layer_index=frame.layer_index,
                    source_layer_name=frame.layer_name,
                    source_left=frame.left,
                    source_top=frame.top,
                    source_width=frame.width,
                    source_height=frame.height,
                    output_path=output_path.relative_to(
                        output_root
                    ).as_posix(),
                    output_width=output_width,
                    output_height=output_height,
                    sha256=hash_file(output_path),
                )
            )

    summary = {
        "source": psd_path.name,
        "color": color_directory,
        "action": action_directory,
        "frame_count": len(ordered),
        "output_width": output_width,
        "output_height": output_height,
        "skipped_existing": skipped_existing,
        "rejected_layers": rejected,
        "ordered_source_layers": [
            frame.layer_index for frame in ordered
        ],
    }
    return summary, records


def write_reports(
    output_root: Path,
    summaries: list[dict],
    records: list[FrameRecord],
) -> None:
    manifest_path = output_root / "CAT_ANIMATION_MANIFEST.json"
    manifest_path.write_text(
        json.dumps(
            {
                "source_psd_count": len(summaries),
                "exported_frame_count": len(records),
                "alignment": "bottom_center",
                "sequences": summaries,
            },
            ensure_ascii=False,
            indent=2,
        ),
        encoding="utf-8",
    )

    source_map_path = output_root / "CAT_ANIMATION_SOURCE_MAP.csv"
    with source_map_path.open(
        "w",
        newline="",
        encoding="utf-8-sig",
    ) as handle:
        writer = csv.DictWriter(
            handle,
            fieldnames=list(asdict(records[0]).keys())
            if records
            else [field.name for field in FrameRecord.__dataclass_fields__.values()],
        )
        writer.writeheader()
        for record in records:
            writer.writerow(asdict(record))


def main() -> int:
    args = parse_args()
    input_root = args.input.resolve()
    output_root = args.output.resolve()
    summaries: list[dict] = []
    records: list[FrameRecord] = []

    selected_actions = set(args.action or ACTION_NAMES.keys())
    for action_name, (action_directory, action_slug) in ACTION_NAMES.items():
        if action_name not in selected_actions:
            continue

        action_root = input_root / action_name
        for psd_path in sorted(action_root.glob("*.psd")):
            color_directory, color_slug = detect_color(psd_path.stem)
            summary, sequence_records = export_sequence(
                psd_path=psd_path,
                action_directory=action_directory,
                action_slug=action_slug,
                color_directory=color_directory,
                color_slug=color_slug,
                output_root=output_root,
                replace_existing=args.replace_existing,
                dry_run=args.dry_run,
            )
            summaries.append(summary)
            records.extend(sequence_records)
            state = (
                "跳过已有目录"
                if summary["skipped_existing"]
                else "分析完成"
                if args.dry_run
                else "已导出"
            )
            print(
                f"[{state}] {psd_path.name}: "
                f"{summary['frame_count']} 帧, "
                f"{summary['output_width']}x"
                f"{summary['output_height']}",
                flush=True,
            )

    action_counts: dict[str, set[int]] = {}
    for summary in summaries:
        action_counts.setdefault(summary["action"], set()).add(
            summary["frame_count"]
        )

    for action, counts in action_counts.items():
        if len(counts) > 1:
            print(
                f"[警告] {action} 各配色帧数不一致："
                f"{sorted(counts)}",
                flush=True,
            )

    if not args.dry_run:
        output_root.mkdir(parents=True, exist_ok=True)
        write_reports(output_root, summaries, records)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
