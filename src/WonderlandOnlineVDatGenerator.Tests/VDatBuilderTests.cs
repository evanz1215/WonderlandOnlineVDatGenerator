using System.Linq;
using Xunit;

namespace WonderlandOnlineVDatGenerator.Tests
{
    public class VDatBuilderTests
    {
        private static readonly ServerProfile TW = VDatBuilder.Servers[0];
        private static readonly ServerProfile HK = VDatBuilder.Servers[1];

        // ═══ Build ═══

        [Fact]
        public void Build_ShouldStartWithWLMagic()
        {
            byte[] result = VDatBuilder.Build("2897675");

            Assert.Equal((byte)'W', result[0]);
            Assert.Equal((byte)'L', result[1]);
        }

        [Fact]
        public void Build_ShouldHaveFixedFlags()
        {
            byte[] result = VDatBuilder.Build("2897675");

            Assert.Equal(0x8B, result[2]);
            Assert.Equal(0x05, result[3]);
        }

        [Fact]
        public void Build_ShouldSetCorrectPayloadLength()
        {
            byte[] result = VDatBuilder.Build("2897675");

            Assert.Equal(7, result[4]); // "2897675" = 7 chars
        }

        [Fact]
        public void Build_TotalLengthShouldBe6PlusVersionLength()
        {
            byte[] result = VDatBuilder.Build("2897675");

            Assert.Equal(13, result.Length); // 6 header + 7 version
        }

        [Fact]
        public void Build_WithSpecificKey_ShouldUseProvidedKey()
        {
            byte[] result = VDatBuilder.Build("2897675", key: 0xAB);

            Assert.Equal(0xAB, result[5]);
        }

        [Fact]
        public void Build_XorPayloadShouldDecodeToOriginalVersion()
        {
            byte[] result = VDatBuilder.Build("2897675", key: 0x9F);

            byte key = result[5];
            char[] decoded = new char[result[4]];
            for (int i = 0; i < decoded.Length; i++)
                decoded[i] = (char)(result[6 + i] ^ key);

            Assert.Equal("2897675", new string(decoded));
        }

        [Fact]
        public void Build_RandomKey_ShouldNeverBeZero()
        {
            // Run multiple times to check randomness constraint
            for (int i = 0; i < 100; i++)
            {
                byte[] result = VDatBuilder.Build("123");
                Assert.NotEqual(0, result[5]);
            }
        }

        [Fact]
        public void Build_DifferentKeys_SamePlaintext()
        {
            byte[] r1 = VDatBuilder.Build("2897675", key: 0x9F);
            byte[] r2 = VDatBuilder.Build("2897675", key: 0xFB);

            // Different encrypted bytes
            Assert.NotEqual(r1[6], r2[6]);

            // But both decode to the same version
            Assert.Equal(VDatBuilder.Decode(r1), VDatBuilder.Decode(r2));
        }

        // ═══ Decode ═══

        [Fact]
        public void Decode_ShouldReturnOriginalVersion()
        {
            byte[] vdat = VDatBuilder.Build("2897675", key: 0x42);

            string? decoded = VDatBuilder.Decode(vdat);

            Assert.Equal("2897675", decoded);
        }

        [Fact]
        public void Decode_RealVtwDat_ShouldReturn2897675()
        {
            // Actual V_tw.Dat bytes from the game
            byte[] realDat = { 0x57, 0x4C, 0x8B, 0x05, 0x07, 0x9F, 0xAD, 0xA7, 0xA6, 0xA8, 0xA9, 0xA8, 0xAA };

            string? decoded = VDatBuilder.Decode(realDat);

            Assert.Equal("2897675", decoded);
        }

        [Fact]
        public void Decode_RealVtwDatBak_ShouldReturn2897675()
        {
            // Actual V_tw.Dat.Bak bytes (different key, same version)
            byte[] realBak = { 0x57, 0x4C, 0x8B, 0x05, 0x07, 0xFB, 0xC9, 0xC3, 0xC2, 0xCC, 0xCD, 0xCC, 0xCE };

            string? decoded = VDatBuilder.Decode(realBak);

            Assert.Equal("2897675", decoded);
        }

        [Fact]
        public void Decode_NullData_ShouldReturnNull()
        {
            Assert.Null(VDatBuilder.Decode(null!));
        }

        [Fact]
        public void Decode_TooShort_ShouldReturnNull()
        {
            Assert.Null(VDatBuilder.Decode(new byte[] { 0x57, 0x4C }));
        }

        [Fact]
        public void Decode_BadMagic_ShouldReturnNull()
        {
            byte[] bad = { 0x00, 0x00, 0x8B, 0x05, 0x01, 0xFF, 0x30 };

            Assert.Null(VDatBuilder.Decode(bad));
        }

        [Fact]
        public void Decode_TruncatedPayload_ShouldReturnNull()
        {
            // Header says length=7 but only 2 payload bytes
            byte[] truncated = { 0x57, 0x4C, 0x8B, 0x05, 0x07, 0x9F, 0xAD, 0xA7 };

            Assert.Null(VDatBuilder.Decode(truncated));
        }

        // ═══ Build → Decode roundtrip ═══

