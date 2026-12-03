// 多帳號紀錄的加解密儲存（JSON；舊本機檔案以受限方式遷移）
using System;
using System.Collections.Generic;
using System.Formats.Nrbf;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Utility.ModifyRegistry;

namespace Beanfun
{
    [Serializable]
    class AccountRecords // 舊版本機檔案遷移目標，勿刪
    {
        public List<string> regionList = null,
            accountList = null,
            passwdList = null,
            verifyList = null;
        public List<int> methodList = null;
        public List<bool> autoLoginList = null;
    }

    class Records
    {
        public List<string> regionList = null,
            accountList = null,
            accountNameList = null,
            passwdList = null,
            verifyList = null;
        public List<int> methodList = null;
        public List<bool> autoLoginList = null;
    }

    public class AccountManager
    {
        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(
            typeof(AccountManager)
        );

        private Records accountRecords = null;
        private bool recordLoadFailed;
        private string dataPath =
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData)
            + "\\BeanfunClassic\\Users.dat";

        public bool init()
        {
            return loadRecord();
        }

        #region 輔助方法
        private void accRecInit()
        {
            if (accountRecords == null)
                accountRecords = new Records();

            if (accountRecords.accountList == null)
                accountRecords.accountList = new List<string>();

            if (accountRecords.regionList == null)
                accountRecords.regionList = new List<string>();
            if (accountRecords.regionList.Count < accountRecords.accountList.Count)
            {
                for (
                    int i = accountRecords.regionList.Count;
                    i < accountRecords.accountList.Count;
                    i++
                )
                {
                    accountRecords.regionList.Add("TW");
                }
            }

            if (accountRecords.accountNameList == null)
                accountRecords.accountNameList = new List<string>();
            if (accountRecords.accountNameList.Count < accountRecords.accountList.Count)
            {
                for (
                    int i = accountRecords.accountNameList.Count;
                    i < accountRecords.accountList.Count;
                    i++
                )
                {
                    accountRecords.accountNameList.Add("");
                }
            }

            if (accountRecords.passwdList == null)
                accountRecords.passwdList = new List<string>();
            if (accountRecords.passwdList.Count < accountRecords.accountList.Count)
            {
                for (
                    int i = accountRecords.passwdList.Count;
                    i < accountRecords.accountList.Count;
                    i++
                )
                {
                    accountRecords.passwdList.Add("");
                }
            }

            if (accountRecords.verifyList == null)
                accountRecords.verifyList = new List<string>();
            if (accountRecords.verifyList.Count < accountRecords.accountList.Count)
            {
                for (
                    int i = accountRecords.verifyList.Count;
                    i < accountRecords.accountList.Count;
                    i++
                )
                {
                    accountRecords.verifyList.Add("");
                }
            }

            if (accountRecords.methodList == null)
                accountRecords.methodList = new List<int>();
            if (accountRecords.methodList.Count < accountRecords.accountList.Count)
            {
                for (
                    int i = accountRecords.methodList.Count;
                    i < accountRecords.accountList.Count;
                    i++
                )
                {
                    accountRecords.methodList.Add(0);
                }
            }

            if (accountRecords.autoLoginList == null)
                accountRecords.autoLoginList = new List<bool>();
            if (accountRecords.autoLoginList.Count < accountRecords.accountList.Count)
            {
                for (
                    int i = accountRecords.autoLoginList.Count;
                    i < accountRecords.accountList.Count;
                    i++
                )
                {
                    accountRecords.autoLoginList.Add(false);
                }
            }
        }

        private Records CloneRecords()
        {
            return new Records
            {
                regionList = new List<string>(accountRecords.regionList),
                accountList = new List<string>(accountRecords.accountList),
                accountNameList = new List<string>(accountRecords.accountNameList),
                passwdList = new List<string>(accountRecords.passwdList),
                verifyList = new List<string>(accountRecords.verifyList),
                methodList = new List<int>(accountRecords.methodList),
                autoLoginList = new List<bool>(accountRecords.autoLoginList),
            };
        }

