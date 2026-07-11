from __future__ import annotations

import os
import tempfile
import unittest
from pathlib import Path

from PIL import Image

from heic_converter import convert_files, sanitize_filename, unique_path
from app import HeicConverterApp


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
            heif_one = root / "three.heif"
            heic_one.write_bytes(b"fake")
            heic_two.write_bytes(b"fake")
            heif_one.write_bytes(b"fake")
            output_dir = root / "out"

            jpg_outputs = convert_files(
                [heic_one, heic_two, heif_one],
                output_dir,
                "jpg",
                base_name="photo",
                heif_convert_path=fake_decoder,
            )
            self.assertEqual(
                [path.name for path in jpg_outputs],
                ["photo_01.jpg", "photo_02.jpg", "photo_03.jpg"],
            )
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

    def test_continue_on_error_writes_log_and_returns_successes(self) -> None:
        with tempfile.TemporaryDirectory() as temp_dir:
            root = Path(temp_dir)
            fake_decoder = self._make_selectively_failing_decoder(root)
            good = root / "good.heic"
            bad = root / "bad.heic"
            good.write_bytes(b"fake")
            bad.write_bytes(b"fake")
            output_dir = root / "out"
            log_path = output_dir / "conv_run_test.log"
            events = []

            outputs = convert_files(
                [good, bad],
                output_dir,
                "jpg",
                heif_convert_path=fake_decoder,
                continue_on_error=True,
                item_done=lambda input_path, output_path, error: events.append(
                    (input_path.name, output_path.name if output_path else None, error)
                ),
                log_path=log_path,
            )

            self.assertEqual([path.name for path in outputs], ["good.jpg"])
            self.assertEqual(events[0][:2], ("good.heic", "good.jpg"))
            self.assertEqual(events[1][0], "bad.heic")
            self.assertIsNotNone(events[1][2])
            log_text = log_path.read_text(encoding="utf-8")
            self.assertIn("good.heic", log_text)
            self.assertIn("bad.heic | ERROR:", log_text)
            self.assertIn("Start time:", log_text)
            self.assertIn("End time:", log_text)
            self.assertIn("Successful files: 1", log_text)
            self.assertIn("Failed files: 1", log_text)
            self.assertIn("Total elapsed time:", log_text)

    def test_logging_can_be_disabled(self) -> None:
        with tempfile.TemporaryDirectory() as temp_dir:
            root = Path(temp_dir)
            fake_decoder = self._make_fake_decoder(root)
            source = root / "photo.heic"
            source.write_bytes(b"fake")
            output_dir = root / "out"

            outputs = convert_files(
                [source],
                output_dir,
                "jpg",
                heif_convert_path=fake_decoder,
                continue_on_error=True,
                logging_enabled=False,
            )

            self.assertEqual([path.name for path in outputs], ["photo.jpg"])
            self.assertEqual(list(output_dir.glob("conv_run_*.log")), [])

    def test_welcome_preference_can_be_saved_and_reversed(self) -> None:
        original_local_app_data = os.environ.get("LOCALAPPDATA")
        try:
            with tempfile.TemporaryDirectory() as temp_dir:
                os.environ["LOCALAPPDATA"] = temp_dir
                app = object.__new__(HeicConverterApp)
                app.dont_show_welcome = type("Flag", (), {"get": lambda self: True})()
                self.assertTrue(app._should_show_welcome())
                app._save_welcome_preference()
                self.assertFalse(app._should_show_welcome())
                app.dont_show_welcome = type("Flag", (), {"get": lambda self: False})()
                app._save_welcome_preference()
                self.assertTrue(app._should_show_welcome())
        finally:
            if original_local_app_data is None:
                os.environ.pop("LOCALAPPDATA", None)
            else:
                os.environ["LOCALAPPDATA"] = original_local_app_data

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

    def _make_selectively_failing_decoder(self, root: Path) -> Path:
        source_png = root / "source.png"
        Image.new("RGB", (32, 24), (24, 96, 160)).save(source_png)
        decoder = root / "fake-heif-convert-failing.cmd"
        decoder.write_text(
            "@echo off\n"
            "echo %~3 | findstr /i \"bad\" >nul\n"
            "if %ERRORLEVEL%==0 exit /b 7\n"
            "copy \"%FAKE_DECODE_IMAGE%\" \"%~4\" >nul\n",
            encoding="utf-8",
        )
        os.environ["FAKE_DECODE_IMAGE"] = str(source_png)
        return decoder


if __name__ == "__main__":
    unittest.main()
