using System;
using System.Text;

namespace Beanfun
{
    static class LaunchData
    {
        private static readonly string[] Tables =
        {
            "bac987d65e432f10",
            "3bc4d5e6f2a79108",
            "cdbeaf9012456378",
            "4e6fb81a3c5d7092",
            "bdef1246789ac530",
            "5f82cb4093e71d6a",
            "df1468ace0357b92",
            "b50c61a4f93e82d7",
        };

        public sealed class LegacyOtpParams
        {
            public string Ppppp { get; set; }
            public string ServiceCode { get; set; }
            public string ServiceRegion { get; set; }
            public string ServiceAccount { get; set; }
            public string CreateTime { get; set; }
        }

        public static string DecodeLaunchData(string data, out LegacyOtpParams legacy)
        {
            legacy = null;
            string plaintext = Decode(data);
            if (plaintext == null)
                return null;

            var fields = new System.Collections.Generic.Dictionary<string, string>(
                System.StringComparer.Ordinal
            );
            foreach (string pair in plaintext.Split(';')[0].Split('&'))
            {
                if (string.IsNullOrEmpty(pair))
                    continue;
                int equals = pair.IndexOf('=');
                if (equals <= 0)
                    continue;
                fields[pair.Substring(0, equals)] = pair.Substring(equals + 1);
            }

            if (fields.TryGetValue("LaunchTicket", out string ticket))
                return !string.IsNullOrEmpty(ticket) ? ticket : null;

            if (
                fields.TryGetValue("ppppp", out string ppppp)
                && fields.TryGetValue("ServiceCode", out string serviceCode)
                && fields.TryGetValue("ServiceRegion", out string serviceRegion)
                && fields.TryGetValue("ServiceAccount", out string serviceAccount)
                && fields.TryGetValue("CreateTime", out string createTime)
            )
            {
                legacy = new LegacyOtpParams
                {
                    Ppppp = ppppp,
                    ServiceCode = serviceCode,
                    ServiceRegion = serviceRegion,
                    ServiceAccount = serviceAccount,
                    CreateTime = createTime,
                };
            }
            return null;
        }

        private static string Decode(string data)
        {
            if (string.IsNullOrEmpty(data))
                return null;

            int selector;
            try
            {
                selector = Convert.ToInt32(data[0].ToString(), 16); // 首字 hex 選替代表
            }
            catch
            {
                return null;
            }

            string rest = data.Substring(1);
            bool[] tried = new bool[Tables.Length];
            int[] order = new int[2 + Tables.Length];
            order[0] = selector % 4;
            order[1] = selector % Tables.Length;
            for (int i = 0; i < Tables.Length; i++)
                order[2 + i] = i;

            foreach (int tableIndex in order)
            {
                if (tried[tableIndex])
                    continue;
                tried[tableIndex] = true;
                string plaintext = DecodeWith(rest, selector, tableIndex);
                if (
                    plaintext != null
                    && (
                        plaintext.IndexOf("LaunchTicket=", StringComparison.Ordinal) >= 0
                        || plaintext.IndexOf("ppppp=", StringComparison.Ordinal) >= 0
                    )
                )
                    return plaintext; // 錯表只會得到雜訊，不會碰巧出現欄位名
            }
            return null;
        }

        private static string DecodeWith(string body, int selector, int tableIndex)
        {
            string table = Tables[tableIndex];
            var normalized = new StringBuilder(body.Length);
            for (int i = 0; i < body.Length; i++)
            {
                int idx = table.IndexOf(body[i]);
                if (idx < 0)
                    return null;
                normalized.Append(Convert.ToString(idx, 16));
            }

            int offset = selector + 1;
            if (normalized.Length < offset + 8)
                return null;

            string hex = normalized.ToString();
            string key = hex.Substring(offset, 8); // DES 金鑰 8 hex
            string cipherHex = hex.Substring(0, offset) + hex.Substring(offset + 8);
            return WCDESComp.DecryStrHex(cipherHex, key)?.Trim('\0');
        }

    }
}