        private void RemoveAccountAt(int index)
        {
            accountRecords.regionList.RemoveAt(index);
            accountRecords.accountList.RemoveAt(index);
            accountRecords.accountNameList.RemoveAt(index);
            accountRecords.passwdList.RemoveAt(index);
            accountRecords.verifyList.RemoveAt(index);
            accountRecords.methodList.RemoveAt(index);
            accountRecords.autoLoginList.RemoveAt(index);
        }

        private bool loadRecord()
        {
            var raw = readRawData();
            if (raw != null)
            {
                try
                {
                    accountRecords = JsonConvert.DeserializeObject<Records>(raw); // 新版 JSON
                    if (accountRecords == null)
                        throw new JsonSerializationException("Account data is empty.");
                }
                catch
                {
                    accountRecords = null;
                    if (!TryAutoMigrateLegacyData(raw))
                        recordLoadFailed = true;
                }
            }
            accRecInit();

            return !recordLoadFailed;
        }

        private bool storeRecord()
        {
            if (recordLoadFailed)
                return false;
            try
            {
                string json = JsonConvert.SerializeObject(accountRecords);
                writeRawData(json);
                return true;
            }
            catch (Exception ex)
            {
                log.Error("Failed to save account data.", ex);
                return false;
            }
        }
        #endregion

        #region 帳號檔讀寫
        private string readRawData() // 讀出並解密帳號檔
        {
            if (!File.Exists(dataPath))
                return null;

            try
            {
                Byte[] cipher = File.ReadAllBytes(dataPath);
                ModifyRegistry myRegistry = new ModifyRegistry();
                myRegistry.BaseRegistryKey = Microsoft.Win32.Registry.CurrentUser;
                string entropy = myRegistry.Read("Entropy");
                byte[] plaintext = ProtectedData.Unprotect(
                    cipher,
                    Encoding.UTF8.GetBytes(entropy),
                    DataProtectionScope.CurrentUser
                );
                return Encoding.UTF8.GetString(plaintext);
            }
            catch (Exception ex)
            {
                recordLoadFailed = true;
                log.Error("Failed to decrypt account data; the original file was preserved.", ex);
                return null;
            }
        }

