from __future__ import annotations

import os
import sys
import threading
import time
import tkinter as tk
import tkinter.font as tkfont
import webbrowser
from pathlib import Path
from tkinter import filedialog, messagebox, ttk

from heic_converter import ConversionError, convert_files, find_heif_converter

try:
    from tkinterdnd2 import DND_FILES, TkinterDnD
except ImportError:  # pragma: no cover - optional UI dependency
    DND_FILES = ""
    TkinterDnD = None


class ToolTip:
    def __init__(self, widget: tk.Widget, text: str) -> None:
        self.widget = widget
        self.text = text
        self.tip: tk.Toplevel | None = None
        widget.bind("<Enter>", self.show)
        widget.bind("<Leave>", self.hide)

    def show(self, _event: tk.Event | None = None) -> None:
        if self.tip:
            return
        x = self.widget.winfo_rootx() + 20
        y = self.widget.winfo_rooty() + self.widget.winfo_height() + 4
        self.tip = tk.Toplevel(self.widget)
        self.tip.wm_overrideredirect(True)
        self.tip.wm_geometry(f"+{x}+{y}")
        label = ttk.Label(self.tip, text=self.text, padding=(6, 3), relief=tk.SOLID)
        label.pack()

    def hide(self, _event: tk.Event | None = None) -> None:
        if self.tip:
            self.tip.destroy()
            self.tip = None

    def set_text(self, text: str) -> None:
        self.text = text


