using System;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Input;

namespace Beanfun
{
    /// <summary>
    /// AccRecovery.xaml 的互動邏輯
    /// </summary>
    public partial class AccRecovery : Window
    {
        private static readonly byte[] BackupMagic = Encoding.ASCII.GetBytes("BFCB1");
        private const int SaltSize = 16;
        private const int NonceSize = 12;
        private const int TagSize = 16;
        private const int Pbkdf2Iterations = 600_000;
        private const int MinimumPasswordLength = 8;
        private AccountManager accMan;

        public AccRecovery(AccountManager a)
        {
            InitializeComponent();

            accMan = a;
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            this.DragMove();
        }

        private void Export_Button_Click(object sender, RoutedEventArgs e)
        {
            if (t_Password.Text.Length < MinimumPasswordLength)
            {
                MessageBox.Show(TryFindResource("BackupPasswordTooShort") as string);
                return;
            }

            string plaintext = accMan.exportRecord();
            byte[] plainBytes = Encoding.UTF8.GetBytes(plaintext);
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] nonce = RandomNumberGenerator.GetBytes(NonceSize);
            byte[] key = Rfc2898DeriveBytes.Pbkdf2(
                t_Password.Text,
                salt,
                Pbkdf2Iterations,
                HashAlgorithmName.SHA256,
                32
            );
            byte[] ciphertext = new byte[plainBytes.Length];
            byte[] tag = new byte[TagSize];
            using (var aes = new AesGcm(key, TagSize))
                aes.Encrypt(nonce, plainBytes, ciphertext, tag);

            byte[] output = new byte[
                BackupMagic.Length + SaltSize + NonceSize + TagSize + ciphertext.Length
            ];
            int offset = 0;
            Buffer.BlockCopy(BackupMagic, 0, output, offset, BackupMagic.Length);
            offset += BackupMagic.Length;
            Buffer.BlockCopy(salt, 0, output, offset, SaltSize);
            offset += SaltSize;
            Buffer.BlockCopy(nonce, 0, output, offset, NonceSize);
            offset += NonceSize;
            Buffer.BlockCopy(tag, 0, output, offset, TagSize);
            offset += TagSize;
            Buffer.BlockCopy(ciphertext, 0, output, offset, ciphertext.Length);
            t_Data.Text = Convert.ToBase64String(output);

            MessageBox.Show(TryFindResource("ExportDone") as string);
        }

        private void Recovery_Button_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(t_Password.Text))
                {
                    MessageBox.Show(TryFindResource("PasswordNeed") as string);
                    return;
                }

                byte[] input = Convert.FromBase64String(t_Data.Text);
                if (!HasBackupMagic(input))
                {
                    MessageBox.Show(TryFindResource("BackupLegacyUnsupported") as string);
                    return;
                }
                string plaintext = DecryptBackup(input, t_Password.Text);
                if (false == accMan.importRecord(plaintext))
                {
                    MessageBox.Show(TryFindResource("RecoveryFailed") as string);
                }
                else
                {
                    MessageBox.Show(TryFindResource("RecoverySuccess") as string);
                    App.MainWnd.loginMethodInit();
                }
            }
            catch
            {
                MessageBox.Show(TryFindResource("MsgDecryptFailed") as string);
                return;
            }
        }

        private static string DecryptBackup(byte[] input, string password)
        {
            if (!HasBackupMagic(input))
                throw new CryptographicException("Unsupported backup format.");
            int minimumLength = BackupMagic.Length + SaltSize + NonceSize + TagSize;
            if (input.Length < minimumLength)
                throw new CryptographicException("Backup data is incomplete.");

            int offset = BackupMagic.Length;
            byte[] salt = new byte[SaltSize];
            Buffer.BlockCopy(input, offset, salt, 0, SaltSize);
            offset += SaltSize;
            byte[] nonce = new byte[NonceSize];
            Buffer.BlockCopy(input, offset, nonce, 0, NonceSize);
            offset += NonceSize;
            byte[] tag = new byte[TagSize];
            Buffer.BlockCopy(input, offset, tag, 0, TagSize);
            offset += TagSize;
            byte[] ciphertext = new byte[input.Length - offset];
            Buffer.BlockCopy(input, offset, ciphertext, 0, ciphertext.Length);

            byte[] key = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                Pbkdf2Iterations,
                HashAlgorithmName.SHA256,
                32
            );
            byte[] plaintext = new byte[ciphertext.Length];
            using (var aes = new AesGcm(key, TagSize))
                aes.Decrypt(nonce, ciphertext, tag, plaintext);
            return Encoding.UTF8.GetString(plaintext);
        }

        private static bool HasBackupMagic(byte[] input)
        {
            if (input == null || input.Length < BackupMagic.Length)
                return false;

            for (int i = 0; i < BackupMagic.Length; i++)
            {
                if (input[i] != BackupMagic[i])
                    return false;
            }
            return true;
        }
    }
}
