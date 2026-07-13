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
using System.Runtime.InteropServices;
using System.Reflection;

[assembly: AssemblyTitle("HEIC Converter")]
[assembly: AssemblyDescription("Convert HEIC and HEIF images to JPG, PDF, or GIF.")]
[assembly: AssemblyCompany("559 Solutions")]
[assembly: AssemblyProduct("HEIC Converter")]
[assembly: AssemblyCopyright("Copyright 2026 559 Solutions")]
[assembly: AssemblyVersion("2026.7.10.0")]
[assembly: AssemblyFileVersion("2026.7.10.0")]
[assembly: AssemblyInformationalVersion("2026.07.10")]

namespace HeicConverter
{
    public class MainForm : Form
    {
        private static readonly Color Navy = Color.FromArgb(36, 56, 74);
        private static readonly Color Blue = Color.FromArgb(67, 128, 216);
        private static readonly Color Ink = Color.FromArgb(21, 43, 66);
        private static readonly Color SoftBlue = Color.FromArgb(234, 242, 255);
        private readonly CheckedListBox fileList;
        private readonly CheckBox selectAllCheck;
        private readonly TextBox outputFolderText;
        private readonly ComboBox formatCombo;
        private readonly TextBox renameText;
        private readonly Label filenameLabel;
        private readonly CheckBox mergePdfCheck;
        private readonly ProgressBar progressBar;
        private readonly Label statusLabel;
        private readonly GroupBox progressGroup;
        private readonly Button addButton;
        private readonly Button removeButton;
        // private readonly Button clearButton;
        private readonly Button browseButton;
        // private readonly Button openFolderButton;
        private readonly Button convertButton;
        private readonly CheckBox openWhenDoneCheck;
        private readonly CheckBox loggingCheck;
        private readonly Button logsButton;
        private readonly Panel welcomePanel;
        private readonly Panel welcomeContent;
        private readonly GroupBox selectedFilesGroup;
        private readonly CheckBox dontShowWelcomeCheck;
        private readonly ToolTip filenameToolTip;
        private readonly HashSet<string> failedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private string lastOutputFolder;
        private string lastLogPath;
        private DateTime conversionStartedAt;

        public MainForm()
        {
            Text = "HEIC Converter";
            MinimumSize = new Size(940, 680);
            ClientSize = new Size(980, 700);
            StartPosition = FormStartPosition.CenterScreen;
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            BackColor = Color.White;
            ForeColor = Ink;
            Font = new Font(PreferredFontFamily(), 9F);

            // Header intentionally disabled at the user's request.
            // var header = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = Color.Black };

            var root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(22);
            root.RowCount = 1;
            root.ColumnCount = 2;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 330F));
            Controls.Add(root);
            var toolTip = new ToolTip();

            var leftPanel = new TableLayoutPanel();
            leftPanel.Dock = DockStyle.Fill;
            leftPanel.RowCount = 3;
            leftPanel.ColumnCount = 1;
            leftPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            leftPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            leftPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            leftPanel.Padding = new Padding(0, 0, 16, 0);
            root.Controls.Add(leftPanel, 1, 0);

            // clearButton = new Button();
            // clearButton.Text = "Clear";
            // clearButton.Dock = DockStyle.Top;
            // clearButton.Click += ClearFiles;
            // fileActions.Controls.Add(clearButton, 0, 2);

            var controlsStack = new TableLayoutPanel();
            controlsStack.Dock = DockStyle.Top;
            controlsStack.AutoSize = true;
            controlsStack.ColumnCount = 1;
            controlsStack.RowCount = 3;
            controlsStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            controlsStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            controlsStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            leftPanel.Controls.Add(controlsStack, 0, 0);