class HeicConverterApp:
    NAVY = "#24384A"
    BLUE = "#4380D8"
    INK = "#152B42"
    PAPER = "#FFFFFF"
    SOFT_BLUE = "#EAF2FF"

    def __init__(self, root: tk.Tk) -> None:
        self.root = root
        self.root.title("HEIC Converter")
        self.root.minsize(900, 650)
        try:
            self.root.iconbitmap(default=str(self._resource_path("HEIC-Converter.ico")))
        except tk.TclError:
            pass

        self.files: list[Path] = []
        self.checked_files: set[Path] = set()
        self.failed_files: set[Path] = set()
        self.last_output_dir: Path | None = None
        self.last_log_path: Path | None = None
        self.output_dir = tk.StringVar(value=str(Path.home() / "Downloads"))
        self.output_format = tk.StringVar(value="jpg")
        self.base_name = tk.StringVar()
        self.merge_pdf = tk.BooleanVar(value=False)
        self.open_when_done = tk.BooleanVar(value=False)
        self.logging_enabled = tk.BooleanVar(value=True)
        self.select_all_files = tk.BooleanVar(value=False)
        self.status = tk.StringVar(value=self._startup_status())
        self.conversion_started_at: float | None = None
        self.failure_icon = self._make_failure_icon()

        self._build_ui()
        self._toggle_merge_mode()
        self._size_window_to_content()

    @staticmethod
    def _resource_path(name: str) -> Path:
        base = Path(getattr(sys, "_MEIPASS", Path(__file__).resolve().parent))
        return base / name

    def _size_window_to_content(self) -> None:
        self.root.update_idletasks()
        width = max(900, self.root.winfo_reqwidth())
        height = max(650, self.root.winfo_reqheight())
        width = min(width, self.root.winfo_screenwidth() - 80)
        height = min(height, self.root.winfo_screenheight() - 80)
        self.root.geometry(f"{width}x{height}")

    def _build_ui(self) -> None:
        self.root.columnconfigure(0, weight=1)
        self.root.rowconfigure(0, weight=1)
        self.root.rowconfigure(1, weight=0)
        # Header intentionally disabled at the user's request.
        # header = tk.Frame(self.root, bg="#000000", height=54)

        main = ttk.Frame(self.root, padding=22, style="App.TFrame")
        main.grid(row=0, column=0, sticky="nsew")
        main.columnconfigure(0, weight=1)
        main.columnconfigure(1, weight=0, minsize=320)
        main.rowconfigure(0, weight=1)

        controls = ttk.Frame(main, style="App.TFrame")
        controls.grid(row=0, column=1, sticky="nsew", padx=(16, 0))
        controls.columnconfigure(0, weight=1)
        controls.rowconfigure(4, weight=1)
        # self.clear_button = ttk.Button(file_buttons, text="Clear", command=self.clear_files)
        # self.clear_button.grid(row=2, column=0, sticky="ew", pady=(8, 0))

        options = ttk.LabelFrame(controls, text="Output Options", padding=12, style="App.TLabelframe")
        options.grid(row=0, column=0, sticky="ew")
        options.columnconfigure(0, weight=1)
        options.columnconfigure(1, weight=1)
        options.columnconfigure(2, weight=0)

        self.filename_label = ttk.Label(options, text="Filename (optional)")
        self.filename_label.grid(row=0, column=0, sticky="w")
        self.filename_tooltip = ToolTip(self.filename_label, self._filename_tooltip_text())
        ttk.Entry(options, textvariable=self.base_name).grid(row=1, column=0, sticky="ew", pady=(4, 0))

        ttk.Label(options, text="Folder").grid(row=2, column=0, sticky="w", pady=(10, 0))
        ttk.Entry(options, textvariable=self.output_dir).grid(row=3, column=0, sticky="ew", pady=(4, 0))
        self.browse_button = ttk.Button(options, text="\U0001F4C2  Select Folder", width=15, command=self.choose_output_dir, style="TextAction.TButton")
        self.browse_button.grid(row=4, column=0, columnspan=3, sticky="ew", pady=(6, 0))
        ToolTip(self.browse_button, "Choose output folder")

        # self.open_button = ttk.Button(options, text="Open", command=self.open_output_folder)

        self.format_menu = ttk.Combobox(
            options,
            textvariable=self.output_format,
            values=("jpg", "pdf", "gif"),
            state="readonly",
            width=12,
        )
        self.format_menu.bind("<<ComboboxSelected>>", self._format_changed)

        self.merge_check = ttk.Checkbutton(
            options,
            text="Merge checked HEIC/HEIF files into one PDF",
            variable=self.merge_pdf,
            command=self._toggle_merge_mode,
        )
        self.merge_check.grid(row=5, column=0, columnspan=3, sticky="w", pady=(8, 0))

        ttk.Label(options, text="Format").grid(row=6, column=0, sticky="w", pady=(10, 0))
        self.format_menu.grid(row=6, column=1, columnspan=2, sticky="ew", padx=(10, 0), pady=(10, 0))

        self.open_done_check = ttk.Checkbutton(options, text="Open folder when done", variable=self.open_when_done)
        self.open_done_check.grid(row=7, column=0, columnspan=3, sticky="w", pady=(10, 0))

        self.logging_check = ttk.Checkbutton(options, text="Create run log", variable=self.logging_enabled)
        self.logging_check.grid(row=8, column=0, columnspan=3, sticky="w", pady=(6, 0))
        ToolTip(self.logging_check, "Create a log file in the output folder")

        self.progress_section = ttk.LabelFrame(controls, text="Status", padding=12, style="App.TLabelframe")
        self.progress_section.grid(row=1, column=0, sticky="ew", pady=(12, 0))
        self.progress_section.columnconfigure(0, weight=1)

        self.progress = ttk.Progressbar(self.progress_section, mode="determinate")
        self.progress.grid(row=0, column=0, sticky="ew")
        ttk.Label(self.progress_section, textvariable=self.status, wraplength=280).grid(
            row=1, column=0, sticky="ew", pady=(6, 0)
        )
        self.logs_button = ttk.Button(self.progress_section, text="See log file", command=self.open_latest_log, style="Outline.TButton")
        self.logs_button.grid(row=2, column=0, sticky="w", pady=(8, 0))
        self.logs_button.grid_remove()
        ToolTip(self.logs_button, "See latest log file")

        self.convert_button = ttk.Button(controls, text="Start", width=8, command=self.start_conversion, style="TextAction.TButton")
        self.convert_button.grid(row=2, column=0, sticky="e", pady=(12, 0))
        ToolTip(self.convert_button, "Start")

        powered_footer = tk.Frame(self.root, bg="#FFFFFF")
        powered_footer.grid(row=1, column=0, sticky="ew")
        powered_footer.columnconfigure(0, weight=1)
        powered_footer.columnconfigure(1, weight=0)
        powered_content = tk.Frame(powered_footer, bg="#FFFFFF")
        powered_content.grid(row=0, column=0)
        tk.Label(powered_content, text="HEIC Converter [Build 2026.07.10]", bg="#FFFFFF", fg=self.BLUE, font=("Segoe UI", 9)).pack(side=tk.LEFT)
        about_overlay = tk.Frame(powered_content, bg="#FFFFFF", width=16, height=16, cursor="hand2")
        about_overlay.pack(side=tk.LEFT)
        about_overlay.pack_propagate(False)
        about_base = tk.Label(about_overlay, text="\ue9ce", bg="#FFFFFF", fg=self.BLUE, font=("Segoe Fluent Icons", 9), cursor="hand2")
        about_top = tk.Label(about_overlay, text="\ue9ce", bg="#FFFFFF", fg="#FFFFFF", font=("Segoe Fluent Icons", 9), cursor="hand2")
        about_base.place(x=0, y=0)
        about_top.place(x=0, y=0)
        for widget in (about_overlay, about_base, about_top):
            widget.bind("<Button-1>", lambda _event: self._open_product_page())
        tk.Label(powered_content, text="Powered by ", bg="#FFFFFF", fg=self.INK, font=("Segoe UI", 8)).pack(side=tk.LEFT)
        company_link = tk.Label(powered_content, text="559 SOLUTIONS", bg="#000000", fg="#FFFFFF", font=("Segoe UI", 8, "bold"), padx=4, pady=2, cursor="hand2")
        company_link.pack(side=tk.LEFT)
        company_link.bind("<Button-1>", lambda _event: webbrowser.open("https://559solutions.com"))

        self.file_frame = ttk.LabelFrame(main, text="Selected files", padding=12, style="App.TLabelframe")
        self.file_frame.grid(row=0, column=0, sticky="nsew")
        self.file_frame.columnconfigure(0, weight=1)
        self.file_frame.rowconfigure(0, weight=1)

        self.list_wrap = ttk.Frame(self.file_frame, style="App.TFrame")
        self.list_wrap.grid(row=0, column=0, sticky="nsew")
        self.list_wrap.columnconfigure(0, weight=1)
        self.list_wrap.rowconfigure(1, weight=1)

        selection_bar = ttk.Frame(self.list_wrap, style="App.TFrame")
        selection_bar.grid(row=0, column=0, sticky="ew", pady=(0, 6))
        selection_bar.columnconfigure(1, weight=1)

        self.select_all_check = ttk.Checkbutton(
            selection_bar,
            text="Select all",
            variable=self.select_all_files,
            command=self._toggle_select_all,
        )
        self.select_all_check.grid(row=0, column=0, sticky="w")
        self.add_button = ttk.Button(
            selection_bar,
            text="+  Add Files",
            width=11,
            command=self.add_files,
            style="TextAction.TButton",
        )
        self.add_button.grid(row=0, column=1, sticky="e", padx=(0, 6))
        ToolTip(self.add_button, "Add HEIC/HEIF files")
        self.remove_button = ttk.Button(
            selection_bar,
            text="Delete",
            width=8,
            command=self.remove_selected,
            style="DangerTextAction.TButton",
        )
        self.remove_button.grid(row=0, column=2, sticky="e")
        self.remove_button.grid_remove()
        ToolTip(self.remove_button, "Remove checked files")

        self.file_list = ttk.Treeview(
            self.list_wrap,
            columns=("checked", "file"),
            show="tree headings",
            selectmode="none",
            height=10,
        )
        self.file_list.heading("#0", text="")
        self.file_list.column("#0", width=24, stretch=False, anchor=tk.CENTER)
        self.file_list.heading("checked", text="")
        self.file_list.heading("file", text="Drop HEIC or HEIF files here, or add them below")
        self.file_list.column("checked", width=34, stretch=False, anchor=tk.CENTER)
        self.file_list.column("file", width=560, stretch=True)
        self.file_list.grid(row=1, column=0, sticky="nsew")
        self.file_list.bind("<ButtonRelease-1>", self._toggle_file_check)
        scrollbar = ttk.Scrollbar(self.list_wrap, orient=tk.VERTICAL, command=self.file_list.yview)
        scrollbar.grid(row=1, column=1, sticky="ns")
        self.file_list.configure(yscrollcommand=scrollbar.set)
        self._enable_drag_drop()
        self.root.update_idletasks()
        self.welcome_window = tk.Toplevel(self.root)
        self.welcome_window.title("HEIC Converter")
        self.welcome_window.transient(self.root)
        self.welcome_window.grab_set()
        self.welcome_window.geometry(
            f"{self.root.winfo_width()}x{self.root.winfo_height()}+{self.root.winfo_rootx()}+{self.root.winfo_rooty()}"
        )
        self.welcome_frame = ttk.Frame(self.welcome_window, style="App.TFrame")
        self.welcome_frame.pack(fill=tk.BOTH, expand=True)
        self.welcome_frame.columnconfigure(0, weight=1)
        self.welcome_frame.rowconfigure(0, weight=1)
        welcome_content = ttk.Frame(self.welcome_frame, style="App.TFrame")
        welcome_content.grid(row=0, column=0)
        ttk.Label(welcome_content, text="HEIC Converter", style="WelcomeTitle.TLabel").pack(pady=(0, 18))
        self.welcome_image = tk.PhotoImage(file=str(self._resource_path("HEIC-Converter-icon-512.png"))).subsample(3, 3)
        ttk.Label(welcome_content, image=self.welcome_image, style="App.TLabel").pack(pady=(0, 18))
        ttk.Label(welcome_content, text="559 SOLUTIONS", style="Brand.TLabel").pack(pady=(8, 0))
        ttk.Label(welcome_content, text="© 2026 559 SOLUTIONS\nAll rights reserved.", style="Body.TLabel", justify=tk.CENTER).pack(pady=(8, 0))
        begin_button = ttk.Button(welcome_content, text="Click here to begin", command=self._dismiss_welcome, style="TextAction.TButton")
        begin_button.pack(pady=(84, 8))
        self.dont_show_welcome = tk.BooleanVar(value=False)
        ttk.Checkbutton(welcome_content, text="Don't show this again", variable=self.dont_show_welcome, command=self._save_welcome_preference).pack()
        self.welcome_frame.bind("<Button-1>", self._dismiss_welcome)
        self.root.bind_all("<Button-1>", self._dismiss_welcome, add="+")
        if not self._should_show_welcome():
            self.welcome_window.grab_release()
            self.welcome_window.withdraw()

        self._update_action_states()

    def _startup_status(self) -> str:
        converter = find_heif_converter()
        if converter:
            return "Ready. Local HEIC decoder found."
        return "Ready, but heif-convert was not found."

    def add_files(self) -> None:
        selected = filedialog.askopenfilenames(
            title="Choose HEIC/HEIF files",
            filetypes=(("HEIC/HEIF files", "*.heic *.heif"), ("All files", "*.*")),
        )
        self._add_paths(selected)

    def _add_paths(self, paths: tuple[str, ...] | list[str]) -> None:
        added = False
        invalid: list[str] = []
        for file_name in paths:
            path = Path(file_name)
            if path.is_file() and path.suffix.lower() in {".heic", ".heif"}:
                if path in self.files:
                    continue
                self.files.append(path)
                self.checked_files.add(path)
                self.failed_files.discard(path)
                added = True
            else:
                invalid.append(str(path))
        if invalid:
            messagebox.showerror(
                "Invalid file",
                "Only HEIC and HEIF files can be added.\n\n" + "\n".join(invalid),
            )
        if not added and paths and not invalid:
            self.status.set("Drop or choose HEIC/HEIF files.")
        self._refresh_file_list()

    def remove_selected(self) -> None:
        if not self.checked_files:
            messagebox.showwarning("No files selected", "Check one or more files to remove.")
            return
        self.files = [path for path in self.files if path not in self.checked_files]
        self.checked_files.clear()
        self.failed_files.intersection_update(self.files)
        self._refresh_file_list()

    # def clear_files(self) -> None:
    #     self.files.clear()
    #     self.checked_files.clear()
    #     self._refresh_file_list()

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

    def open_log_folder(self) -> None:
        output_dir_text = self.output_dir.get().strip()
        if not output_dir_text:
            messagebox.showwarning("No folder", "Choose an output folder first.")
            return
        folder = Path(output_dir_text).expanduser()
        if not folder.exists():
            messagebox.showwarning("Folder not found", "The output folder does not exist yet.")
            return
        os.startfile(str(folder))

    def open_latest_log(self) -> None:
        if not self.last_log_path or not self.last_log_path.exists():
            messagebox.showinfo("No log file", "No log file is available for this run.")
            return
        webbrowser.open(self.last_log_path.as_uri())

    def _dismiss_welcome(self, _event: tk.Event | None = None) -> None:
        if hasattr(self, "welcome_window") and self.welcome_window.winfo_exists():
            self.welcome_window.grab_release()
            self.welcome_window.destroy()
            self.file_frame.configure(text="Selected files")

    @staticmethod
    def _welcome_preference_path() -> Path:
        return Path(os.environ.get("LOCALAPPDATA", Path.home())) / "559Solutions" / "HEICConverter" / "welcome-disabled.txt"

    def _should_show_welcome(self) -> bool:
        return not self._welcome_preference_path().exists()

    def _save_welcome_preference(self) -> None:
        path = self._welcome_preference_path()
        if self.dont_show_welcome.get():
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text("disabled", encoding="utf-8")
        elif path.exists():
            path.unlink()

    @staticmethod
    def _open_product_page() -> None:
        webbrowser.open("https://www.fivefive9.com/heic-converter")

    def start_conversion(self) -> None:
        checked_files = [path for path in self.files if path in self.checked_files]
        if not checked_files:
            messagebox.showwarning("No files checked", "Check at least one HEIC/HEIF file first.")
            return
        output_dir_text = self.output_dir.get().strip()
        if not output_dir_text:
            messagebox.showwarning("No folder", "Choose an output folder.")
            return
        output_dir = Path(output_dir_text).expanduser()

        self._set_busy(True)
        self.progress.configure(maximum=max(len(checked_files), 1), value=0)
        self.failed_files.clear()
        self.conversion_started_at = time.monotonic()
        # The Status section label is intentionally static.
        # self.progress_section.configure(text="Progress")
        self.status.set("Starting conversion...")

        worker = threading.Thread(
            target=self._convert_worker,
            args=(
                checked_files,
                output_dir,
                self.output_format.get(),
                self.base_name.get(),
                self.merge_pdf.get(),
                self.logging_enabled.get(),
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
        logging_enabled: bool,
    ) -> None:
        def progress(current: int, total: int, message: str) -> None:
            self.root.after(0, self._update_progress, current, total, message)

        def item_done(input_path: Path, _output_path: Path | None, error: str | None) -> None:
            if error:
                self.root.after(0, self._mark_file_failed, input_path, error)

        try:
            outputs = convert_files(
                files,
                output_dir,
                output_format,
                base_name=base_name,
                merge_pdf=merge_pdf,
                progress=progress,
                continue_on_error=True,
                item_done=item_done,
                logging_enabled=logging_enabled,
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
        self.last_log_path = self._latest_log_path() if self.logging_enabled.get() else None
        if self.last_log_path:
            self.logs_button.grid()
        else:
            self.logs_button.grid_remove()
        label = "file" if len(outputs) == 1 else "files"
        # self.progress_section.configure(text=f"Done - {len(outputs)} {label} generated")
        self.status.set(f"Done. Created {len(outputs)} {label}.")
        messagebox.showinfo("Conversion complete", f"Created {len(outputs)} {label}.")
        if self.open_when_done.get():
            self.open_output_folder()

    def _conversion_failed(self, message: str) -> None:
        self._set_busy(False)
        # self.progress_section.configure(text="Done - 0 files generated")
        self.status.set("Conversion failed.")
        messagebox.showerror("Conversion failed", message)

    def _latest_log_path(self) -> Path | None:
        output_dir = Path(self.output_dir.get()).expanduser()
        if not output_dir.is_dir():
            return None
        logs = list(output_dir.glob("conv_run_*.log"))
        return max(logs, key=lambda path: path.stat().st_mtime) if logs else None

    def _mark_file_failed(self, input_path: Path, message: str) -> None:
        self.failed_files.add(input_path)
        self._refresh_file_list()
        self.status.set(message)

    def _update_progress(self, current: int, total: int, message: str) -> None:
        self.progress.configure(maximum=max(total, 1), value=current)
        percent = 0 if total <= 0 else int(round((current / total) * 100))
        self.status.set(f"{percent}% done. ETA {self._format_eta(current, total)}. {message}")

    def _format_eta(self, current: int, total: int) -> str:
        if not self.conversion_started_at or current <= 0 or total <= 0:
            return "calculating"
        elapsed = max(time.monotonic() - self.conversion_started_at, 0.0)
        remaining = max(total - current, 0)
        seconds = int(round((elapsed / current) * remaining))
        if seconds <= 0:
            return "less than 1 sec"
        minutes, seconds = divmod(seconds, 60)
        if minutes:
            return f"{minutes} min {seconds:02d} sec"
        return f"{seconds} sec"

    def _toggle_merge_mode(self) -> None:
        if self.merge_pdf.get():
            self.output_format.set("pdf")
            self.format_menu.configure(state="disabled")
        else:
            self.format_menu.configure(state="readonly")
        self._sync_option_conflicts()
        self._update_action_states()

    def _format_changed(self, _event: tk.Event | None = None) -> None:
        self._sync_option_conflicts()

    def _sync_option_conflicts(self) -> None:
        if self.merge_pdf.get() and self.output_format.get() != "pdf":
            self.output_format.set("pdf")
        self.filename_tooltip.set_text(self._filename_tooltip_text())

    def _filename_tooltip_text(self) -> str:
        extension = self.output_format.get() or "jpg"
        return f"Existing file name will be used, with the .{extension} extension."

    def _set_busy(self, busy: bool) -> None:
        self.busy = busy
        state = "disabled" if busy else "normal"
        readonly_state = "disabled" if busy or self.merge_pdf.get() else "readonly"
        for button in (
            self.add_button,
            self.remove_button,
            # self.clear_button,
            self.browse_button,
            # self.open_button,
            self.merge_check,
            self.open_done_check,
            self.logging_check,
            self.select_all_check,
        ):
            button.configure(state=state)
        self.format_menu.configure(state=readonly_state)
        self._update_action_states()

    def _update_action_states(self) -> None:
        if not hasattr(self, "convert_button"):
            return
        has_checked = bool(self.checked_files)
        busy = getattr(self, "busy", False)
        self.convert_button.configure(state="normal" if has_checked and not busy else "disabled")
        self.remove_button.configure(state="normal" if has_checked and not busy else "disabled")
        if has_checked and not busy:
            self.remove_button.grid()
        else:
            self.remove_button.grid_remove()

    def _refresh_file_list(self) -> None:
        self.file_list.delete(*self.file_list.get_children())
        self.checked_files.intersection_update(self.files)
        self.failed_files.intersection_update(self.files)
        for path in self.files:
            checked = "X" if path in self.failed_files else ("[x]" if path in self.checked_files else "[ ]")
            image = self.failure_icon if path in self.failed_files else ""
            tags = ("failed",) if path in self.failed_files else ()
            self.file_list.insert("", tk.END, iid=str(path), image=image, values=(checked, str(path)), tags=tags)
        self.file_list.tag_configure("failed", foreground="#b00020")
        self.select_all_files.set(bool(self.files) and len(self.checked_files) == len(self.files))
        count = len(self.files)
        if count:
            checked_count = len(self.checked_files)
            self.status.set(
                f"{count} HEIC/HEIF file{'s' if count != 1 else ''} added. "
                f"{checked_count} checked for conversion."
            )
        else:
            self.status.set(self._startup_status())
        self._update_action_states()

    def _toggle_file_check(self, event: tk.Event) -> None:
        row_id = self.file_list.identify_row(event.y)
        column = self.file_list.identify_column(event.x)
        if not row_id or column != "#1":
            return
        path = Path(row_id)
        if path in self.checked_files:
            self.checked_files.remove(path)
        else:
            self.checked_files.add(path)
        self._refresh_file_list()

    def _toggle_select_all(self) -> None:
        if self.select_all_files.get():
            self.checked_files = set(self.files)
        else:
            self.checked_files.clear()
        self._refresh_file_list()

    def _enable_drag_drop(self) -> None:
        if not DND_FILES or not hasattr(self.file_list, "drop_target_register"):
            self.status.set("Ready. Drag and drop requires TkDND; file picker is available.")
            return
        try:
            for target in (self.root, self.file_list):
                target.drop_target_register(DND_FILES)
                target.dnd_bind("<<Drop>>", self._handle_drop)
        except tk.TclError:
            self.status.set("Ready. Drag and drop is unavailable; file picker is available.")

    def _handle_drop(self, event: tk.Event) -> str:
        files = self.root.tk.splitlist(event.data)
        self._add_paths(list(files))
        return "break"

    def _make_failure_icon(self) -> tk.PhotoImage:
        image = tk.PhotoImage(width=14, height=14)
        red = "#b00020"
        for i in range(14):
            image.put(red, (i, i))
            image.put(red, (13 - i, i))
            if i + 1 < 14:
                image.put(red, (i + 1, i))
                image.put(red, (12 - i, i))
        return image


def main() -> None:
    root = TkinterDnD.Tk() if TkinterDnD else tk.Tk()
    try:
        style = ttk.Style()
        style.theme_use("clam")
        font = "Poppins" if "Poppins" in tkfont.families() else "Segoe UI"
        root.configure(bg=HeicConverterApp.PAPER)
        style.configure("App.TFrame", background=HeicConverterApp.PAPER)
        style.configure("TLabel", background=HeicConverterApp.PAPER, foreground=HeicConverterApp.INK, font=(font, 10))
        style.configure("Brand.TLabel", foreground=HeicConverterApp.BLUE, font=(font, 11, "bold"))
        style.configure("Title.TLabel", foreground=HeicConverterApp.NAVY, font=(font, 20, "bold"))
        style.configure("Body.TLabel", foreground=HeicConverterApp.INK, font=(font, 10))
        style.configure("Hint.TLabel", foreground=HeicConverterApp.BLUE, font=(font, 9, "italic"))
        style.configure("Link.TLabel", foreground=HeicConverterApp.BLUE, font=(font, 9, "underline"))
        style.configure("WelcomeTitle.TLabel", foreground=HeicConverterApp.NAVY, font=(font, 22, "bold"))
        style.configure("Build.TLabel", foreground=HeicConverterApp.BLUE, font=(font, 5))
        style.configure("App.TLabelframe", background=HeicConverterApp.PAPER, bordercolor=HeicConverterApp.NAVY, relief="solid")
        style.configure("App.TLabelframe.Label", background=HeicConverterApp.PAPER, foreground=HeicConverterApp.NAVY, font=(font, 10, "bold"))
        style.configure("Accent.TButton", background=HeicConverterApp.BLUE, foreground="white", bordercolor="#2E64AB", borderwidth=2, relief="raised", padding=(12, 8), font=(font, 10, "bold"))
        style.map("Accent.TButton", background=[("active", "#306BBC"), ("pressed", "#24528F"), ("disabled", "#AFC8ED")], relief=[("pressed", "sunken")])
        style.configure("Outline.TButton", background="#F8FAFC", foreground=HeicConverterApp.NAVY, bordercolor=HeicConverterApp.NAVY, borderwidth=2, relief="raised", padding=(12, 8), font=(font, 10, "bold"))
        style.map("Outline.TButton", background=[("active", HeicConverterApp.SOFT_BLUE), ("pressed", "#D9E7FB")], relief=[("pressed", "sunken")])
        style.configure("IconAccent.TButton", background=HeicConverterApp.BLUE, foreground="white", bordercolor="#2E64AB", borderwidth=2, relief="raised", padding=(12, 8), font=("Segoe MDL2 Assets", 18))
        style.map("IconAccent.TButton", background=[("active", "#306BBC"), ("pressed", "#24528F"), ("disabled", "#AFC8ED")], relief=[("pressed", "sunken")])
        style.configure("IconOutline.TButton", background="#F8FAFC", foreground=HeicConverterApp.NAVY, bordercolor=HeicConverterApp.NAVY, borderwidth=2, relief="raised", padding=(12, 8), font=("Segoe MDL2 Assets", 17))
        style.map("IconOutline.TButton", background=[("active", HeicConverterApp.SOFT_BLUE), ("pressed", "#D9E7FB")], relief=[("pressed", "sunken")])
        style.configure("Danger.TButton", background="#FFF7F7", foreground="#B42318", bordercolor="#B42318", borderwidth=2, relief="raised", padding=(12, 8), font=("Segoe MDL2 Assets", 17))
        style.map("Danger.TButton", background=[("active", "#FDECEC"), ("pressed", "#F7D0D0")], relief=[("pressed", "sunken")])
        style.configure("TextAction.TButton", background="#F8FCFC", foreground=HeicConverterApp.NAVY, bordercolor="#A6C4CD", borderwidth=1, relief="raised", padding=(8, 5), font=(font, 9))
        style.map("TextAction.TButton", background=[("active", "#EFF7F8"), ("pressed", "#DEEFF1")], relief=[("pressed", "sunken")])
        style.configure("DangerTextAction.TButton", background="#FFF9F9", foreground="#B42318", bordercolor="#B94B41", borderwidth=1, relief="raised", padding=(8, 5), font=(font, 9))
        style.map("DangerTextAction.TButton", background=[("active", "#FDECEC"), ("pressed", "#F7D0D0")], relief=[("pressed", "sunken")])
        style.configure("Help.TButton", background="#EFF7F8", foreground="#668285", borderwidth=0, relief="flat", padding=(1, 1), font=("Segoe MDL2 Assets", 10))
        style.map("Help.TButton", background=[("active", "#DEEFF1"), ("pressed", "#CFE3E6")])
        style.configure("TEntry", fieldbackground="white", foreground=HeicConverterApp.INK, padding=5)
        style.configure("TCombobox", fieldbackground="white", foreground=HeicConverterApp.INK, padding=4)
        style.configure("TCheckbutton", background=HeicConverterApp.PAPER, foreground=HeicConverterApp.INK, font=(font, 10))
        style.configure("Treeview", background="white", fieldbackground="white", foreground=HeicConverterApp.INK, rowheight=28, font=(font, 10))
        style.configure("Treeview.Heading", background=HeicConverterApp.NAVY, foreground="white", font=(font, 10, "bold"))
        style.map("Treeview", background=[("selected", HeicConverterApp.SOFT_BLUE)], foreground=[("selected", HeicConverterApp.INK)])
        style.configure("Horizontal.TProgressbar", troughcolor="#DCE6F3", background=HeicConverterApp.BLUE, bordercolor="#DCE6F3")
    except tk.TclError:
        pass
    HeicConverterApp(root)
    root.mainloop()


if __name__ == "__main__":
    main()