        [Theory]
        [InlineData("2897675")]
        [InlineData("0")]
        [InlineData("123456789")]
        [InlineData("9999999")]
        public void BuildThenDecode_Roundtrip(string version)
        {
            byte[] vdat = VDatBuilder.Build(version);
            string? decoded = VDatBuilder.Decode(vdat);

            Assert.Equal(version, decoded);
        }

        // ═══ Multi-Server Build ═══

        [Fact]
        public void Build_HK_ShouldStartWithWRMagic()
        {
            byte[] result = VDatBuilder.Build("3446091", server: HK);

            Assert.Equal((byte)'W', result[0]);
            Assert.Equal((byte)'R', result[1]);
            Assert.Equal(0xB1, result[2]);
            Assert.Equal(0x04, result[3]);
        }

        [Theory]
        [InlineData(0)] // TW
        [InlineData(1)] // HK
        public void Build_AllServers_Roundtrip(int serverIndex)
        {
            var server = VDatBuilder.Servers[serverIndex];
            byte[] vdat = VDatBuilder.Build("2897675", server: server);
            string? decoded = VDatBuilder.Decode(vdat);

            Assert.Equal("2897675", decoded);
        }

        // ═══ Decode Multi-Server ═══

        [Fact]
        public void Decode_RealVWRDat_ShouldDecode()
        {
            // WR magic (0x57 0x52), key=0x84, version="3446091"
            byte[] wrDat = VDatBuilder.Build("3446091", key: 0x84, server: HK);

            string? decoded = VDatBuilder.Decode(wrDat);

            Assert.Equal("3446091", decoded);
        }

        // ═══ DetectServer ═══

        [Fact]
        public void DetectServer_WL_ShouldReturnTW()
        {
            byte[] data = VDatBuilder.Build("123", server: TW);
            var detected = VDatBuilder.DetectServer(data);

            Assert.NotNull(detected);
            Assert.Equal("TW", detected!.Name);
        }

        [Fact]
        public void DetectServer_WR_ShouldReturnHK()
        {
            byte[] data = VDatBuilder.Build("123", server: HK);
            var detected = VDatBuilder.DetectServer(data);

            Assert.NotNull(detected);
            Assert.Equal("HK", detected!.Name);
        }

        [Fact]
        public void DetectServer_Unknown_ShouldReturnNull()
        {
            byte[] data = { 0x00, 0x00, 0x8B, 0x05, 0x01, 0xFF, 0x30 };
            Assert.Null(VDatBuilder.DetectServer(data));
        }

        [Fact]
        public void DetectServer_Null_ShouldReturnNull()
        {
            Assert.Null(VDatBuilder.DetectServer(null!));
        }

        // ═══ ServerProfile ═══

        [Fact]
        public void Servers_ShouldHaveTwoEntries()
        {
            Assert.Equal(2, VDatBuilder.Servers.Length);
        }

        [Fact]
        public void ServerProfile_MagicString_ShouldMatch()
        {
            Assert.Equal("WL", TW.MagicString);
            Assert.Equal("WR", HK.MagicString);
        }

        // ═══ GetItemCount ═══

        [Fact]
        public void GetItemCount_ValidSize_ShouldReturnCorrectCount()
        {
            Assert.Equal(6425, VDatBuilder.GetItemCount(2897675));
        }

        [Fact]
        public void GetItemCount_SingleRecord_ShouldReturn1()
        {
            Assert.Equal(1, VDatBuilder.GetItemCount(451));
        }

        [Fact]
        public void GetItemCount_NotDivisible_ShouldReturnNegative()
        {
            Assert.Equal(-1, VDatBuilder.GetItemCount(2897676));
        }

        [Fact]
        public void GetItemCount_Zero_ShouldReturnNegative()
        {
            Assert.Equal(-1, VDatBuilder.GetItemCount(0));
        }

        [Fact]
        public void GetItemCount_Negative_ShouldReturnNegative()
        {
            Assert.Equal(-1, VDatBuilder.GetItemCount(-1));
        }

        // ═══ FormatPreview ═══

        [Fact]
        public void FormatPreview_ShouldContainHexDump()
        {
            byte[] vdat = VDatBuilder.Build("2897675", key: 0x9F);

            string preview = VDatBuilder.FormatPreview(vdat);

            Assert.Contains("Hex:", preview);
            Assert.Contains("57 4C 8B 05", preview); // WL magic + flags
        }

        [Fact]
        public void FormatPreview_ShouldContainDecodedVersion()
        {
            byte[] vdat = VDatBuilder.Build("2897675", key: 0x9F);

            string preview = VDatBuilder.FormatPreview(vdat);

            Assert.Contains("\"2897675\"", preview);
        }

        [Fact]
        public void FormatPreview_ShouldShowStructureBreakdown()
        {
            byte[] vdat = VDatBuilder.Build("2897675", key: 0x9F);

            string preview = VDatBuilder.FormatPreview(vdat);

            Assert.Contains("Magic:", preview);
            Assert.Contains("Flags:", preview);
            Assert.Contains("Length:", preview);
            Assert.Contains("XOR Key:", preview);
            Assert.Contains("Version:", preview);
        }
    }
}
