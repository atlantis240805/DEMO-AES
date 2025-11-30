using System.Drawing;
using System.Windows.Forms;

namespace DemoAES
{
    partial class Form1 : Form
    {
        private System.ComponentModel.IContainer components = null;

        // Root layout
        private TableLayoutPanel tlpRoot;

        // Source
        private GroupBox grpSource;
        private TableLayoutPanel tlpSource;
        private TextBox txtInput;
        private Button btnBrowse;

        // Output
        private GroupBox grpOutput;
        private TableLayoutPanel tlpOutput;
        private TextBox txtOutputFolder;
        private Button btnChooseFolder;

        // New file options section (checkboxes tách riêng)
        private GroupBox grpFileOptions;
        private FlowLayoutPanel flpFileOptions;
        private CheckBox chkOverwrite;
        private CheckBox chkDeletePlain;

        // Config
        private GroupBox grpConfig;
        private TableLayoutPanel tlpConfig;
        private Label lblPassword;
        private TextBox txtPassword;
        private CheckBox chkShowPassword;
        private Label lblKeySize;
        private ComboBox cmbKeySize;

        // Actions
        private GroupBox grpActions;
        private FlowLayoutPanel flpActions;
        private Button btnEncrypt;
        private Button btnDecrypt;
        private Button btnBenchmark;

        // Progress + status
        private ProgressBar progressBar;
        private Label lblStatus;

        // Log
        private GroupBox grpLog;
        private RichTextBox rtbLog;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();

            // === Form ===
            this.Text = "AES File Protector";
            this.MinimumSize = new Size(900, 650);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.AutoScaleMode = AutoScaleMode.Dpi;

            // === Root layout ===
            tlpRoot = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 8, // thêm 1 hàng cho group mới
                Padding = new Padding(12)
            };
            tlpRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            tlpRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Source
            tlpRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Output
            tlpRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // File Options (checkbox)
            tlpRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Config
            tlpRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Actions
            tlpRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F)); // Progress
            tlpRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F)); // Status
            tlpRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); // Log

            // === SOURCE ===
            grpSource = new GroupBox { Text = "Tệp nguồn", Dock = DockStyle.Top, Padding = new Padding(10) };
            tlpSource = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
            tlpSource.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpSource.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            txtInput = new TextBox { Dock = DockStyle.Fill };
            btnBrowse = new Button { Text = "Chọn tệp...", AutoSize = true, Padding = new Padding(10, 2, 10, 2) };
            btnBrowse.Click += btnBrowse_Click;
            tlpSource.Controls.Add(txtInput, 0, 0);
            tlpSource.Controls.Add(btnBrowse, 1, 0);
            grpSource.Controls.Add(tlpSource);

            // === OUTPUT ===
            grpOutput = new GroupBox { Text = "Thư mục đích", Dock = DockStyle.Top, Padding = new Padding(10) };
            tlpOutput = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1
            };
            tlpOutput.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpOutput.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            txtOutputFolder = new TextBox { Dock = DockStyle.Fill };
            btnChooseFolder = new Button { Text = "Chọn thư…", AutoSize = true, Padding = new Padding(10, 2, 10, 2) };
            btnChooseFolder.Click += btnChooseFolder_Click;
            tlpOutput.Controls.Add(txtOutputFolder, 0, 0);
            tlpOutput.Controls.Add(btnChooseFolder, 1, 0);
            grpOutput.Controls.Add(tlpOutput);

            // === FILE OPTIONS (checkbox group, tách riêng) ===
            grpFileOptions = new GroupBox { Text = "Tùy chọn tệp", Dock = DockStyle.Top, Padding = new Padding(10) };
            flpFileOptions = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Padding = new Padding(5)
            };

            chkOverwrite = new CheckBox
            {
                Text = "Ghi đè nếu tệp đã tồn tại",
                AutoSize = true,
                Margin = new Padding(3, 3, 15, 3)
            };

            chkDeletePlain = new CheckBox
            {
                Text = "Xóa tệp gốc sau khi mã hóa (cẩn trọng)",
                AutoSize = true,
                Margin = new Padding(3)
            };

            flpFileOptions.Controls.AddRange(new Control[] { chkOverwrite, chkDeletePlain });
            grpFileOptions.Controls.Add(flpFileOptions);

            // === CONFIG ===
            grpConfig = new GroupBox { Text = "Thiết lập", Dock = DockStyle.Top, Padding = new Padding(10) };
            tlpConfig = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 2
            };
            tlpConfig.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tlpConfig.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpConfig.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            lblPassword = new Label { Text = "Mật khẩu:", AutoSize = true, Anchor = AnchorStyles.Left };
            txtPassword = new TextBox { Dock = DockStyle.Fill, UseSystemPasswordChar = true };
            chkShowPassword = new CheckBox { Text = "Hiện mật khẩu", AutoSize = true, Anchor = AnchorStyles.Left };
            chkShowPassword.CheckedChanged += (s, e) => txtPassword.UseSystemPasswordChar = !chkShowPassword.Checked;

            lblKeySize = new Label { Text = "Độ dài khóa:", AutoSize = true, Anchor = AnchorStyles.Left };
            cmbKeySize = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Anchor = AnchorStyles.Left,
                Width = 140
            };

            tlpConfig.Controls.Add(lblPassword, 0, 0);
            tlpConfig.Controls.Add(txtPassword, 1, 0);
            tlpConfig.Controls.Add(chkShowPassword, 2, 0);
            tlpConfig.Controls.Add(lblKeySize, 0, 1);
            tlpConfig.Controls.Add(cmbKeySize, 1, 1);
            grpConfig.Controls.Add(tlpConfig);

            // === ACTIONS ===
            grpActions = new GroupBox { Text = "Thực thi", Dock = DockStyle.Top, Padding = new Padding(10) };
            flpActions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
            btnEncrypt = new Button { Text = "Mã hóa", AutoSize = true, Padding = new Padding(18, 6, 18, 6) };
            btnDecrypt = new Button { Text = "Giải mã", AutoSize = true, Padding = new Padding(18, 6, 18, 6) };
            btnBenchmark = new Button { Text = "Benchmark 128/192/256", AutoSize = true, Padding = new Padding(18, 6, 18, 6) };
            btnEncrypt.Click += btnEncrypt_Click;
            btnDecrypt.Click += btnDecrypt_Click;
            btnBenchmark.Click += btnBenchmark_Click;
            flpActions.Controls.AddRange(new Control[] { btnEncrypt, btnDecrypt, btnBenchmark });
            grpActions.Controls.Add(flpActions);

            // === Progress + Status ===
            progressBar = new ProgressBar { Dock = DockStyle.Fill };
            lblStatus = new Label { Text = "Sẵn sàng.", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };

            // === Log ===
            grpLog = new GroupBox { Text = "Nhật ký", Dock = DockStyle.Fill, Padding = new Padding(10) };
            rtbLog = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BorderStyle = BorderStyle.FixedSingle };
            grpLog.Controls.Add(rtbLog);

            // Add all to root
            tlpRoot.Controls.Add(grpSource, 0, 0);
            tlpRoot.Controls.Add(grpOutput, 0, 1);
            tlpRoot.Controls.Add(grpFileOptions, 0, 2);
            tlpRoot.Controls.Add(grpConfig, 0, 3);
            tlpRoot.Controls.Add(grpActions, 0, 4);
            tlpRoot.Controls.Add(progressBar, 0, 5);
            tlpRoot.Controls.Add(lblStatus, 0, 6);
            tlpRoot.Controls.Add(grpLog, 0, 7);
            this.Controls.Add(tlpRoot);
        }
    }
}
