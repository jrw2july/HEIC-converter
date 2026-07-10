from __future__ import annotations

import os
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path
from typing import Callable, Iterable, Sequence

from PIL import Image, ImageOps


SUPPORTED_INPUT_EXTENSIONS = {".heic", ".heif"}
SUPPORTED_OUTPUT_FORMATS = {"jpg", "pdf", "gif"}
INVALID_FILENAME_CHARS = re.compile(r'[<>:"/\\|?*\x00-\x1f]')

ProgressCallback = Callable[[int, int, str], None]


class ConversionError(RuntimeError):
    """Raised when a HEIC conversion cannot be completed."""


def find_heif_converter() -> Path | None:
    """Find a local heif-convert executable or command wrapper."""

    candidates: list[Path] = []
    env_path = os.environ.get("HEIF_CONVERT")
    if env_path:
        candidates.append(Path(env_path).expanduser())

    candidates.extend(_packaged_heif_candidates())

    user_profile = Path(os.environ.get("USERPROFILE") or Path.home())
    runtime_root = (
        user_profile
        / ".cache"
        / "codex-runtimes"
        / "codex-primary-runtime"
        / "dependencies"
    )
    candidates.extend(
        [
            runtime_root
            / "native"
            / "libheif"
            / "libheif"
            / "bin"
            / "heif-convert.exe",
            runtime_root / "bin" / "heif-convert.cmd",
        ]
    )

    for candidate in candidates:
        if candidate.is_file():
            return candidate

    for executable_name in ("heif-convert.exe", "heif-convert.cmd", "heif-convert"):
        found = shutil.which(executable_name)
        if found:
            return Path(found)

    return None


def _packaged_heif_candidates() -> list[Path]:
    candidates: list[Path] = []
    executable_parent = Path(sys.executable).resolve().parent
    candidates.append(executable_parent / "libheif" / "heif-convert.exe")

    bundle_root = getattr(sys, "_MEIPASS", None)
    if bundle_root:
        candidates.append(Path(bundle_root) / "libheif" / "heif-convert.exe")

    source_parent = Path(__file__).resolve().parent
    candidates.append(source_parent / "libheif" / "heif-convert.exe")
    return candidates


def sanitize_filename(value: str, fallback: str = "converted") -> str:
    cleaned = INVALID_FILENAME_CHARS.sub("_", value).strip().strip(".")
    cleaned = re.sub(r"\s+", " ", cleaned)
    return cleaned or fallback


def unique_path(path: Path) -> Path:
    if not path.exists():
        return path

    index = 2
    while True:
        candidate = path.with_name(f"{path.stem}_{index}{path.suffix}")
        if not candidate.exists():
            return candidate
        index += 1


def convert_files(
    input_files: Sequence[str | Path],
    output_dir: str | Path,
    output_format: str,
    base_name: str = "",
    merge_pdf: bool = False,
    quality: int = 95,
    heif_convert_path: str | Path | None = None,
    progress: ProgressCallback | None = None,
) -> list[Path]:
    inputs = [Path(file).expanduser().resolve() for file in input_files]
    if not inputs:
        raise ConversionError("Choose at least one HEIC file.")

    output_dir_path = Path(output_dir).expanduser().resolve()
    output_dir_path.mkdir(parents=True, exist_ok=True)

    for input_path in inputs:
        if not input_path.is_file():
            raise ConversionError(f"File not found: {input_path}")
        if input_path.suffix.lower() not in SUPPORTED_INPUT_EXTENSIONS:
            raise ConversionError(f"Not a HEIC/HEIF file: {input_path.name}")

    normalized_format = output_format.lower().lstrip(".")
    if merge_pdf:
        normalized_format = "pdf"
    if normalized_format not in SUPPORTED_OUTPUT_FORMATS:
        raise ConversionError(f"Unsupported output format: {output_format}")

    converter = Path(heif_convert_path) if heif_convert_path else find_heif_converter()
    if converter is None or not converter.is_file():
        raise ConversionError(
            "heif-convert was not found. Set HEIF_CONVERT to heif-convert.exe "
            "or install libheif tools."
        )

    bounded_quality = max(1, min(100, int(quality)))
    total = len(inputs)
    outputs: list[Path] = []

    with tempfile.TemporaryDirectory(prefix="heic-converter-") as temp_dir:
        temp_path = Path(temp_dir)

        if merge_pdf:
            decoded_images = []
            for index, input_path in enumerate(inputs, start=1):
                progress_message = f"Decoding {input_path.name}"
                _notify(progress, index - 1, total, progress_message)
                decoded_images.append(
                    _decode_heic_to_png(input_path, temp_path, converter, bounded_quality, index)
                )
                _notify(progress, index, total, f"Decoded {input_path.name}")

            output_path = unique_path(
                output_dir_path / f"{_merged_output_name(base_name)}.pdf"
            )
            _save_images_as_pdf(decoded_images, output_path)
            outputs.append(output_path)
            return outputs

        for index, input_path in enumerate(inputs, start=1):
            _notify(progress, index - 1, total, f"Decoding {input_path.name}")
            decoded_image = _decode_heic_to_png(
                input_path, temp_path, converter, bounded_quality, index
            )
            output_path = unique_path(
                output_dir_path
                / f"{_individual_output_name(input_path, base_name, index, total)}.{normalized_format}"
            )
            _save_image(decoded_image, output_path, normalized_format, bounded_quality)
            outputs.append(output_path)
            _notify(progress, index, total, f"Created {output_path.name}")

    return outputs