        private void writeRawData(string plaintext) // 加密後寫入帳號檔
        {
            string directory = Path.GetDirectoryName(dataPath);
            Directory.CreateDirectory(directory);

            ModifyRegistry myRegistry = new ModifyRegistry();
            myRegistry.BaseRegistryKey = Microsoft.Win32.Registry.CurrentUser;
            string entropy = myRegistry.Read("Entropy");
            if (string.IsNullOrEmpty(entropy))
            {
                var chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
                var random = new Random();
                entropy = new string(
                    Enumerable.Repeat(chars, 8).Select(s => s[random.Next(s.Length)]).ToArray()
                );
                myRegistry.Write("Entropy", entropy);
            }

            string tempPath = Path.Combine(directory, Path.GetRandomFileName());
            try
            {
                byte[] encrypted = ciphertext(plaintext, entropy);
                using (
                    FileStream stream = new FileStream(
                        tempPath,
                        FileMode.CreateNew,
                        FileAccess.Write,
                        FileShare.None
                    )
                )
                {
                    stream.Write(encrypted, 0, encrypted.Length);
                    stream.Flush(true);
                }

                File.Move(tempPath, dataPath, true);
            }
            finally
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
            }
        }

        private byte[] ciphertext(string plaintext, string key)
        {
            byte[] plainByte = Encoding.UTF8.GetBytes(plaintext);
            byte[] entropy = Encoding.UTF8.GetBytes(key);
            return ProtectedData.Protect(plainByte, entropy, DataProtectionScope.CurrentUser);
        }
        #endregion

        #region 對外介面
        public bool addAccount(
            string region,
            string account,
            string name,
            string password,
            string verify,
            int method,
            bool autoLogin
        )
        {
            return addAccount(-1, region, account, name, password, verify, method, autoLogin);
        }

        public bool addAccount(
            int index,
            string region,
            string account,
            string name,
            string password,
            string verify,
            int method,
            bool autoLogin
        )
        {
            if (recordLoadFailed)
                return false;

            Records previousRecords = CloneRecords();
            bool isExists = false;
            List<int> regionIndex = new List<int>();
            for (int i = 0; i < accountRecords.accountList.Count; ++i)
            {
                if (region != accountRecords.regionList[i])
                {
                    continue;
                }
                if (account == accountRecords.accountList[i])
                {
                    if (index > -1 && regionIndex.Count != index)
                    {
                        RemoveAccountAt(i);
                        i--;
                        continue;
                    }
                    accountRecords.accountNameList[i] = name;
                    accountRecords.passwdList[i] = password;
                    accountRecords.verifyList[i] = verify;
                    accountRecords.methodList[i] = method;
                    accountRecords.autoLoginList[i] = autoLogin;
                    isExists = true;
                    break;
                }
                regionIndex.Add(i);
            }

            if (!isExists)
            {
                if (index < 0 || regionIndex.Count <= index)
                {
                    accountRecords.regionList.Add(region);
                    accountRecords.accountList.Add(account);
                    accountRecords.accountNameList.Add(name);
                    accountRecords.passwdList.Add(password);
                    accountRecords.verifyList.Add(verify);
                    accountRecords.methodList.Add(method);
                    accountRecords.autoLoginList.Add(autoLogin);
                }
                else
                {
                    index = regionIndex[index];
                    accountRecords.regionList.Insert(index, region);
                    accountRecords.accountList.Insert(index, account);
                    accountRecords.accountNameList.Insert(index, name);
                    accountRecords.passwdList.Insert(index, password);
                    accountRecords.verifyList.Insert(index, verify);
                    accountRecords.methodList.Insert(index, method);
                    accountRecords.autoLoginList.Insert(index, autoLogin);
                }
            }

            if (storeRecord())
                return true;

            accountRecords = previousRecords;
            return false;
        }

        public string getNameByAccount(string region, string account)
        {
            for (int i = 0; i < accountRecords.accountList.Count; ++i)
            {
                if (
                    account == accountRecords.accountList[i]
                    && region == accountRecords.regionList[i]
                )
                {
                    return accountRecords.accountNameList[i];
                }
            }
            return null;
        }

        public string getPasswordByAccount(string region, string account)
        {
            for (int i = 0; i < accountRecords.accountList.Count; ++i)
            {
                if (
                    account == accountRecords.accountList[i]
                    && region == accountRecords.regionList[i]
                )
                {
                    return accountRecords.passwdList[i];
                }
            }
            return null;
        }

        public string getVerifyByAccount(string region, string account)
        {
            for (int i = 0; i < accountRecords.accountList.Count; ++i)
            {
                if (
                    account == accountRecords.accountList[i]
                    && region == accountRecords.regionList[i]
                )
                {
                    return accountRecords.verifyList[i];
                }
            }
            return null;
        }

        public int getMethodByAccount(string region, string account)
        {
            for (int i = 0; i < accountRecords.accountList.Count; ++i)
            {
                if (
                    account == accountRecords.accountList[i]
                    && region == accountRecords.regionList[i]
                )
                {
                    return accountRecords.methodList[i];
                }
            }
            return -1;
        }

        public bool getAutoLoginByAccount(string region, string account)
        {
            for (int i = 0; i < accountRecords.accountList.Count; ++i)
            {
                if (
                    account == accountRecords.accountList[i]
                    && region == accountRecords.regionList[i]
                )
                {
                    return accountRecords.autoLoginList[i];
                }
            }
            return false;
        }

        public bool removeAccount(string region, string account)
        {
            if (recordLoadFailed)
                return false;

            for (int i = 0; i < accountRecords.accountList.Count; ++i)
            {
                if (
                    account == accountRecords.accountList[i]
                    && region == accountRecords.regionList[i]
                )
                {
                    Records previousRecords = CloneRecords();
                    RemoveAccountAt(i);

                    if (storeRecord())
                        return true;

                    accountRecords = previousRecords;
                    return false;
                }
            }
            return false;
        }

        public string[] getAccountList(string region)
        {
            List<string> accList = new List<string>();
            for (int i = 0; i < accountRecords.accountList.Count; ++i)
            {
                if (region == accountRecords.regionList[i])
                {
                    accList.Add(accountRecords.accountList[i]);
                }
            }
            return accList.ToArray();
        }

        public bool importRecord(string raw)
        {
            Records previousRecords = accountRecords;
            try
            {
                Records importedRecords = JsonConvert.DeserializeObject<Records>(raw);
                if (importedRecords == null)
                    return false;
                accountRecords = importedRecords;
                accRecInit();
                writeRawData(JsonConvert.SerializeObject(accountRecords));
                recordLoadFailed = false;
                return true;
            }
            catch (Exception ex)
            {
                accountRecords = previousRecords;
                log.Error("Failed to import JSON account data.", ex);
                return false;
            }
        }

        public string exportRecord()
        {
            return JsonConvert.SerializeObject(accountRecords);
        }
        #endregion

        #region 舊版格式轉換
        private bool TryAutoMigrateLegacyData(string raw) // 安全讀取舊 NRBF 帳號檔並升成 JSON
        {
            try
            {
                byte[] cipher;
                try
                {
                    cipher = Convert.FromBase64String(raw);
                }
                catch (FormatException)
                {
                    return false;
                }
                if (cipher.Length > 4 * 1024 * 1024)
                    return false;

                using (var stream = new MemoryStream(cipher))
                {
                    ClassRecord legacy = NrbfDecoder.DecodeClassRecord(stream);
                    if (!legacy.TypeNameMatches(typeof(AccountRecords)))
                        return false;

                    accountRecords = new Records
                    {
                        regionList = ReadLegacyList<string>(
                            legacy,
                            nameof(AccountRecords.regionList)
                        ),
                        accountList = ReadLegacyList<string>(
                            legacy,
                            nameof(AccountRecords.accountList)
                        ),
                        passwdList = ReadLegacyList<string>(
                            legacy,
                            nameof(AccountRecords.passwdList)
                        ),
                        verifyList = ReadLegacyList<string>(
                            legacy,
                            nameof(AccountRecords.verifyList)
                        ),
                        methodList = ReadLegacyList<int>(legacy, nameof(AccountRecords.methodList)),
                        autoLoginList = ReadLegacyList<bool>(
                            legacy,
                            nameof(AccountRecords.autoLoginList)
                        ),
                    };

                    accRecInit();
                    if (!storeRecord())
                        return false;

                    log.Info("Legacy account data auto-migrated to JSON format.");
                    System.Windows.MessageBox.Show(
                        System.Windows.Application.Current.TryFindResource(
                            "LegacyDataMigrateSuccess"
                        ) as string,
                        System.Windows.Application.Current.TryFindResource(
                            "LegacyDataMigrateTitle"
                        ) as string,
                        System.Windows.MessageBoxButton.OK,
                        System.Windows.MessageBoxImage.Information
                    );
                    return true;
                }
            }
            catch (Exception ex)
            {
                log.Error("Auto-migration of legacy data failed.", ex);
            }

            return false;
        }

        private static List<T> ReadLegacyList<T>(ClassRecord record, string memberName)
        {
            ClassRecord list = record.GetClassRecord(memberName);
            if (list == null)
                return null;
            if (!list.TypeNameMatches(typeof(List<T>)))
                throw new InvalidDataException($"Unexpected list type for {memberName}.");

            int count = list.GetInt32("_size");
            if (list.GetArrayRecord("_items") is not SZArrayRecord<T> items)
                throw new InvalidDataException($"Missing list data for {memberName}.");
            if (count < 0 || count > items.Length || items.Length > 100_000)
                throw new InvalidDataException($"Invalid list size for {memberName}.");

            return items.GetArray().Take(count).ToList();
        }
        #endregion
    }
}
