from __future__ import annotations

import os
import threading
import tkinter as tk
from pathlib import Path
from tkinter import filedialog, messagebox, ttk

from heic_converter import ConversionError, convert_files, find_heif_converter


class HeicConverterApp:
    def __init__(self, root: tk.Tk) -> None:
        self.root = root
        self.root.title("HEIC Converter")
        self.root.minsize(720, 500)

        self.files: list[Path] = []
        self.last_output_dir: Path | None = None
        self.output_dir = tk.StringVar(value=str(Path.home() / "Downloads"))
        self.output_format = tk.StringVar(value="jpg")
        self.base_name = tk.StringVar()
        self.merge_pdf = tk.BooleanVar(value=False)
        self.status = tk.StringVar(value=self._startup_status())

        self._build_ui()
        self._toggle_merge_mode()

    def _build_ui(self) -> None:
        self.root.columnconfigure(0, weight=1)
        self.root.rowconfigure(0, weight=1)

        main = ttk.Frame(self.root, padding=16)
        main.grid(row=0, column=0, sticky="nsew")
        main.columnconfigure(0, weight=1)
        main.rowconfigure(1, weight=1)

        header = ttk.Frame(main)
        header.grid(row=0, column=0, sticky="ew", pady=(0, 10))
        header.columnconfigure(0, weight=1)

        ttk.Label(header, text="HEIC Converter", font=("Segoe UI", 18, "bold")).grid(
            row=0, column=0, sticky="w"
        )
        ttk.Label(header, textvariable=self.status).grid(row=1, column=0, sticky="w")

        file_frame = ttk.LabelFrame(main, text="Files", padding=10)
        file_frame.grid(row=1, column=0, sticky="nsew")
        file_frame.columnconfigure(0, weight=1)
        file_frame.rowconfigure(0, weight=1)

        list_wrap = ttk.Frame(file_frame)
        list_wrap.grid(row=0, column=0, sticky="nsew")
        list_wrap.columnconfigure(0, weight=1)
        list_wrap.rowconfigure(0, weight=1)

        self.file_list = tk.Listbox(list_wrap, height=10, selectmode=tk.EXTENDED)
        self.file_list.grid(row=0, column=0, sticky="nsew")
        scrollbar = ttk.Scrollbar(list_wrap, orient=tk.VERTICAL, command=self.file_list.yview)
        scrollbar.grid(row=0, column=1, sticky="ns")
        self.file_list.configure(yscrollcommand=scrollbar.set)

        file_buttons = ttk.Frame(file_frame)
        file_buttons.grid(row=1, column=0, sticky="ew", pady=(10, 0))
        self.add_button = ttk.Button(file_buttons, text="Add HEIC Files", command=self.add_files)
        self.add_button.pack(side=tk.LEFT)
        self.remove_button = ttk.Button(
            file_buttons, text="Remove Selected", command=self.remove_selected
        )
        self.remove_button.pack(side=tk.LEFT, padx=(8, 0))
        self.clear_button = ttk.Button(file_buttons, text="Clear", command=self.clear_files)
        self.clear_button.pack(side=tk.LEFT, padx=(8, 0))

        options = ttk.LabelFrame(main, text="Output", padding=10)
        options.grid(row=2, column=0, sticky="ew", pady=(12, 0))
        options.columnconfigure(1, weight=1)

        ttk.Label(options, text="Folder").grid(row=0, column=0, sticky="w")
        ttk.Entry(options, textvariable=self.output_dir).grid(
            row=0, column=1, sticky="ew", padx=(10, 8)
        )
        self.browse_button = ttk.Button(options, text="Browse", command=self.choose_output_dir)
        self.browse_button.grid(row=0, column=2, sticky="e")

        ttk.Label(options, text="Format").grid(row=1, column=0, sticky="w", pady=(8, 0))
        self.format_menu = ttk.Combobox(
            options,
            textvariable=self.output_format,
            values=("jpg", "pdf", "gif"),
            state="readonly",
            width=12,
        )
        self.format_menu.grid(row=1, column=1, sticky="w", padx=(10, 8), pady=(8, 0))

        ttk.Label(options, text="Rename").grid(row=2, column=0, sticky="w", pady=(8, 0))
        ttk.Entry(options, textvariable=self.base_name).grid(
            row=2, column=1, columnspan=2, sticky="ew", padx=(10, 0), pady=(8, 0)
        )

        self.merge_check = ttk.Checkbutton(
            options,
            text="Merge selected HEIC files into one PDF",
            variable=self.merge_pdf,
            command=self._toggle_merge_mode,
        )
        self.merge_check.grid(row=3, column=1, columnspan=2, sticky="w", padx=(10, 0), pady=(8, 0))

        footer = ttk.Frame(main)
        footer.grid(row=3, column=0, sticky="ew", pady=(14, 0))
        footer.columnconfigure(0, weight=1)

        self.progress = ttk.Progressbar(footer, mode="determinate")
        self.progress.grid(row=0, column=0, sticky="ew", padx=(0, 10))

        self.open_button = ttk.Button(
            footer, text="Open Output Folder", command=self.open_output_folder
        )
        self.open_button.grid(row=0, column=1, sticky="e", padx=(0, 8))
        self.convert_button = ttk.Button(footer, text="Convert", command=self.start_conversion)
        self.convert_button.grid(row=0, column=2, sticky="e")

    def _startup_status(self) -> str:
        converter = find_heif_converter()
        if converter:
            return "Ready. Local HEIC decoder found."
        return "Ready, but heif-convert was not found."

    def add_files(self) -> None:
        selected = filedialog.askopenfilenames(
            title="Choose HEIC files",
            filetypes=(("HEIC files", "*.heic *.heif"), ("All files", "*.*")),
        )
        for file_name in selected:
            path = Path(file_name)
            if path not in self.files:
                self.files.append(path)
        self._refresh_file_list()

    def remove_selected(self) -> None:
        selected_indices = list(self.file_list.curselection())
        for index in reversed(selected_indices):
            del self.files[index]
        self._refresh_file_list()

    def clear_files(self) -> None:
        self.files.clear()
        self._refresh_file_list()

    def choose_output_dir(self) -> None:
        selected = filedialog.askdirectory(
            title="Choose output folder",
            initialdir=self.output_dir.get() or str(Path.home()),
        )
        if selected:
            self.output_dir.set(selected)

    def open_output_folder(self) -> None:
        output_dir_text = self.output_dir.get().strip()
        if not output_dir_text and not self.last_output_dir:
            messagebox.showwarning("No folder", "Choose an output folder first.")
            return
        folder = self.last_output_dir or Path(output_dir_text).expanduser()
        if not folder.exists():
            messagebox.showwarning("Folder not found", "The output folder does not exist yet.")
            return
        os.startfile(str(folder))

    def start_conversion(self) -> None:
        if not self.files:
            messagebox.showwarning("No files", "Add at least one HEIC file first.")
            return
        output_dir_text = self.output_dir.get().strip()
        if not output_dir_text:
            messagebox.showwarning("No folder", "Choose an output folder.")
            return
        output_dir = Path(output_dir_text).expanduser()

        self._set_busy(True)
        self.progress.configure(maximum=max(len(self.files), 1), value=0)
        self.status.set("Starting conversion...")

        worker = threading.Thread(
            target=self._convert_worker,
            args=(
                list(self.files),
                output_dir,
                self.output_format.get(),
                self.base_name.get(),
                self.merge_pdf.get(),
            ),
            daemon=True,
        )
        worker.start()

    def _convert_worker(
        self,
        files: list[Path],
        output_dir: Path,
        output_format: str,
        base_name: str,
        merge_pdf: bool,
    ) -> None:
        def progress(current: int, total: int, message: str) -> None:
            self.root.after(0, self._update_progress, current, total, message)

        try:
            outputs = convert_files(
                files,
                output_dir,
                output_format,
                base_name=base_name,
                merge_pdf=merge_pdf,
                progress=progress,
            )
        except ConversionError as error:
            self.root.after(0, self._conversion_failed, str(error))
        except Exception as error:  # pragma: no cover - UI safety net
            self.root.after(0, self._conversion_failed, f"Unexpected error: {error}")
        else:
            self.root.after(0, self._conversion_finished, outputs)

    def _conversion_finished(self, outputs: list[Path]) -> None:
        self._set_busy(False)
        self.progress.configure(value=self.progress["maximum"])
        if outputs:
            self.last_output_dir = outputs[0].parent
        label = "file" if len(outputs) == 1 else "files"
        self.status.set(f"Done. Created {len(outputs)} {label}.")
        messagebox.showinfo("Conversion complete", f"Created {len(outputs)} {label}.")

    def _conversion_failed(self, message: str) -> None:
        self._set_busy(False)
        self.status.set("Conversion failed.")
        messagebox.showerror("Conversion failed", message)

    def _update_progress(self, current: int, total: int, message: str) -> None:
        self.progress.configure(maximum=max(total, 1), value=current)
        self.status.set(message)

    def _toggle_merge_mode(self) -> None:
        if self.merge_pdf.get():
            self.output_format.set("pdf")
            self.format_menu.configure(state="disabled")
        else:
            self.format_menu.configure(state="readonly")

    def _set_busy(self, busy: bool) -> None:
        state = "disabled" if busy else "normal"
        readonly_state = "disabled" if busy or self.merge_pdf.get() else "readonly"
        for button in (
            self.add_button,
            self.remove_button,
            self.clear_button,
            self.browse_button,
            self.open_button,
            self.convert_button,
            self.merge_check,
        ):
            button.configure(state=state)
        self.format_menu.configure(state=readonly_state)

    def _refresh_file_list(self) -> None:
        self.file_list.delete(0, tk.END)
        for path in self.files:
            self.file_list.insert(tk.END, str(path))
        count = len(self.files)
        if count:
            self.status.set(f"{count} HEIC file{'s' if count != 1 else ''} selected.")
        else:
            self.status.set(self._startup_status())


def main() -> None:
    root = tk.Tk()
    try:
        ttk.Style().theme_use("vista")
    except tk.TclError:
        pass
    HeicConverterApp(root)
    root.mainloop()


if __name__ == "__main__":
    main()
