from __future__ import annotations

import os
import tempfile
import unittest
from pathlib import Path

from PIL import Image

from heic_converter import convert_files, sanitize_filename, unique_path


class ConverterTests(unittest.TestCase):
    def test_sanitize_filename_removes_windows_reserved_characters(self) -> None:
        self.assertEqual(sanitize_filename('  bad<>:"/\\|?* name.  '), "bad_________ name")
        self.assertEqual(sanitize_filename("..."), "converted")

    def test_unique_path_adds_suffix(self) -> None:
        with tempfile.TemporaryDirectory() as temp_dir:
            first = Path(temp_dir) / "photo.jpg"
            first.write_text("already here", encoding="utf-8")
            self.assertEqual(unique_path(first).name, "photo_2.jpg")

    def test_convert_files_creates_requested_outputs(self) -> None:
        with tempfile.TemporaryDirectory() as temp_dir:
            root = Path(temp_dir)
            fake_decoder = self._make_fake_decoder(root)
            heic_one = root / "one.heic"
            heic_two = root / "two.heic"
            heic_one.write_bytes(b"fake")
            heic_two.write_bytes(b"fake")
            output_dir = root / "out"

            jpg_outputs = convert_files(
                [heic_one, heic_two],
                output_dir,
                "jpg",
                base_name="photo",
                heif_convert_path=fake_decoder,
            )
            self.assertEqual([path.name for path in jpg_outputs], ["photo_01.jpg", "photo_02.jpg"])
            self.assertTrue(jpg_outputs[0].read_bytes().startswith(b"\xff\xd8"))

            gif_outputs = convert_files(
                [heic_one],
                output_dir,
                "gif",
                heif_convert_path=fake_decoder,
            )
            self.assertTrue(gif_outputs[0].read_bytes().startswith(b"GIF"))

            pdf_outputs = convert_files(
                [heic_one, heic_two],
                output_dir,
                "pdf",
                base_name="merged",
                merge_pdf=True,
                heif_convert_path=fake_decoder,
            )
            self.assertEqual(pdf_outputs[0].name, "merged.pdf")
            self.assertTrue(pdf_outputs[0].read_bytes().startswith(b"%PDF"))

    def _make_fake_decoder(self, root: Path) -> Path:
        source_png = root / "source.png"
        Image.new("RGB", (32, 24), (24, 96, 160)).save(source_png)
        decoder = root / "fake-heif-convert.cmd"
        decoder.write_text(
            "@echo off\n"
            "copy \"%FAKE_DECODE_IMAGE%\" \"%~4\" >nul\n",
            encoding="utf-8",
        )
        os.environ["FAKE_DECODE_IMAGE"] = str(source_png)
        return decoder


if __name__ == "__main__":
    unittest.main()