def _decode_heic_to_png(
    input_path: Path,
    temp_path: Path,
    converter: Path,
    quality: int,
    index: int,
) -> Path:
    output_path = temp_path / f"decoded_{index:04d}.png"
    command = [
        str(converter),
        "-q",
        str(quality),
        str(input_path),
        str(output_path),
    ]
    startupinfo = None
    if os.name == "nt":
        startupinfo = subprocess.STARTUPINFO()
        startupinfo.dwFlags |= subprocess.STARTF_USESHOWWINDOW

    result = subprocess.run(
        command,
        cwd=str(converter.parent),
        capture_output=True,
        text=True,
        startupinfo=startupinfo,
        check=False,
    )
    if result.returncode != 0:
        details = (result.stderr or result.stdout).strip()
        raise ConversionError(
            f"Could not decode {input_path.name}."
            + (f" {details}" if details else "")
        )
    if not output_path.is_file():
        raise ConversionError(f"heif-convert did not create {output_path.name}.")
    return output_path


def _save_image(
    decoded_image: Path,
    output_path: Path,
    output_format: str,
    quality: int,
) -> None:
    if output_format == "pdf":
        _save_images_as_pdf([decoded_image], output_path)
        return

    with Image.open(decoded_image) as image:
        rgb_image = _flatten_to_rgb(image)
        if output_format == "jpg":
            rgb_image.save(output_path, "JPEG", quality=quality, optimize=True)
        elif output_format == "gif":
            palette_mode = getattr(getattr(Image, "Palette", Image), "ADAPTIVE", 1)
            gif_image = rgb_image.convert("P", palette=palette_mode, colors=256)
            gif_image.save(output_path, "GIF", optimize=True)
        else:
            raise ConversionError(f"Unsupported output format: {output_format}")


def _save_images_as_pdf(decoded_images: Iterable[Path], output_path: Path) -> None:
    images = []
    try:
        for decoded_image in decoded_images:
            with Image.open(decoded_image) as image:
                images.append(_flatten_to_rgb(image).copy())

        if not images:
            raise ConversionError("No images were available for the PDF.")

        first_image, *remaining_images = images
        first_image.save(
            output_path,
            "PDF",
            save_all=True,
            append_images=remaining_images,
            resolution=100.0,
        )
    finally:
        for image in images:
            image.close()


def _flatten_to_rgb(image: Image.Image) -> Image.Image:
    transposed = ImageOps.exif_transpose(image)
    if transposed.mode in ("RGBA", "LA") or "transparency" in transposed.info:
        rgba = transposed.convert("RGBA")
        background = Image.new("RGBA", rgba.size, (255, 255, 255, 255))
        background.alpha_composite(rgba)
        return background.convert("RGB")
    if transposed.mode != "RGB":
        return transposed.convert("RGB")
    return transposed.copy()


def _individual_output_name(
    input_path: Path,
    base_name: str,
    index: int,
    total: int,
) -> str:
    if base_name.strip():
        cleaned_base = sanitize_filename(base_name, "converted")
        if total > 1:
            return f"{cleaned_base}_{index:02d}"
        return cleaned_base
    return sanitize_filename(input_path.stem, "converted")


def _merged_output_name(base_name: str) -> str:
    return sanitize_filename(base_name, "merged_heic")


def _notify(
    progress: ProgressCallback | None,
    current: int,
    total: int,
    message: str,
) -> None:
    if progress:
        progress(current, total, message)
