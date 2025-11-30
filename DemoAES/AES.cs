using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DemoAES
{
    /// <summary>
    /// AES file encrypt/decrypt (streaming) + progress, header "AES1".
    /// </summary>
    public static class AES
    {
        private const int SaltSize = 16;               // 128-bit
        private const int IvSize = 16;                 // 128-bit
        private const int Iterations = 600_000;        // PBKDF2 (mạnh)
        private const int BufferSize = 1024 * 1024;    // 1 MB

        private static readonly byte[] Magic = Encoding.ASCII.GetBytes("AES1");
        private const byte ModeCbc = 1;

        private sealed class Header
        {
            public byte KeySizeBytes = 32; // 16/24/32
            public byte Mode = ModeCbc;
            public int Iter = Iterations;
            public byte[] Salt = new byte[SaltSize];
            public byte[] IV = new byte[IvSize];

            public const int Length = 4 /*AES1*/ + 1 + 1 + 4 + SaltSize + IvSize;

            public static async Task WriteAsync(Stream s, int keySizeBits, byte[] salt, byte[] iv, CancellationToken ct)
            {
                var buf = new byte[Length];
                Buffer.BlockCopy(Magic, 0, buf, 0, 4);
                buf[4] = (byte)(keySizeBits / 8);
                buf[5] = ModeCbc;

                var it = BitConverter.GetBytes(Iterations);
                if (!BitConverter.IsLittleEndian) Array.Reverse(it);
                Buffer.BlockCopy(it, 0, buf, 6, 4);

                Buffer.BlockCopy(salt, 0, buf, 10, SaltSize);
                Buffer.BlockCopy(iv, 0, buf, 10 + SaltSize, IvSize);
                await s.WriteAsync(buf, 0, buf.Length, ct).ConfigureAwait(false);
            }

            public static async Task<Header?> TryReadAsync(Stream s, CancellationToken ct)
            {
                byte[] head = new byte[4];
                if (await s.ReadAsync(head, 0, 4, ct).ConfigureAwait(false) != 4)
                    return null;
                if (head[0] != Magic[0] || head[1] != Magic[1] || head[2] != Magic[2] || head[3] != Magic[3])
                {
                    if (s.CanSeek) s.Seek(-4, SeekOrigin.Current);
                    return null;
                }

                var rest = new byte[Length - 4];
                if (await s.ReadAsync(rest, 0, rest.Length, ct).ConfigureAwait(false) != rest.Length)
                    throw new Exception("Header không hợp lệ.");

                var h = new Header
                {
                    KeySizeBytes = rest[0],
                    Mode = rest[1],
                };
                var it = new byte[4];
                Buffer.BlockCopy(rest, 2, it, 0, 4);
                if (!BitConverter.IsLittleEndian) Array.Reverse(it);
                h.Iter = BitConverter.ToInt32(it, 0);
                Buffer.BlockCopy(rest, 6, h.Salt, 0, SaltSize);
                Buffer.BlockCopy(rest, 6 + SaltSize, h.IV, 0, IvSize);
                return h;
            }
        }

        public static Task EncryptFileAsync(
            string inputPath, string outputPath, string password, int keySizeBits,
            IProgress<int>? progress = null, CancellationToken ct = default)
            => EncryptInternalAsync(inputPath, outputPath, password, keySizeBits, progress, ct);

        public static Task DecryptFileAsync(
            string inputPath, string outputPath, string password,
            IProgress<int>? progress = null, CancellationToken ct = default)
            => DecryptInternalAsync(inputPath, outputPath, password, progress, ct);

        public static async Task<long> BenchmarkEncryptAsync(string inputPath, string password, int keySizeBits, CancellationToken ct = default)
        {
            string tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".aes");
            var sw = System.Diagnostics.Stopwatch.StartNew();
            try { await EncryptInternalAsync(inputPath, tmp, password, keySizeBits, null, ct).ConfigureAwait(false); }
            finally { sw.Stop(); try { if (File.Exists(tmp)) File.Delete(tmp); } catch { } }
            return sw.ElapsedMilliseconds;
        }

        private static async Task EncryptInternalAsync(
            string inputPath, string outputPath, string password, int keySizeBits,
            IProgress<int>? progress, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(password)) throw new ArgumentException("Mật khẩu không được rỗng.");

            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] iv = RandomNumberGenerator.GetBytes(IvSize);

            using var kdf = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256);
            byte[] key = kdf.GetBytes(keySizeBits / 8);

            using var aes = Aes.Create();
            aes.KeySize = keySizeBits;
            aes.BlockSize = 128;
            aes.Padding = PaddingMode.PKCS7;
            aes.Mode = CipherMode.CBC;
            aes.Key = key;
            aes.IV = iv;

            await using var fsIn = new FileStream(inputPath, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, true);
            await using var fsOut = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, true);

            await Header.WriteAsync(fsOut, keySizeBits, salt, iv, ct).ConfigureAwait(false);

            long total = fsIn.Length;
            long done = 0;
            byte[] buf = new byte[BufferSize];

            await using (var cs = new CryptoStream(fsOut, aes.CreateEncryptor(), CryptoStreamMode.Write, leaveOpen: true))
            {
                int read;
                while ((read = await fsIn.ReadAsync(buf, 0, buf.Length, ct).ConfigureAwait(false)) > 0)
                {
                    await cs.WriteAsync(buf, 0, read, ct).ConfigureAwait(false);
                    done += read;
                    if (progress != null && total > 0)
                        progress.Report((int)Math.Min(100, done * 100L / total));
                }
                cs.FlushFinalBlock();
            }
            progress?.Report(100);
        }

        private static async Task DecryptInternalAsync(
            string inputPath, string outputPath, string password,
            IProgress<int>? progress, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(password)) throw new ArgumentException("Mật khẩu không được rỗng.");

            await using var fsIn = new FileStream(inputPath, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, true);
            var header = await Header.TryReadAsync(fsIn, ct).ConfigureAwait(false);
            if (header == null) throw new Exception("Không nhận diện được định dạng tệp mã hóa (thiếu header).");

            using var kdf = new Rfc2898DeriveBytes(password, header.Salt, header.Iter, HashAlgorithmName.SHA256);
            byte[] key = kdf.GetBytes(header.KeySizeBytes);

            using var aes = Aes.Create();
            aes.KeySize = header.KeySizeBytes * 8;
            aes.BlockSize = 128;
            aes.Padding = PaddingMode.PKCS7;
            aes.Mode = CipherMode.CBC;
            aes.Key = key;
            aes.IV = header.IV;

            long totalCipher = fsIn.Length - Header.Length;
            long done = 0;
            byte[] buf = new byte[BufferSize];

            await using var cs = new CryptoStream(fsIn, aes.CreateDecryptor(), CryptoStreamMode.Read);
            await using var fsOut = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, true);

            int read;
            while ((read = await cs.ReadAsync(buf, 0, buf.Length, ct).ConfigureAwait(false)) > 0)
            {
                await fsOut.WriteAsync(buf, 0, read, ct).ConfigureAwait(false);
                done += read;
                if (progress != null && totalCipher > 0)
                    progress.Report((int)Math.Min(100, done * 100L / totalCipher));
            }
            progress?.Report(100);
        }
    }
}
