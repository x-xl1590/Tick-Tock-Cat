#!/usr/bin/env python3
"""Create the reviewed Unity art set from a PSD pipeline manifest.

This script copies selected, already-rendered PNG files. It never edits the
source PSD files or the full generated export. The selection below is the
visual-review decision for Cat_ART.zip imported on 2026-07-25.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import shutil
from dataclasses import dataclass
from datetime import datetime
from pathlib import Path


@dataclass(frozen=True)
class Selection:
    document_index: int
    layer_index: int
    destination: str
    role: str
    review_note: str = ""


SELECTIONS: tuple[Selection, ...] = (
    Selection(1, 1, "Backgrounds/ui_bg_start_meadow.png", "start_background", "1920x1280; crop or cover at 16:9."),
    Selection(1, 2, "UI/Buttons/ui_btn_menu_pink.png", "menu_button_background", "Use TMP for the label."),
    Selection(1, 10, "UI/Branding/ui_logo_tick_tock_cat.png", "game_logo"),

    Selection(2, 2, "UI/PhotoResult/ui_panel_photo_result_base.png", "photo_result_base"),
    Selection(2, 3, "UI/PhotoResult/ui_frame_photo_result_cats.png", "photo_result_frame"),
    Selection(2, 4, "UI/PhotoResult/ui_placeholder_photo.png", "photo_placeholder"),
    Selection(2, 5, "UI/PhotoResult/ui_panel_photo_caption.png", "photo_caption_panel"),
    Selection(2, 6, "UI/Buttons/ui_btn_option_small_a.png", "option_button"),
    Selection(2, 7, "UI/Buttons/ui_btn_option_small_b.png", "option_button"),
    Selection(2, 8, "UI/Buttons/ui_btn_option_small_c.png", "option_button"),
    Selection(2, 9, "UI/Buttons/ui_btn_option_medium.png", "option_button"),
    Selection(2, 10, "UI/Buttons/ui_btn_action_secondary.png", "secondary_action_button"),
    Selection(2, 11, "UI/Buttons/ui_btn_action_primary.png", "primary_action_button"),

    Selection(7, 2, "UI/Icons/ui_ico_camera_shutter.png", "camera_shutter"),
    Selection(7, 3, "UI/Camera/ui_frame_camera_viewfinder.png", "camera_viewfinder"),
    Selection(7, 4, "UI/Camera/ui_panel_camera_preview_outer.png", "camera_preview_outer"),
    Selection(7, 5, "UI/Camera/ui_panel_camera_preview_inner.png", "camera_preview_inner"),
    Selection(7, 6, "UI/Camera/ui_panel_camera_status_left.png", "camera_status_panel"),
    Selection(7, 7, "UI/Camera/ui_panel_camera_status_center.png", "camera_status_panel"),
    Selection(7, 8, "UI/Camera/ui_panel_camera_objective.png", "camera_objective_panel"),

    Selection(8, 2, "UI/Result/ui_group_result_cards.png", "result_cards_group"),
    Selection(8, 6, "UI/Result/ui_group_result_actions.png", "result_actions_group"),
    Selection(8, 10, "UI/Result/ui_group_result_header.png", "result_header_group"),
    Selection(8, 14, "UI/Result/ui_card_result_left.png", "result_card"),
    Selection(8, 19, "UI/Result/ui_card_result_center.png", "result_card"),
    Selection(8, 24, "UI/Result/ui_card_result_right.png", "result_card"),
    Selection(8, 29, "UI/Result/ui_ico_rating_cat_dark.png", "rating_icon"),
    Selection(8, 30, "UI/Result/ui_ico_rating_cat_outline.png", "rating_icon"),
    Selection(8, 31, "UI/Result/ui_ico_rating_cat_color.png", "rating_icon"),
    Selection(8, 32, "UI/Result/ui_bg_result_paper.png", "result_background"),
    Selection(8, 33, "UI/Result/ui_banner_result_title.png", "result_title_banner"),
    Selection(8, 34, "UI/Result/ui_deco_result_leaf.png", "result_decoration"),

    Selection(9, 3, "Backgrounds/ui_bg_gameplay_park.png", "gameplay_background"),
)

# The reviewed color PSD stores one complete composited frame every three layer
# records: group, fill, outline. Only the group is selected for Unity.
SELECTIONS += tuple(
    Selection(
        4,
        3 + frame * 3,
        f"Animations/Cat/Entrance/ui_chr_cat_enter_{frame:03d}.png",
        "cat_entrance_frame",
        "PSD stack order; preview in Unity and reverse if animation direction is wrong.",
    )
    for frame in range(32)
)

SELECTIONS += tuple(
    Selection(
        6,
        2 + frame * 3,
        f"Animations/Cat/Movement/ui_chr_cat_move_{frame:03d}.png",
        "cat_movement_frame",
        "PSD stack order; sequence contains stand-up/walk poses.",
    )
    for frame in range(11)
)


def find_unity_root(start: Path) -> Path:
    for candidate in (start, *start.parents):
        if (candidate / "Assets").is_dir() and (candidate / "ProjectSettings").is_dir():
            return candidate
    raise RuntimeError("Unity project root not found.")


def sha256_file(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as handle:
        for chunk in iter(lambda: handle.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Copy the reviewed PNG selection into Unity's curated art tree.")
    parser.add_argument("manifest", type=Path, help="manifest.json created by psd_pipeline.py")
    parser.add_argument("--destination", type=Path, help="Defaults to Assets/UI/Art/Curated")
    parser.add_argument("--replace-existing", action="store_true", help="Replace only the known selected files.")
    return parser.parse_args()


def main() -> int:
    args = parse_args()
    unity_root = find_unity_root(Path(__file__).resolve())
    manifest_path = args.manifest.resolve()
    payload = json.loads(manifest_path.read_text(encoding="utf-8"))
    generated_root = Path(payload["output_root"]).resolve()
    destination_root = (args.destination or unity_root / "Assets/UI/Art/Curated").resolve()
    destination_root.mkdir(parents=True, exist_ok=True)

    record_lookup = {
        (int(record["document_index"]), int(record["layer_index"])): record
        for record in payload["layers"]
        if record["status"] == "exported"
    }

    copied: list[dict] = []
    failures: list[str] = []
    seen_destinations: set[str] = set()
    for selection in SELECTIONS:
        if selection.destination in seen_destinations:
            failures.append(f"Duplicate destination: {selection.destination}")
            continue
        seen_destinations.add(selection.destination)

        record = record_lookup.get((selection.document_index, selection.layer_index))
        if record is None:
            failures.append(
                f"Missing exported layer: document={selection.document_index}, layer={selection.layer_index}"
            )
            continue

        source = generated_root / record["output_relative_path"]
        destination = destination_root / selection.destination
        if not source.is_file():
            failures.append(f"Missing source PNG: {source}")
            continue
        if destination.exists() and not args.replace_existing:
            failures.append(f"Destination exists (use --replace-existing): {destination}")
            continue

        destination.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(source, destination)
        copied.append(
            {
                "asset_path": destination.relative_to(unity_root).as_posix(),
                "role": selection.role,
                "review_note": selection.review_note,
                "source_document": record["document_name"],
                "source_layer_index": selection.layer_index,
                "source_layer_path": record["layer_path"],
                "source_bounds": {
                    "left": record["left"],
                    "top": record["top"],
                    "right": record["right"],
                    "bottom": record["bottom"],
                },
                "width": record["exported_width"],
                "height": record["exported_height"],
                "sha256": sha256_file(destination),
            }
        )

    curated_manifest = {
        "created_at": datetime.now().astimezone().isoformat(timespec="seconds"),
        "source_manifest": str(manifest_path),
        "destination_root": str(destination_root),
        "selection_count": len(SELECTIONS),
        "copied_count": len(copied),
        "failure_count": len(failures),
        "failures": failures,
        "assets": copied,
    }
    manifest_output = destination_root / "curated_manifest.json"
    manifest_output.write_text(
        json.dumps(curated_manifest, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )

    print(f"[DONE] Selected: {len(SELECTIONS)}, copied: {len(copied)}, failures: {len(failures)}")
    print(f"[DONE] Manifest: {manifest_output}")
    if failures:
        for failure in failures:
            print(f"[ERROR] {failure}")
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