            var poweredContainer = new TableLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, BackColor = Color.White, ColumnCount = 3, RowCount = 1 };
            poweredContainer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            poweredContainer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            poweredContainer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            var poweredFooter = new FlowLayoutPanel { AutoSize = true, BackColor = Color.White, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Padding = new Padding(0, 4, 0, 4) };
            var buildInfo = new Label { Text = "HEIC Converter [Build 2026.07.10]", AutoSize = true, ForeColor = Blue, Font = new Font(PreferredFontFamily(), 9F) };
            var poweredBy = new Label { Text = "Powered by ", AutoSize = true, ForeColor = Ink, Font = new Font(PreferredFontFamily(), 8F) };
            var companyLink = new LinkLabel { Text = "559 SOLUTIONS", AutoSize = true, BackColor = Color.Black, ForeColor = Color.White, LinkColor = Color.White, ActiveLinkColor = Blue, VisitedLinkColor = Color.White, Font = new Font(PreferredFontFamily(), 8F, FontStyle.Bold), Padding = new Padding(4, 2, 4, 2) };
            var aboutOverlay = new Panel { Size = new Size(16, 16), Cursor = Cursors.Hand, BackColor = Color.White };
            var aboutBase = new LinkLabel { Text = "\uE9CE", AutoSize = true, Location = new Point(0, 0), LinkColor = Blue, ActiveLinkColor = Navy, VisitedLinkColor = Blue, Font = new Font("Segoe Fluent Icons", 9F), Cursor = Cursors.Hand };
            var aboutTop = new LinkLabel { Text = "\uE9CE", AutoSize = true, Location = new Point(0, 0), LinkColor = Color.White, ActiveLinkColor = Color.White, VisitedLinkColor = Color.White, Font = new Font("Segoe Fluent Icons", 9F), Cursor = Cursors.Hand };
            aboutBase.LinkClicked += delegate { OpenProductPage(); };
            aboutTop.LinkClicked += delegate { OpenProductPage(); };
            aboutOverlay.Click += delegate { OpenProductPage(); };
            aboutOverlay.Controls.Add(aboutBase);
            aboutOverlay.Controls.Add(aboutTop);
            companyLink.LinkClicked += delegate { Process.Start("https://559solutions.com"); };
            poweredFooter.Controls.Add(buildInfo);
            poweredFooter.Controls.Add(aboutOverlay);
            poweredFooter.Controls.Add(poweredBy);
            poweredFooter.Controls.Add(companyLink);
            poweredContainer.Controls.Add(poweredFooter, 1, 0);
            Controls.Add(poweredContainer);
            poweredContainer.BringToFront();

            selectedFilesGroup = new GroupBox();
            selectedFilesGroup.Text = "Selected files";
            selectedFilesGroup.Dock = DockStyle.Fill;
            selectedFilesGroup.Padding = new Padding(10);
            EnableFileDrop(selectedFilesGroup);
            root.Controls.Add(selectedFilesGroup, 0, 0);

            var filesLayout = new TableLayoutPanel();
            filesLayout.Dock = DockStyle.Fill;
            filesLayout.RowCount = 3;
            filesLayout.ColumnCount = 1;
            filesLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            filesLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            filesLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            EnableFileDrop(filesLayout);
            selectedFilesGroup.Controls.Add(filesLayout);

            welcomePanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            welcomeContent = new Panel { Size = new Size(380, 540), BackColor = Color.White };
            welcomePanel.Controls.Add(welcomeContent);
            welcomePanel.Resize += delegate { CenterWelcomeContent(); };
            var splashLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7, BackColor = Color.White };
            splashLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            splashLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            splashLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            splashLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            splashLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            splashLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            splashLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            splashLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            welcomeContent.Controls.Add(splashLayout);
            var welcomeImagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "HEIC-Converter-icon-512.png");
            if (File.Exists(welcomeImagePath))
            {
                splashLayout.Controls.Add(new PictureBox { Image = Image.FromFile(welcomeImagePath), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(220, 220), Anchor = AnchorStyles.None, Margin = new Padding(0, 0, 0, 18) }, 0, 1);
            }
            var welcomeTitle = new Label { Text = "HEIC Converter", AutoSize = true, ForeColor = Navy, Font = new Font(PreferredFontFamily(), 22F, FontStyle.Bold) };
            welcomeTitle.Anchor = AnchorStyles.None;
            welcomeTitle.Margin = new Padding(0, 0, 0, 18);
            splashLayout.Controls.Add(welcomeTitle, 0, 0);
            var welcomeBrand = new Label { Text = "559 SOLUTIONS", AutoSize = true, ForeColor = Blue, Font = new Font(PreferredFontFamily(), 12F, FontStyle.Bold) };
            welcomeBrand.Anchor = AnchorStyles.None;
            welcomeBrand.Margin = new Padding(0, 8, 0, 0);
            splashLayout.Controls.Add(welcomeBrand, 0, 2);
            var welcomeCopyright = new Label { Text = "© 2026 559 SOLUTIONS\nAll rights reserved.", AutoSize = true, ForeColor = Ink, TextAlign = ContentAlignment.MiddleCenter };
            welcomeCopyright.Anchor = AnchorStyles.None;
            welcomeCopyright.Margin = new Padding(0, 8, 0, 0);
            splashLayout.Controls.Add(welcomeCopyright, 0, 3);
            var beginButton = new Button { Text = "Click here to begin", AutoSize = true };
            StyleTextActionButton(beginButton, false);
            beginButton.Click += delegate { DismissWelcome(); };
            beginButton.Anchor = AnchorStyles.None;
            beginButton.Margin = new Padding(0, 0, 0, 8);
            splashLayout.Controls.Add(beginButton, 0, 5);
            dontShowWelcomeCheck = new CheckBox { Text = "Don't show this again", AutoSize = true };
            dontShowWelcomeCheck.CheckedChanged += delegate { SaveWelcomePreference(dontShowWelcomeCheck.Checked); };
            dontShowWelcomeCheck.Anchor = AnchorStyles.None;
            splashLayout.Controls.Add(dontShowWelcomeCheck, 0, 6);
            welcomePanel.Click += delegate { DismissWelcome(); };
            Controls.Add(welcomePanel);
            welcomePanel.BringToFront();
            if (!ShouldShowWelcome())
            {
                welcomePanel.Hide();
            }
            else
            {
                selectedFilesGroup.Text = "";
                CenterWelcomeContent();
            }

            var selectionBar = new TableLayoutPanel();
            selectionBar.Dock = DockStyle.Top;
            selectionBar.AutoSize = true;
            selectionBar.ColumnCount = 3;
            selectionBar.RowCount = 1;
            selectionBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            selectionBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            selectionBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            filesLayout.Controls.Add(selectionBar, 0, 0);

            selectAllCheck = new CheckBox();
            selectAllCheck.Text = "Select all";
            selectAllCheck.AutoSize = true;
            selectAllCheck.CheckedChanged += SelectAllChanged;
            EnableFileDrop(selectAllCheck);
            selectionBar.Controls.Add(selectAllCheck, 0, 0);

            addButton = new Button();
            addButton.Text = "+  Add Files";
            addButton.Width = 88;
            addButton.Height = 32;
            addButton.Click += AddFiles;
            StyleTextActionButton(addButton, false);
            selectionBar.Controls.Add(addButton, 1, 0);
            toolTip.SetToolTip(addButton, "Add HEIC/HEIF files");

            removeButton = new Button();
            removeButton.Text = "Delete";
            removeButton.Width = 68;
            removeButton.Height = 32;
            removeButton.Click += RemoveSelected;
            StyleTextActionButton(removeButton, true);
            removeButton.Visible = false;
            selectionBar.Controls.Add(removeButton, 2, 0);
            toolTip.SetToolTip(removeButton, "Remove checked files");

            fileList = new CheckedListBox();
            fileList.Dock = DockStyle.Fill;
            fileList.CheckOnClick = true;
            fileList.DrawMode = DrawMode.OwnerDrawFixed;
            EnableFileDrop(fileList);
            fileList.ItemCheck += FileListItemCheck;
            fileList.DrawItem += FileListDrawItem;
            filesLayout.Controls.Add(fileList, 0, 1);

            var outputGroup = new GroupBox();
            outputGroup.Text = "Output Options";
            outputGroup.Dock = DockStyle.Top;
            outputGroup.AutoSize = true;
            outputGroup.Padding = new Padding(10);
            controlsStack.Controls.Add(outputGroup, 0, 0);

            var outputLayout = new TableLayoutPanel();
            outputLayout.Dock = DockStyle.Top;
            outputLayout.AutoSize = true;
            outputLayout.ColumnCount = 4;
            outputLayout.RowCount = 8;
            outputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80F));
            outputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            outputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            outputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            for (int i = 0; i < outputLayout.RowCount; i++)
            {
                outputLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            }
            outputGroup.Controls.Add(outputLayout);

            filenameLabel = new Label { Text = "Filename (optional)", AutoSize = true, Anchor = AnchorStyles.Left };
            outputLayout.Controls.Add(filenameLabel, 0, 0);
            filenameToolTip = new ToolTip();
            filenameToolTip.SetToolTip(filenameLabel, FilenameToolTipText());
            renameText = new TextBox();
            renameText.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            outputLayout.Controls.Add(renameText, 1, 0);

            outputLayout.Controls.Add(new Label { Text = "Folder", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
            outputFolderText = new TextBox();
            outputFolderText.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            outputFolderText.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            outputLayout.Controls.Add(outputFolderText, 1, 1);

            browseButton = new Button();
            browseButton.Text = "\uD83D\uDCC2  Select Folder";
            browseButton.Width = 112;
            browseButton.Height = 32;
            browseButton.Click += BrowseFolder;
            StyleTextActionButton(browseButton, false);
            outputLayout.Controls.Add(browseButton, 1, 2);
            outputLayout.SetColumnSpan(browseButton, 3);

            // openFolderButton = new Button();
            // openFolderButton.Click += OpenFolder;

            toolTip.SetToolTip(browseButton, "Choose output folder");
            // toolTip.SetToolTip(openFolderButton, "Open output folder");

            formatCombo = new ComboBox();
            formatCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            formatCombo.Items.AddRange(new object[] { "jpg", "pdf", "gif" });
            formatCombo.SelectedIndex = 0;
            formatCombo.Width = 120;
            formatCombo.SelectedIndexChanged += FormatChanged;

            mergePdfCheck = new CheckBox();
            mergePdfCheck.Text = "Merge checked HEIC/HEIF files into one PDF";
            mergePdfCheck.AutoSize = true;
            mergePdfCheck.CheckedChanged += MergeChanged;
            outputLayout.Controls.Add(new Label { Text = "Format", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 4);
            outputLayout.Controls.Add(formatCombo, 1, 4);
            outputLayout.SetColumnSpan(formatCombo, 3);
            outputLayout.Controls.Add(mergePdfCheck, 1, 5);
            outputLayout.SetColumnSpan(mergePdfCheck, 3);
            openWhenDoneCheck = new CheckBox();
            openWhenDoneCheck.Text = "Open folder when done";
            openWhenDoneCheck.AutoSize = true;
            outputLayout.Controls.Add(openWhenDoneCheck, 1, 6);
            outputLayout.SetColumnSpan(openWhenDoneCheck, 3);
            loggingCheck = new CheckBox();
            loggingCheck.Text = "Create run log";
            loggingCheck.Checked = true;
            loggingCheck.AutoSize = true;
            outputLayout.Controls.Add(loggingCheck, 1, 7);
            outputLayout.SetColumnSpan(loggingCheck, 3);
            toolTip.SetToolTip(loggingCheck, "Create a log file in the output folder");

            progressGroup = new GroupBox();
            progressGroup.Text = "Status";
            progressGroup.Dock = DockStyle.Top;
            progressGroup.AutoSize = true;
            progressGroup.Padding = new Padding(10);
            controlsStack.Controls.Add(progressGroup, 0, 1);

            var progressLayout = new TableLayoutPanel();
            progressLayout.Dock = DockStyle.Top;
            progressLayout.AutoSize = true;
            progressLayout.ColumnCount = 1;
            progressLayout.RowCount = 3;
            progressLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            progressGroup.Controls.Add(progressLayout);

            progressBar = new ProgressBar();
            progressBar.Dock = DockStyle.Top;
            progressLayout.Controls.Add(progressBar, 0, 0);

            statusLabel = new Label();
            statusLabel.Text = Converter.FindHeifConverter() == null
                ? "Ready, but heif-convert was not found."
                : "Ready. Local HEIC decoder found.";
            statusLabel.AutoSize = true;
            statusLabel.MaximumSize = new Size(280, 0);
            statusLabel.Dock = DockStyle.Top;
            progressLayout.Controls.Add(statusLabel, 0, 1);

            logsButton = new Button { Text = "See log file", AutoSize = true, Visible = false, Margin = new Padding(0, 6, 0, 0) };
            logsButton.Click += OpenLatestLog;
            StyleButton(logsButton, false);
            toolTip.SetToolTip(logsButton, "See latest log file");
            progressLayout.Controls.Add(logsButton, 0, 2);

            var startPanel = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, RowCount = 1 };
            controlsStack.Controls.Add(startPanel, 0, 2);
            convertButton = new Button();
            convertButton.Text = "Start";
            convertButton.AutoSize = true;
            convertButton.Dock = DockStyle.Top;
            convertButton.Click += ConvertClicked;
            StyleTextActionButton(convertButton, false);
            startPanel.Controls.Add(convertButton, 0, 0);
            toolTip.SetToolTip(convertButton, "Start");

            StyleControlTree(this);
            welcomePanel.BringToFront();

            UpdateActionStates();
        }

        private static string PreferredFontFamily()
        {
            return FontFamily.Families.Any(f => f.Name == "Poppins") ? "Poppins" : "Segoe UI";
        }

        private static void StyleButton(Button button, bool accent, bool danger = false)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 2;
            button.FlatAppearance.BorderColor = danger ? Color.FromArgb(180, 35, 24) : (accent ? Color.FromArgb(46, 100, 171) : Navy);
            button.FlatAppearance.MouseOverBackColor = danger ? Color.FromArgb(253, 236, 236) : (accent ? Color.FromArgb(48, 107, 188) : SoftBlue);
            button.FlatAppearance.MouseDownBackColor = danger ? Color.FromArgb(247, 208, 208) : (accent ? Color.FromArgb(36, 82, 143) : Color.FromArgb(217, 231, 251));
            button.BackColor = danger ? Color.FromArgb(255, 247, 247) : (accent ? Blue : Color.FromArgb(248, 250, 252));
            button.ForeColor = danger ? Color.FromArgb(180, 35, 24) : (accent ? Color.White : Navy);
            button.Font = new Font(PreferredFontFamily(), 9F, FontStyle.Bold);
            button.UseVisualStyleBackColor = false;
        }

        private static void StyleTextActionButton(Button button, bool danger)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = danger ? Color.FromArgb(185, 75, 65) : Color.FromArgb(166, 196, 205);
            button.FlatAppearance.MouseOverBackColor = danger ? Color.FromArgb(253, 236, 236) : Color.FromArgb(239, 247, 248);
            button.FlatAppearance.MouseDownBackColor = danger ? Color.FromArgb(247, 208, 208) : Color.FromArgb(222, 239, 241);
            button.BackColor = Color.FromArgb(248, 252, 252);
            button.ForeColor = danger ? Color.FromArgb(180, 35, 24) : Navy;
            button.Font = new Font(PreferredFontFamily(), 9F);
            button.UseVisualStyleBackColor = false;
        }

        private static void StyleHelpButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = Color.FromArgb(239, 247, 248);
            button.ForeColor = Color.FromArgb(102, 130, 133);
            button.Font = new Font("Segoe MDL2 Assets", 10F);
            button.Size = new Size(20, 20);
            button.UseVisualStyleBackColor = false;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern uint ExtractIconEx(string fileName, int iconIndex, IntPtr[] largeIcons, IntPtr[] smallIcons, uint iconCount);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr iconHandle);

        private static Image NativeAboutIcon()
        {
            string imageRes = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "imageres.dll");
            var smallIcons = new IntPtr[1];
            if (!File.Exists(imageRes) || ExtractIconEx(imageRes, 99, null, smallIcons, 1) == 0 || smallIcons[0] == IntPtr.Zero)
            {
                return null;
            }
            try
            {
                using (var icon = Icon.FromHandle(smallIcons[0]))
                {
                    return icon.ToBitmap();
                }
            }
            finally
            {
                DestroyIcon(smallIcons[0]);
            }
        }

        private static void StyleControlTree(Control control)
        {
            foreach (Control child in control.Controls)
            {
                if (child is GroupBox)
                {
                    child.ForeColor = Navy;
                    child.BackColor = Color.White;
                    child.Font = new Font(PreferredFontFamily(), 9F, FontStyle.Bold);
                }
                else if (child is CheckedListBox)
                {
                    child.BackColor = Color.White;
                    child.ForeColor = Ink;
                    child.Font = new Font(PreferredFontFamily(), 9F);
                }
                else if (child is TableLayoutPanel)
                {
                    child.BackColor = Color.White;
                }
                StyleControlTree(child);
            }
        }

        private void AddFiles(object sender, EventArgs e)
        {
            DismissWelcome();
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = "Choose HEIC/HEIF files";
                dialog.Filter = "HEIC/HEIF files (*.heic;*.heif)|*.heic;*.heif|All files (*.*)|*.*";
                dialog.Multiselect = true;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    AddInputFiles(dialog.FileNames);
                    UpdateSelectionStatus();
                    UpdateActionStates();
                }
            }
        }

        private void RemoveSelected(object sender, EventArgs e)
        {
            var selected = fileList.CheckedIndices.Cast<int>().OrderByDescending(i => i).ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show(this, "Check one or more files to remove.", "No files selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            foreach (int index in selected)
            {
                failedFiles.Remove(Convert.ToString(fileList.Items[index], CultureInfo.InvariantCulture));
                fileList.Items.RemoveAt(index);
            }
            selectAllCheck.Checked = false;
            UpdateSelectionStatus();
            UpdateActionStates();
        }

        // private void ClearFiles(object sender, EventArgs e)
        // {
        //     fileList.Items.Clear();
        //     selectAllCheck.Checked = false;
        //     UpdateSelectionStatus();
        //     UpdateActionStates();
        // }

        private void SelectAllChanged(object sender, EventArgs e)
        {
            for (int i = 0; i < fileList.Items.Count; i++)
            {
                fileList.SetItemChecked(i, selectAllCheck.Checked);
            }
            BeginInvoke((MethodInvoker)UpdateActionStates);
            BeginInvoke((MethodInvoker)UpdateSelectionStatus);
        }

        private void FileListItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (e.Index >= 0 && e.Index < fileList.Items.Count)
            {
                string file = Convert.ToString(fileList.Items[e.Index], CultureInfo.InvariantCulture);
                if (failedFiles.Contains(file))
                {
                    e.NewValue = CheckState.Unchecked;
                }
            }
            BeginInvoke((MethodInvoker)UpdateActionStates);
            BeginInvoke((MethodInvoker)UpdateSelectionStatus);
        }

        private void FileListDrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0)
            {
                return;
            }

            e.DrawBackground();
            string file = Convert.ToString(fileList.Items[e.Index], CultureInfo.InvariantCulture);
            bool failed = failedFiles.Contains(file);
            var indicator = new Rectangle(e.Bounds.Left + 2, e.Bounds.Top + 2, 14, 14);
            if (failed)
            {
                using (var pen = new Pen(Color.Firebrick, 2F))
                {
                    e.Graphics.DrawLine(pen, indicator.Left, indicator.Top, indicator.Right, indicator.Bottom);
                    e.Graphics.DrawLine(pen, indicator.Right, indicator.Top, indicator.Left, indicator.Bottom);
                }
            }
            else
            {
                ButtonState state = fileList.GetItemChecked(e.Index) ? ButtonState.Checked : ButtonState.Normal;
                ControlPaint.DrawCheckBox(e.Graphics, indicator, state);
            }

            var textBounds = new Rectangle(e.Bounds.Left + 24, e.Bounds.Top, e.Bounds.Width - 24, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, file, e.Font, textBounds, failed ? Color.Firebrick : e.ForeColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.PathEllipsis);
            e.DrawFocusRectangle();
        }

        private void EnableFileDrop(Control control)
        {
            control.AllowDrop = true;
            control.DragEnter += FileListDragEnter;
            control.DragDrop += FileListDragDrop;
        }

        private void FileListDragEnter(object sender, DragEventArgs e)
        {
            e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private void FileListDragDrop(object sender, DragEventArgs e)
        {
            var dropped = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (dropped != null)
            {
                AddInputFiles(dropped);
                UpdateSelectionStatus();
                UpdateActionStates();
            }
        }

        private void AddInputFiles(IEnumerable<string> files)
        {
            var invalid = new List<string>();
            foreach (string file in files)
            {
                string extension = Path.GetExtension(file).ToLowerInvariant();
                if (File.Exists(file) && (extension == ".heic" || extension == ".heif"))
                {
                    if (!fileList.Items.Contains(file))
                    {
                        failedFiles.Remove(file);
                        fileList.Items.Add(file, true);
                    }
                }
                else
                {
                    invalid.Add(file);
                }
            }
            if (invalid.Count > 0)
            {
                MessageBox.Show(
                    this,
                    "Only HEIC and HEIF files can be added.\n\n" + string.Join(Environment.NewLine, invalid.ToArray()),
                    "Invalid file",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void BrowseFolder(object sender, EventArgs e)
        {
            DismissWelcome();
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

        private void DismissWelcome()
        {
            if (welcomePanel != null && welcomePanel.Visible)
            {
                welcomePanel.Hide();
                selectedFilesGroup.Text = "Selected files";
            }
        }

        private void CenterWelcomeContent()
        {
            if (welcomePanel == null || welcomeContent == null)
            {
                return;
            }
            welcomeContent.Location = new Point(
                Math.Max(0, (welcomePanel.ClientSize.Width - welcomeContent.Width) / 2),
                Math.Max(0, (welcomePanel.ClientSize.Height - welcomeContent.Height) / 2));
        }

        private static void OpenProductPage()
        {
            Process.Start("https://www.fivefive9.com/heic-converter");
        }

        private static string WelcomePreferencePath()
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "559Solutions", "HEICConverter");
            return Path.Combine(folder, "welcome-disabled.txt");
        }

        private static bool ShouldShowWelcome()
        {
            return !File.Exists(WelcomePreferencePath());
        }

        private static void SaveWelcomePreference(bool disabled)
        {
            string path = WelcomePreferencePath();
            if (disabled)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, "disabled");
            }
            else if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        private void OpenLatestLog(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(lastLogPath) || !File.Exists(lastLogPath))
            {
                MessageBox.Show(this, "No log file is available for this run.", "No log file", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Process.Start(new ProcessStartInfo { FileName = new Uri(lastLogPath).AbsoluteUri, UseShellExecute = true });
        }

        private void OpenLogFolder(object sender, LinkLabelLinkClickedEventArgs e)
        {
            string folder = outputFolderText.Text.Trim();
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
            SyncOptionConflicts();
        }

        private void FormatChanged(object sender, EventArgs e)
        {
            SyncOptionConflicts();
        }

        private void SyncOptionConflicts()
        {
            if (mergePdfCheck.Checked && Convert.ToString(formatCombo.SelectedItem, CultureInfo.InvariantCulture) != "pdf")
            {
                formatCombo.SelectedItem = "pdf";
            }
            filenameToolTip.SetToolTip(filenameLabel, FilenameToolTipText());
        }

        private string FilenameToolTipText()
        {
            string extension = formatCombo == null
                ? "jpg"
                : Convert.ToString(formatCombo.SelectedItem, CultureInfo.InvariantCulture);
            if (string.IsNullOrWhiteSpace(extension))
            {
                extension = "jpg";
            }
            return "Existing file name will be used, with the ." + extension + " extension.";
        }

        private void ConvertClicked(object sender, EventArgs e)
        {
            DismissWelcome();
            var checkedFiles = fileList.CheckedItems.Cast<string>().ToList();
            if (checkedFiles.Count == 0)
            {
                MessageBox.Show(this, "Check at least one HEIC/HEIF file first.", "No files checked", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(outputFolderText.Text))
            {
                MessageBox.Show(this, "Choose an output folder.", "No folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var options = new ConversionOptions();
            options.InputFiles = checkedFiles;
            options.OutputDir = outputFolderText.Text.Trim();
            options.OutputFormat = Convert.ToString(formatCombo.SelectedItem, CultureInfo.InvariantCulture);
            options.BaseName = renameText.Text;
            options.MergePdf = mergePdfCheck.Checked;
            options.Quality = 95;
            options.ContinueOnError = true;
            options.EnableLogging = loggingCheck.Checked;

            SetBusy(true);
            progressBar.Value = 0;
            failedFiles.Clear();
            fileList.Invalidate();
            conversionStartedAt = DateTime.UtcNow;
            // The Status section label is intentionally static.
            // progressGroup.Text = "Progress";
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
                var progress = args.UserState as ConversionProgress;
                if (progress != null && !string.IsNullOrWhiteSpace(progress.FailedFile))
                {
                    failedFiles.Add(progress.FailedFile);
                    int failedIndex = fileList.Items.IndexOf(progress.FailedFile);
                    if (failedIndex >= 0)
                    {
                        fileList.SetItemChecked(failedIndex, false);
                    }
                    fileList.Invalidate();
                }
                string message = progress == null ? Convert.ToString(args.UserState, CultureInfo.InvariantCulture) : progress.Message;
                statusLabel.Text = args.ProgressPercentage.ToString(CultureInfo.InvariantCulture) + "% done. ETA " + FormatEta(args.ProgressPercentage) + ". " + message;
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
                lastLogPath = loggingCheck.Checked ? LatestLogPath(options.OutputDir) : null;
                logsButton.Visible = !string.IsNullOrWhiteSpace(lastLogPath);
                progressBar.Value = 100;
                string label = outputs.Count == 1 ? "file" : "files";
                // progressGroup.Text = "Done - " + outputs.Count.ToString(CultureInfo.InvariantCulture) + " " + label + " generated";
                statusLabel.Text = "Done. Created " + outputs.Count + " " + label + ".";
                MessageBox.Show(this, "Created " + outputs.Count + " " + label + ".", "Conversion complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                if (openWhenDoneCheck.Checked)
                {
                    OpenFolder(this, EventArgs.Empty);
                }
            };
            worker.RunWorkerAsync();
        }

        private static string LatestLogPath(string outputDir)
        {
            if (string.IsNullOrWhiteSpace(outputDir) || !Directory.Exists(outputDir))
            {
                return null;
            }
            return Directory.GetFiles(outputDir, "conv_run_*.log")
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault();
        }

        private string FormatEta(int percent)
        {
            if (percent <= 0)
            {
                return "calculating";
            }

            double elapsedSeconds = Math.Max(0.0, (DateTime.UtcNow - conversionStartedAt).TotalSeconds);
            int remainingSeconds = (int)Math.Round(elapsedSeconds * (100.0 - percent) / percent);
            if (remainingSeconds <= 0)
            {
                return "less than 1 sec";
            }

            int minutes = remainingSeconds / 60;
            int seconds = remainingSeconds % 60;
            return minutes > 0
                ? minutes.ToString(CultureInfo.InvariantCulture) + " min " + seconds.ToString("00", CultureInfo.InvariantCulture) + " sec"
                : seconds.ToString(CultureInfo.InvariantCulture) + " sec";
        }

        private void SetBusy(bool busy)
        {
            bool enabled = !busy;
            addButton.Enabled = enabled;
            removeButton.Enabled = enabled;
            // clearButton.Enabled = enabled;
            browseButton.Enabled = enabled;
            // openFolderButton.Enabled = enabled;
            convertButton.Enabled = enabled;
            openWhenDoneCheck.Enabled = enabled;
            loggingCheck.Enabled = enabled;
            selectAllCheck.Enabled = enabled;
            mergePdfCheck.Enabled = enabled;
            formatCombo.Enabled = enabled && !mergePdfCheck.Checked;
            UpdateActionStates();
        }

        private void UpdateActionStates()
        {
            bool hasChecked = fileList.CheckedItems.Count > 0;
            bool controlsEnabled = addButton.Enabled;
            convertButton.Enabled = controlsEnabled && hasChecked;
            removeButton.Visible = controlsEnabled && hasChecked;
            removeButton.Enabled = controlsEnabled && hasChecked;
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
                int checkedCount = fileList.CheckedItems.Count;
                statusLabel.Text = count + " HEIC/HEIF file" + (count == 1 ? "" : "s") + " added. " + checkedCount.ToString(CultureInfo.InvariantCulture) + " checked for conversion.";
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
        public bool ContinueOnError;
        public bool EnableLogging = true;
    }

    internal sealed class ConversionProgress
    {
        public string Message;
        public string FailedFile;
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
            var logEntries = new List<string>();
            int successfulFiles = 0;
            int failedFiles = 0;
            DateTime runStartedAt = DateTime.Now;
            string tempDir = Path.Combine(Path.GetTempPath(), "heic-converter-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);

            try
            {
                if (options.MergePdf)
                {
                    var decoded = new List<string>();
                    var decodedInputs = new List<string>();
                    for (int i = 0; i < options.InputFiles.Count; i++)
                    {
                        string input = options.InputFiles[i];
                        Report(worker, i, options.InputFiles.Count, "Decoding " + Path.GetFileName(input));
                        string decodedJpeg;
                        try
                        {
                            decodedJpeg = DecodeToJpeg(input, tempDir, converter, options.Quality, i + 1);
                        }
                        catch (Exception error)
                        {
                            if (!options.ContinueOnError)
                            {
                                throw;
                            }
                            failedFiles++;
                            logEntries.Add(input + " | ERROR: " + error.Message);
                            ReportFailure(worker, i + 1, options.InputFiles.Count, input, "Failed " + Path.GetFileName(input));
                            continue;
                        }
                        decoded.Add(decodedJpeg);
                        decodedInputs.Add(input);
                        Report(worker, i + 1, options.InputFiles.Count, "Decoded " + Path.GetFileName(input));
                    }

                    if (decoded.Count == 0 && options.ContinueOnError)
                    {
                        return outputs;
                    }

                    string mergedName = SanitizeFileName(options.BaseName, "merged_heic") + ".pdf";
                    string output = UniquePath(Path.Combine(options.OutputDir, mergedName));
                    PdfWriter.Write(decoded, output);
                    outputs.Add(output);
                    foreach (string input in decodedInputs)
                    {
                        successfulFiles++;
                        logEntries.Add(input + " | " + output);
                    }
                    return outputs;
                }

                for (int i = 0; i < options.InputFiles.Count; i++)
                {
                    string input = options.InputFiles[i];
                    try
                    {
                        Report(worker, i, options.InputFiles.Count, "Decoding " + Path.GetFileName(input));
                        string decodedJpeg = DecodeToJpeg(input, tempDir, converter, options.Quality, i + 1);
                        string outputName = IndividualOutputName(input, options.BaseName, i + 1, options.InputFiles.Count) + "." + outputFormat;
                        string output = UniquePath(Path.Combine(options.OutputDir, outputName));
                        SaveOutput(decodedJpeg, output, outputFormat);
                        outputs.Add(output);
                        successfulFiles++;
                        logEntries.Add(input + " | " + output);
                        Report(worker, i + 1, options.InputFiles.Count, "Created " + Path.GetFileName(output));
                    }
                    catch (Exception error)
                    {
                        if (!options.ContinueOnError)
                        {
                            throw;
                        }
                        failedFiles++;
                        logEntries.Add(input + " | ERROR: " + error.Message);
                        ReportFailure(worker, i + 1, options.InputFiles.Count, input, "Failed " + Path.GetFileName(input));
                    }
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
                if (options.EnableLogging && options.ContinueOnError)
                {
                    WriteRunLog(options.OutputDir, logEntries, successfulFiles, failedFiles, runStartedAt, DateTime.Now);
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
            worker.ReportProgress(Math.Max(0, Math.Min(100, percent)), new ConversionProgress { Message = message });
        }

        private static void ReportFailure(BackgroundWorker worker, int current, int total, string failedFile, string message)
        {
            if (worker == null || total <= 0)
            {
                return;
            }
            int percent = (int)Math.Round((current * 100.0) / total);
            worker.ReportProgress(
                Math.Max(0, Math.Min(100, percent)),
                new ConversionProgress { Message = message, FailedFile = failedFile });
        }

        private static void WriteRunLog(string outputDir, IList<string> entries, int successfulFiles, int failedFiles, DateTime startedAt, DateTime endedAt)
        {
            Directory.CreateDirectory(outputDir);
            string stamp = endedAt.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture) + endedAt.Millisecond.ToString("000", CultureInfo.InvariantCulture);
            string path = UniquePath(Path.Combine(outputDir, "conv_run_" + stamp + ".log"));
            var lines = new List<string>();
            lines.Add("Start time: " + startedAt.ToString("s", CultureInfo.InvariantCulture));
            lines.Add("End time: " + endedAt.ToString("s", CultureInfo.InvariantCulture));
            lines.Add("");
            lines.AddRange(entries);
            lines.Add("");
            lines.Add("Successful files: " + successfulFiles.ToString(CultureInfo.InvariantCulture));
            lines.Add("Failed files: " + failedFiles.ToString(CultureInfo.InvariantCulture));
            lines.Add("Total files: " + (successfulFiles + failedFiles).ToString(CultureInfo.InvariantCulture));
            lines.Add("Total elapsed time: " + (endedAt - startedAt).ToString());
            File.WriteAllLines(path, lines.ToArray(), Encoding.UTF8);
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
