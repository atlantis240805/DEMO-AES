using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DemoAES
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();

            // Key sizes
            cmbKeySize.Items.AddRange(new object[] { 128, 192, 256 });
            cmbKeySize.SelectedIndex = 2; // mặc định 256
        }

        // ===== Buttons =====

        private void btnBrowse_Click(object? sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog { Title = "Chọn tệp", Filter = "All files (*.*)|*.*" };
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                txtInput.Text = ofd.FileName;
                var dir = Path.GetDirectoryName(ofd.FileName);
                if (!string.IsNullOrEmpty(dir)) txtOutputFolder.Text = dir;
            }
        }

        private void btnChooseFolder_Click(object? sender, EventArgs e)
        {
            using var fbd = new FolderBrowserDialog { Description = "Chọn thư mục đầu ra" };
            if (fbd.ShowDialog() == DialogResult.OK)
                txtOutputFolder.Text = fbd.SelectedPath;
        }

        private async void btnEncrypt_Click(object? sender, EventArgs e)
        {
            if (!ValidateCommon(out string input, out string outputDir, out string password)) return;

            // Tên output: <ten goc>.aes trong thư mục đã chọn
            string outPath = Path.Combine(outputDir, Path.GetFileName(input) + ".aes");
            if (!ConfirmOverwriteIfNeeded(outPath)) return;

            SetUiBusy(true, "Đang mã hóa...");
            var progress = new Progress<int>(p => { progressBar.Value = p; lblStatus.Text = $"Đang mã hóa... {p}%"; });
            var sw = Stopwatch.StartNew();
            try
            {
                await AES.EncryptFileAsync(input, outPath, password, SelectedKeySize(), progress, CancellationToken.None);
                sw.Stop();
                progressBar.Value = 100; lblStatus.Text = $"Mã hóa xong ({sw.ElapsedMilliseconds} ms).";
                AppendLog($"Encrypt OK | {Path.GetFileName(input)} → {Path.GetFileName(outPath)} | AES-{SelectedKeySize()} | {sw.ElapsedMilliseconds} ms");

                if (chkDeletePlain.Checked)
                {
                    var ask = MessageBox.Show($"Xóa tệp gốc?\n{input}", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (ask == DialogResult.Yes)
                    {
                        try { File.Delete(input); AppendLog($"Đã xóa bản rõ: {input}"); }
                        catch (Exception ex) { AppendLog($"Xóa thất bại: {ex.Message}"); }
                    }
                }

                MessageBox.Show("Mã hóa thành công!", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                sw.Stop();
                progressBar.Value = 0; lblStatus.Text = "Lỗi.";
                AppendLog($"Encrypt FAIL | {Path.GetFileName(input)} | {ex.GetType().Name}: {ex.Message}");
                try { if (File.Exists(outPath)) File.Delete(outPath); } catch { }
                MessageBox.Show("Lỗi mã hóa: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { SetUiBusy(false); }
        }

        private async void btnDecrypt_Click(object? sender, EventArgs e)
        {
            if (!ValidateCommon(out string input, out string outputDir, out string password)) return;

            string baseName = Path.GetFileName(input);
            string plainName = baseName.EndsWith(".aes", StringComparison.OrdinalIgnoreCase)
                ? baseName[..^4]
                : baseName;
            string outPath = Path.Combine(outputDir, $"{plainName}.decrypted");
            if (!ConfirmOverwriteIfNeeded(outPath)) return;

            SetUiBusy(true, "Đang giải mã...");
            var progress = new Progress<int>(p => { progressBar.Value = p; lblStatus.Text = $"Đang giải mã... {p}%"; });
            var sw = Stopwatch.StartNew();
            try
            {
                await AES.DecryptFileAsync(input, outPath, password, progress, CancellationToken.None);
                sw.Stop();
                progressBar.Value = 100; lblStatus.Text = $"Giải mã xong ({sw.ElapsedMilliseconds} ms).";
                AppendLog($"Decrypt OK | {Path.GetFileName(input)} → {Path.GetFileName(outPath)} | {sw.ElapsedMilliseconds} ms");
                MessageBox.Show("Giải mã thành công!", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (CryptographicException)
            {
                sw.Stop();
                progressBar.Value = 0; lblStatus.Text = "Sai mật khẩu/định dạng.";
                AppendLog($"Decrypt FAIL | {Path.GetFileName(input)} | Sai mật khẩu/định dạng");
                try { if (File.Exists(outPath)) File.Delete(outPath); } catch { }
                MessageBox.Show("Giải mã thất bại. Mật khẩu không đúng hoặc tệp bị hỏng.", "Lỗi giải mã", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                sw.Stop();
                progressBar.Value = 0; lblStatus.Text = "Lỗi.";
                AppendLog($"Decrypt FAIL | {Path.GetFileName(input)} | {ex.GetType().Name}: {ex.Message}");
                try { if (File.Exists(outPath)) File.Delete(outPath); } catch { }
                MessageBox.Show("Lỗi giải mã: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { SetUiBusy(false); }
        }

        private async void btnBenchmark_Click(object? sender, EventArgs e)
        {
            if (!ValidateCommon(out string input, out _, out string password, checkOutputFolder: false)) return;

            SetUiBusy(true, "Đang benchmark...");
            progressBar.Value = 0;
            AppendLog("=== Benchmark bắt đầu ===");
            try
            {
                long t128 = await AES.BenchmarkEncryptAsync(input, password, 128);
                AppendLog($"AES-128: {t128} ms");

                long t192 = await AES.BenchmarkEncryptAsync(input, password, 192);
                AppendLog($"AES-192: {t192} ms");

                long t256 = await AES.BenchmarkEncryptAsync(input, password, 256);
                AppendLog($"AES-256: {t256} ms");

                double mb = new FileInfo(input).Length / (1024.0 * 1024.0);
                string rate(double ms) => ms > 0 ? $"{mb / (ms / 1000.0):0.00} MB/s" : "∞";
                AppendLog($"Thông lượng: 128→ {rate(t128)}; 192→ {rate(t192)}; 256→ {rate(t256)}");
                progressBar.Value = 100; lblStatus.Text = "Benchmark xong.";
                MessageBox.Show("Benchmark hoàn tất – xem Nhật ký.", "Benchmark", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                AppendLog("Benchmark lỗi: " + ex.Message);
                lblStatus.Text = "Benchmark lỗi.";
            }
            finally { SetUiBusy(false); }
        }

        // ===== Helpers =====
        private bool ValidateCommon(out string input, out string outDir, out string password, bool checkOutputFolder = true)
        {
            input = txtInput.Text?.Trim() ?? "";
            outDir = txtOutputFolder.Text?.Trim() ?? "";
            password = txtPassword.Text ?? "";

            if (string.IsNullOrWhiteSpace(input) || !File.Exists(input))
            {
                MessageBox.Show("Vui lòng chọn tệp nguồn hợp lệ.", "Thiếu tệp", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            if (checkOutputFolder && (string.IsNullOrWhiteSpace(outDir) || !Directory.Exists(outDir)))
            {
                MessageBox.Show("Vui lòng chọn thư mục đầu ra hợp lệ.", "Thiếu thư mục", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            if (string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Vui lòng nhập mật khẩu.", "Thiếu mật khẩu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        private bool ConfirmOverwriteIfNeeded(string outPath)
        {
            if (File.Exists(outPath) && !chkOverwrite.Checked)
            {
                MessageBox.Show($"Tệp đích đã tồn tại:\n{outPath}\n\nĐánh dấu 'Ghi đè' hoặc chọn nơi khác.", "Tệp tồn tại",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        private int SelectedKeySize() => int.TryParse(cmbKeySize.SelectedItem?.ToString(), out var k) ? k : 256;

        private void SetUiBusy(bool busy, string? status = null)
        {
            btnEncrypt.Enabled = btnDecrypt.Enabled = btnBenchmark.Enabled = !busy;
            btnBrowse.Enabled = btnChooseFolder.Enabled = !busy;
            txtInput.Enabled = txtOutputFolder.Enabled = txtPassword.Enabled = !busy;
            cmbKeySize.Enabled = !busy;

            if (!string.IsNullOrWhiteSpace(status)) lblStatus.Text = status;
            if (!busy && progressBar.Value is > 0 and < 100) progressBar.Value = 0;
        }

        private void AppendLog(string line)
        {
            string row = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {line}";
            try
            {
                rtbLog.AppendText(row + Environment.NewLine);
                File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "encrypt.log"), row + Environment.NewLine);
            }
            catch { /* ignore */ }
        }
    }
}
