using System;
using System.Linq;
using System.Text;

namespace WonderlandOnlineVDatGenerator
{
    /// <summary>
    /// 伺服器類型定義，包含 magic bytes、flags 和輸出檔名。
    /// </summary>
    public record ServerProfile(string Name, string Label, byte Magic0, byte Magic1, byte Flag0, byte Flag1, string OutputFileName)
    {
        public string MagicString => $"{(char)Magic0}{(char)Magic1}";
    }

    public static class VDatBuilder
    {
        public const int ItemRecordSize = 451; // 0x1C3

        /// <summary>已知伺服器設定檔。</summary>
        public static readonly ServerProfile[] Servers =
        {
            new("TW", "台服 (Taiwan)",    0x57, 0x4C, 0x8B, 0x05, "V_tw.Dat"),  // WL
            new("HK", "港服 (HK Rhodes)", 0x57, 0x52, 0xB1, 0x04, "V_WR.Dat"),  // WR
        };

        public static ServerProfile DefaultServer => Servers[0];

        /// <summary>
        /// 組建 V.Dat 二進位內容。
        /// 格式: [0:2]=magic [2:4]=flags [4]=payload長度 [5]=XOR金鑰 [6..]=version^key
        /// </summary>
        public static byte[] Build(string version, byte? key = null, ServerProfile? server = null)
        {
            server ??= DefaultServer;
            byte[] verBytes = Encoding.ASCII.GetBytes(version);
            byte[] result = new byte[6 + verBytes.Length];

            result[0] = server.Magic0;
            result[1] = server.Magic1;
            result[2] = server.Flag0;
            result[3] = server.Flag1;
            result[4] = (byte)verBytes.Length;

            byte xorKey = key ?? (byte)Random.Shared.Next(1, 256);
            result[5] = xorKey;

            for (int i = 0; i < verBytes.Length; i++)
                result[6 + i] = (byte)(verBytes[i] ^ xorKey);

            return result;
        }

        /// <summary>
        /// 解碼任意伺服器的 V.Dat，回傳版本字串。無效時回傳 null。
        /// </summary>
        public static string? Decode(byte[] data)
        {
            if (data == null || data.Length < 6)
                return null;

            // 接受任何已知的 magic bytes
            bool validMagic = Servers.Any(s => s.Magic0 == data[0] && s.Magic1 == data[1]);
            if (!validMagic)
                return null;

            int len = data[4];
            if (data.Length < 6 + len)
                return null;

            byte key = data[5];
            char[] chars = new char[len];
            for (int i = 0; i < len; i++)
                chars[i] = (char)(data[6 + i] ^ key);

            return new string(chars);
        }

        /// <summary>
        /// 根據 magic bytes 識別伺服器類型。
        /// </summary>
        public static ServerProfile? DetectServer(byte[] data)
        {
            if (data == null || data.Length < 2)
                return null;
            return Servers.FirstOrDefault(s => s.Magic0 == data[0] && s.Magic1 == data[1]);
        }

        /// <summary>
        /// 分析 Item.Dat 檔案大小，回傳物品數量。餘數不為零時回傳 -1。
        /// </summary>
        public static int GetItemCount(long fileSize)
        {
            if (fileSize <= 0 || fileSize % ItemRecordSize != 0)
                return -1;
            return (int)(fileSize / ItemRecordSize);
        }

        /// <summary>
        /// 格式化 V_tw.Dat 的 hex 預覽。
        /// </summary>
        public static string FormatPreview(byte[] data)
        {
            var sb = new StringBuilder();

            sb.Append("Hex: ");
            for (int i = 0; i < data.Length; i++)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(data[i].ToString("X2"));
            }
            sb.AppendLine();
            sb.AppendLine();

            sb.AppendLine("結構分析：");
            sb.AppendLine($"  [0-1]  Magic:    \"{(char)data[0]}{(char)data[1]}\"");
            sb.AppendLine($"  [2-3]  Flags:    0x{data[2]:X2} 0x{data[3]:X2}");
            sb.AppendLine($"  [4]    Length:   {data[4]}");
            sb.AppendLine($"  [5]    XOR Key:  0x{data[5]:X2}");

            sb.Append("  [6..]  Version:  \"");
            for (int i = 6; i < data.Length; i++)
                sb.Append((char)(data[i] ^ data[5]));
            sb.AppendLine("\"");

            return sb.ToString();
        }
    }
}
