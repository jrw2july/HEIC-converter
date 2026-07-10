using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace HeicConverter
{
    public class MainForm : Form
    {
        private readonly ListBox fileList;
        private readonly TextBox outputFolderText;
        private readonly ComboBox formatCombo;
        private readonly TextBox renameText;
        private readonly CheckBox mergePdfCheck;
        private readonly ProgressBar progressBar;
        private readonly Label statusLabel;
        private readonly Button addButton;
        private readonly Button removeButton;
        private readonly Button clearButton;
        private readonly Button browseButton;
        private readonly Button openFolderButton;
        private readonly Button convertButton;
        private string lastOutputFolder;

        public MainForm()
        {
            Text = "HEIC Converter";
            MinimumSize = new Size(760, 540);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F);

            var root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(16);
            root.RowCount = 4;
            root.ColumnCount = 1;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(root);

            var title = new Label();
            title.Text = "HEIC Converter";
            title.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            title.AutoSize = true;
            root.Controls.Add(title, 0, 0);

            var filesGroup = new GroupBox();
            filesGroup.Text = "Files";
            filesGroup.Dock = DockStyle.Fill;
            filesGroup.Padding = new Padding(10);
            root.Controls.Add(filesGroup, 0, 1);

            var filesLayout = new TableLayoutPanel();
            filesLayout.Dock = DockStyle.Fill;
            filesLayout.RowCount = 2;
            filesLayout.ColumnCount = 1;
            filesLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            filesLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            filesGroup.Controls.Add(filesLayout);

            fileList = new ListBox();
            fileList.Dock = DockStyle.Fill;
            fileList.SelectionMode = SelectionMode.MultiExtended;
            filesLayout.Controls.Add(fileList, 0, 0);

            var fileButtons = new FlowLayoutPanel();
            fileButtons.Dock = DockStyle.Fill;
            fileButtons.AutoSize = true;
            fileButtons.Padding = new Padding(0, 8, 0, 0);
            filesLayout.Controls.Add(fileButtons, 0, 1);

            addButton = new Button();
            addButton.Text = "Add HEIC Files";
            addButton.AutoSize = true;
            addButton.Click += AddFiles;
            fileButtons.Controls.Add(addButton);

            removeButton = new Button();
            removeButton.Text = "Remove Selected";
            removeButton.AutoSize = true;
            removeButton.Click += RemoveSelected;
            fileButtons.Controls.Add(removeButton);

            clearButton = new Button();
            clearButton.Text = "Clear";
            clearButton.AutoSize = true;
            clearButton.Click += ClearFiles;
            fileButtons.Controls.Add(clearButton);

            var outputGroup = new GroupBox();
            outputGroup.Text = "Output";
            outputGroup.Dock = DockStyle.Fill;
            outputGroup.Padding = new Padding(10);
            root.Controls.Add(outputGroup, 0, 2);

            var outputLayout = new TableLayoutPanel();
            outputLayout.Dock = DockStyle.Fill;
            outputLayout.ColumnCount = 3;
            outputLayout.RowCount = 4;
            outputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80F));
            outputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            outputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            outputGroup.Controls.Add(outputLayout);

            outputLayout.Controls.Add(new Label { Text = "Folder", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
            outputFolderText = new TextBox();
            outputFolderText.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            outputFolderText.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            outputLayout.Controls.Add(outputFolderText, 1, 0);

            browseButton = new Button();
            browseButton.Text = "Browse";
            browseButton.AutoSize = true;
            browseButton.Click += BrowseFolder;
            outputLayout.Controls.Add(browseButton, 2, 0);

            outputLayout.Controls.Add(new Label { Text = "Format", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
            formatCombo = new ComboBox();
            formatCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            formatCombo.Items.AddRange(new object[] { "jpg", "pdf", "gif" });
            formatCombo.SelectedIndex = 0;
            formatCombo.Width = 120;
            outputLayout.Controls.Add(formatCombo, 1, 1);

            outputLayout.Controls.Add(new Label { Text = "Rename", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 2);
            renameText = new TextBox();
            renameText.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            outputLayout.Controls.Add(renameText, 1, 2);
            outputLayout.SetColumnSpan(renameText, 2);

            mergePdfCheck = new CheckBox();
            mergePdfCheck.Text = "Merge selected HEIC files into one PDF";
            mergePdfCheck.AutoSize = true;
            mergePdfCheck.CheckedChanged += MergeChanged;
            outputLayout.Controls.Add(mergePdfCheck, 1, 3);
            outputLayout.SetColumnSpan(mergePdfCheck, 2);

            var footer = new TableLayoutPanel();
            footer.Dock = DockStyle.Fill;
            footer.ColumnCount = 4;
            footer.RowCount = 2;
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.Padding = new Padding(0, 12, 0, 0);
            root.Controls.Add(footer, 0, 3);

            progressBar = new ProgressBar();
            progressBar.Dock = DockStyle.Fill;
            footer.Controls.Add(progressBar, 0, 0);

            openFolderButton = new Button();
            openFolderButton.Text = "Open Output Folder";
            openFolderButton.AutoSize = true;
            openFolderButton.Click += OpenFolder;
            footer.Controls.Add(openFolderButton, 1, 0);

            convertButton = new Button();
            convertButton.Text = "Convert";
            convertButton.AutoSize = true;
            convertButton.Click += ConvertClicked;
            footer.Controls.Add(convertButton, 2, 0);

            statusLabel = new Label();
            statusLabel.Text = Converter.FindHeifConverter() == null
                ? "Ready, but heif-convert was not found."
                : "Ready. Local HEIC decoder found.";
            statusLabel.AutoSize = true;
            footer.Controls.Add(statusLabel, 0, 1);
            footer.SetColumnSpan(statusLabel, 4);
        }

        private void AddFiles(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = "Choose HEIC files";
                dialog.Filter = "HEIC files (*.heic;*.heif)|*.heic;*.heif|All files (*.*)|*.*";
                dialog.Multiselect = true;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    foreach (string file in dialog.FileNames)
                    {
                        if (!fileList.Items.Contains(file))
                        {
                            fileList.Items.Add(file);
                        }
                    }
                    UpdateSelectionStatus();
                }
            }
        }

        private void RemoveSelected(object sender, EventArgs e)
        {
            var selected = fileList.SelectedIndices.Cast<int>().OrderByDescending(i => i).ToList();
            foreach (int index in selected)
            {
                fileList.Items.RemoveAt(index);
            }
            UpdateSelectionStatus();
        }

        private void ClearFiles(object sender, EventArgs e)
        {
            fileList.Items.Clear();
            UpdateSelectionStatus();
        }

        private void BrowseFolder(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Choose output folder";
                dialog.SelectedPath = outputFolderText.Text;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    outputFolderText.Text = dialog.SelectedPath;
                }
            }
        }

        private void OpenFolder(object sender, EventArgs e)
        {
            string folder = !string.IsNullOrWhiteSpace(lastOutputFolder)
                ? lastOutputFolder
                : outputFolderText.Text.Trim();
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
            {
                MessageBox.Show(this, "Choose an output folder first.", "No folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Process.Start("explorer.exe", folder);
        }

        private void MergeChanged(object sender, EventArgs e)
        {
            if (mergePdfCheck.Checked)
            {
                formatCombo.SelectedItem = "pdf";
                formatCombo.Enabled = false;
            }
            else
            {
                formatCombo.Enabled = true;
            }
        }

        private void ConvertClicked(object sender, EventArgs e)
        {
            if (fileList.Items.Count == 0)
            {
                MessageBox.Show(this, "Add at least one HEIC file first.", "No files", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(outputFolderText.Text))
            {
                MessageBox.Show(this, "Choose an output folder.", "No folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var options = new ConversionOptions();
            options.InputFiles = fileList.Items.Cast<string>().ToList();
            options.OutputDir = outputFolderText.Text.Trim();
            options.OutputFormat = Convert.ToString(formatCombo.SelectedItem, CultureInfo.InvariantCulture);
            options.BaseName = renameText.Text;
            options.MergePdf = mergePdfCheck.Checked;
            options.Quality = 95;

            SetBusy(true);
            progressBar.Value = 0;
            statusLabel.Text = "Starting conversion...";

            var worker = new BackgroundWorker();
            worker.WorkerReportsProgress = true;
            worker.DoWork += delegate(object workerSender, DoWorkEventArgs args)
            {
                args.Result = Converter.ConvertFiles(options, (BackgroundWorker)workerSender);
            };
            worker.ProgressChanged += delegate(object workerSender, ProgressChangedEventArgs args)
            {
                progressBar.Value = Math.Max(0, Math.Min(100, args.ProgressPercentage));
                statusLabel.Text = Convert.ToString(args.UserState, CultureInfo.InvariantCulture);
            };
            worker.RunWorkerCompleted += delegate(object workerSender, RunWorkerCompletedEventArgs args)
            {
                SetBusy(false);
                if (args.Error != null)
                {
                    statusLabel.Text = "Conversion failed.";
                    MessageBox.Show(this, args.Error.Message, "Conversion failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                var outputs = (List<string>)args.Result;
                if (outputs.Count > 0)
                {
                    lastOutputFolder = Path.GetDirectoryName(outputs[0]);
                }
                progressBar.Value = 100;
                string label = outputs.Count == 1 ? "file" : "files";
                statusLabel.Text = "Done. Created " + outputs.Count + " " + label + ".";
                MessageBox.Show(this, "Created " + outputs.Count + " " + label + ".", "Conversion complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            worker.RunWorkerAsync();
        }

        private void SetBusy(bool busy)
        {
            bool enabled = !busy;
            addButton.Enabled = enabled;
            removeButton.Enabled = enabled;
            clearButton.Enabled = enabled;
            browseButton.Enabled = enabled;
            openFolderButton.Enabled = enabled;
            convertButton.Enabled = enabled;
            mergePdfCheck.Enabled = enabled;
            formatCombo.Enabled = enabled && !mergePdfCheck.Checked;
        }

        private void UpdateSelectionStatus()
        {
            int count = fileList.Items.Count;
            if (count == 0)
            {
                statusLabel.Text = Converter.FindHeifConverter() == null
                    ? "Ready, but heif-convert was not found."
                    : "Ready. Local HEIC decoder found.";
            }
            else
            {
                statusLabel.Text = count + " HEIC file" + (count == 1 ? "" : "s") + " selected.";
            }
        }
    }

    internal class ConversionOptions
    {
        public List<string> InputFiles;
        public string OutputDir;
        public string OutputFormat;
        public string BaseName;
        public bool MergePdf;
        public int Quality;
    }

    internal static class Converter
    {
        private static readonly Regex InvalidFileNameChars = new Regex("[<>:\"/\\\\|?*\\x00-\\x1f]", RegexOptions.Compiled);

        public static List<string> ConvertFiles(ConversionOptions options, BackgroundWorker worker)
        {
            if (options.InputFiles == null || options.InputFiles.Count == 0)
            {
                throw new InvalidOperationException("Choose at least one HEIC file.");
            }

            Directory.CreateDirectory(options.OutputDir);
            string converter = FindHeifConverter();
            if (converter == null)
            {
                throw new InvalidOperationException("heif-convert.exe was not found. Keep the libheif folder next to the EXE or set HEIF_CONVERT.");
            }

            string outputFormat = (options.OutputFormat ?? "jpg").Trim().ToLowerInvariant();
            if (options.MergePdf)
            {
                outputFormat = "pdf";
            }
            if (outputFormat != "jpg" && outputFormat != "pdf" && outputFormat != "gif")
            {
                throw new InvalidOperationException("Unsupported output format: " + outputFormat);
            }

            foreach (string input in options.InputFiles)
            {
                if (!File.Exists(input))
                {
                    throw new FileNotFoundException("File not found: " + input);
                }
                string extension = Path.GetExtension(input).ToLowerInvariant();
                if (extension != ".heic" && extension != ".heif")
                {
                    throw new InvalidOperationException("Not a HEIC/HEIF file: " + Path.GetFileName(input));
                }
            }

            var outputs = new List<string>();
            string tempDir = Path.Combine(Path.GetTempPath(), "heic-converter-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);

            try
            {
                if (options.MergePdf)
                {
                    var decoded = new List<string>();
                    for (int i = 0; i < options.InputFiles.Count; i++)
                    {
                        string input = options.InputFiles[i];
                        Report(worker, i, options.InputFiles.Count, "Decoding " + Path.GetFileName(input));
                        string decodedJpeg = DecodeToJpeg(input, tempDir, converter, options.Quality, i + 1);
                        decoded.Add(decodedJpeg);
                        Report(worker, i + 1, options.InputFiles.Count, "Decoded " + Path.GetFileName(input));
                    }

                    string mergedName = SanitizeFileName(options.BaseName, "merged_heic") + ".pdf";
                    string output = UniquePath(Path.Combine(options.OutputDir, mergedName));
                    PdfWriter.Write(decoded, output);
                    outputs.Add(output);
                    return outputs;
                }

                for (int i = 0; i < options.InputFiles.Count; i++)
                {
                    string input = options.InputFiles[i];
                    Report(worker, i, options.InputFiles.Count, "Decoding " + Path.GetFileName(input));
                    string decodedJpeg = DecodeToJpeg(input, tempDir, converter, options.Quality, i + 1);
                    string outputName = IndividualOutputName(input, options.BaseName, i + 1, options.InputFiles.Count) + "." + outputFormat;
                    string output = UniquePath(Path.Combine(options.OutputDir, outputName));
                    SaveOutput(decodedJpeg, output, outputFormat);
                    outputs.Add(output);
                    Report(worker, i + 1, options.InputFiles.Count, "Created " + Path.GetFileName(output));
                }

                return outputs;
            }
            finally
            {
                try
                {
                    Directory.Delete(tempDir, true);
                }
                catch
                {
                }
            }
        }

        public static string FindHeifConverter()
        {
            var candidates = new List<string>();
            string env = Environment.GetEnvironmentVariable("HEIF_CONVERT");
            if (!string.IsNullOrWhiteSpace(env))
            {
                candidates.Add(env);
            }

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            candidates.Add(Path.Combine(baseDir, "libheif", "heif-convert.exe"));

            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            candidates.Add(Path.Combine(userProfile, ".cache", "codex-runtimes", "codex-primary-runtime", "dependencies", "native", "libheif", "libheif", "bin", "heif-convert.exe"));

            foreach (string candidate in candidates)
            {
                if (!string.IsNullOrWhiteSpace(candidate) && File.Exists(candidate))
                {
                    return candidate;
                }
            }

            string path = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string folder in path.Split(Path.PathSeparator))
            {
                if (string.IsNullOrWhiteSpace(folder))
                {
                    continue;
                }
                string candidate = Path.Combine(folder.Trim(), "heif-convert.exe");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return null;
        }

        private static string DecodeToJpeg(string input, string tempDir, string converter, int quality, int index)
        {
            string output = Path.Combine(tempDir, "decoded_" + index.ToString("0000", CultureInfo.InvariantCulture) + ".jpg");
            var startInfo = new ProcessStartInfo();
            startInfo.FileName = converter;
            startInfo.Arguments = "-q " + Math.Max(1, Math.Min(100, quality)).ToString(CultureInfo.InvariantCulture) + " " + Quote(input) + " " + Quote(output);
            startInfo.WorkingDirectory = Path.GetDirectoryName(converter);
            startInfo.CreateNoWindow = true;
            startInfo.UseShellExecute = false;
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;

            using (var process = Process.Start(startInfo))
            {
                string stdout = process.StandardOutput.ReadToEnd();
                string stderr = process.StandardError.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0 || !File.Exists(output))
                {
                    string details = !string.IsNullOrWhiteSpace(stderr) ? stderr.Trim() : stdout.Trim();
                    throw new InvalidOperationException("Could not decode " + Path.GetFileName(input) + "." + (details.Length == 0 ? "" : " " + details));
                }
            }

            return output;
        }

        private static void SaveOutput(string decodedJpeg, string output, string format)
        {
            if (format == "jpg")
            {
                File.Copy(decodedJpeg, output, false);
                return;
            }

            if (format == "pdf")
            {
                PdfWriter.Write(new List<string> { decodedJpeg }, output);
                return;
            }

            if (format == "gif")
            {
                using (var image = Image.FromFile(decodedJpeg))
                {
                    image.Save(output, ImageFormat.Gif);
                }
                return;
            }

            throw new InvalidOperationException("Unsupported output format: " + format);
        }

        private static string IndividualOutputName(string input, string baseName, int index, int total)
        {
            if (!string.IsNullOrWhiteSpace(baseName))
            {
                string clean = SanitizeFileName(baseName, "converted");
                return total > 1 ? clean + "_" + index.ToString("00", CultureInfo.InvariantCulture) : clean;
            }

            return SanitizeFileName(Path.GetFileNameWithoutExtension(input), "converted");
        }

        private static string SanitizeFileName(string value, string fallback)
        {
            string clean = InvalidFileNameChars.Replace(value ?? "", "_").Trim().Trim('.');
            clean = Regex.Replace(clean, "\\s+", " ");
            return clean.Length == 0 ? fallback : clean;
        }

        private static string UniquePath(string path)
        {
            if (!File.Exists(path))
            {
                return path;
            }

            string directory = Path.GetDirectoryName(path);
            string stem = Path.GetFileNameWithoutExtension(path);
            string extension = Path.GetExtension(path);
            int index = 2;
            while (true)
            {
                string candidate = Path.Combine(directory, stem + "_" + index.ToString(CultureInfo.InvariantCulture) + extension);
                if (!File.Exists(candidate))
                {
                    return candidate;
                }
                index++;
            }
        }

        private static string Quote(string value)
        {
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }

        private static void Report(BackgroundWorker worker, int current, int total, string message)
        {
            if (worker == null || total <= 0)
            {
                return;
            }
            int percent = (int)Math.Round((current * 100.0) / total);
            worker.ReportProgress(Math.Max(0, Math.Min(100, percent)), message);
        }
    }

    internal sealed class PdfPageImage
    {
        public byte[] Bytes;
        public int Width;
        public int Height;
        public double PageWidth;
        public double PageHeight;
        public double DrawWidth;
        public double DrawHeight;
        public double X;
        public double Y;
    }

    internal static class PdfWriter
    {
        public static void Write(IList<string> jpegPaths, string outputPath)
        {
            var pages = new List<PdfPageImage>();
            foreach (string jpegPath in jpegPaths)
            {
                using (var image = Image.FromFile(jpegPath))
                {
                    var page = new PdfPageImage();
                    page.Bytes = File.ReadAllBytes(jpegPath);
                    page.Width = image.Width;
                    page.Height = image.Height;

                    bool landscape = image.Width > image.Height;
                    page.PageWidth = landscape ? 792.0 : 612.0;
                    page.PageHeight = landscape ? 612.0 : 792.0;
                    double margin = 18.0;
                    double scale = Math.Min((page.PageWidth - margin * 2.0) / image.Width, (page.PageHeight - margin * 2.0) / image.Height);
                    page.DrawWidth = image.Width * scale;
                    page.DrawHeight = image.Height * scale;
                    page.X = (page.PageWidth - page.DrawWidth) / 2.0;
                    page.Y = (page.PageHeight - page.DrawHeight) / 2.0;
                    pages.Add(page);
                }
            }

            if (pages.Count == 0)
            {
                throw new InvalidOperationException("No images were available for the PDF.");
            }

            int totalObjects = 2 + pages.Count * 3;
            long[] offsets = new long[totalObjects + 1];

            using (var stream = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write))
            {
                WriteAscii(stream, "%PDF-1.4\n");

                offsets[1] = stream.Position;
                WriteAscii(stream, "1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");

                offsets[2] = stream.Position;
                var kids = new StringBuilder();
                for (int i = 0; i < pages.Count; i++)
                {
                    kids.Append(3 + i * 3).Append(" 0 R ");
                }
                WriteAscii(stream, "2 0 obj\n<< /Type /Pages /Kids [ " + kids.ToString() + "] /Count " + pages.Count.ToString(CultureInfo.InvariantCulture) + " >>\nendobj\n");

                for (int i = 0; i < pages.Count; i++)
                {
                    PdfPageImage page = pages[i];
                    int pageObj = 3 + i * 3;
                    int contentObj = pageObj + 1;
                    int imageObj = pageObj + 2;
                    string imageName = "Im" + (i + 1).ToString(CultureInfo.InvariantCulture);

                    offsets[pageObj] = stream.Position;
                    WriteAscii(stream,
                        pageObj.ToString(CultureInfo.InvariantCulture) + " 0 obj\n" +
                        "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + F(page.PageWidth) + " " + F(page.PageHeight) + "] " +
                        "/Resources << /XObject << /" + imageName + " " + imageObj.ToString(CultureInfo.InvariantCulture) + " 0 R >> >> " +
                        "/Contents " + contentObj.ToString(CultureInfo.InvariantCulture) + " 0 R >>\nendobj\n");

                    string content = "q\n" + F(page.DrawWidth) + " 0 0 " + F(page.DrawHeight) + " " + F(page.X) + " " + F(page.Y) + " cm\n/" + imageName + " Do\nQ\n";
                    byte[] contentBytes = Encoding.ASCII.GetBytes(content);
                    offsets[contentObj] = stream.Position;
                    WriteAscii(stream, contentObj.ToString(CultureInfo.InvariantCulture) + " 0 obj\n<< /Length " + contentBytes.Length.ToString(CultureInfo.InvariantCulture) + " >>\nstream\n");
                    stream.Write(contentBytes, 0, contentBytes.Length);
                    WriteAscii(stream, "endstream\nendobj\n");

                    offsets[imageObj] = stream.Position;
                    WriteAscii(stream,
                        imageObj.ToString(CultureInfo.InvariantCulture) + " 0 obj\n" +
                        "<< /Type /XObject /Subtype /Image /Width " + page.Width.ToString(CultureInfo.InvariantCulture) +
                        " /Height " + page.Height.ToString(CultureInfo.InvariantCulture) +
                        " /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length " + page.Bytes.Length.ToString(CultureInfo.InvariantCulture) +
                        " >>\nstream\n");
                    stream.Write(page.Bytes, 0, page.Bytes.Length);
                    WriteAscii(stream, "\nendstream\nendobj\n");
                }

                long xref = stream.Position;
                WriteAscii(stream, "xref\n0 " + (totalObjects + 1).ToString(CultureInfo.InvariantCulture) + "\n");
                WriteAscii(stream, "0000000000 65535 f \n");
                for (int i = 1; i <= totalObjects; i++)
                {
                    WriteAscii(stream, offsets[i].ToString("0000000000", CultureInfo.InvariantCulture) + " 00000 n \n");
                }

                WriteAscii(stream,
                    "trailer\n<< /Size " + (totalObjects + 1).ToString(CultureInfo.InvariantCulture) + " /Root 1 0 R >>\n" +
                    "startxref\n" + xref.ToString(CultureInfo.InvariantCulture) + "\n%%EOF\n");
            }
        }

        private static string F(double value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static void WriteAscii(Stream stream, string text)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(text);
            stream.Write(bytes, 0, bytes.Length);
        }
    }

    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args != null && args.Length > 0)
            {
                return RunCommandLine(args);
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }

        private static int RunCommandLine(string[] args)
        {
            try
            {
                var options = new ConversionOptions();
                options.InputFiles = new List<string>();
                options.OutputDir = Environment.CurrentDirectory;
                options.OutputFormat = "jpg";
                options.BaseName = "";
                options.MergePdf = false;
                options.Quality = 95;

                for (int i = 0; i < args.Length; i++)
                {
                    string arg = args[i];
                    if (arg == "--format" && i + 1 < args.Length)
                    {
                        options.OutputFormat = args[++i];
                    }
                    else if (arg == "--out" && i + 1 < args.Length)
                    {
                        options.OutputDir = args[++i];
                    }
                    else if (arg == "--name" && i + 1 < args.Length)
                    {
                        options.BaseName = args[++i];
                    }
                    else if (arg == "--merge")
                    {
                        options.MergePdf = true;
                    }
                    else if (arg == "--quality" && i + 1 < args.Length)
                    {
                        options.Quality = int.Parse(args[++i], CultureInfo.InvariantCulture);
                    }
                    else if (arg == "--convert")
                    {
                    }
                    else
                    {
                        options.InputFiles.Add(arg);
                    }
                }

                Converter.ConvertFiles(options, null);
                return 0;
            }
            catch
            {
                return 1;
            }
        }
    }
}
