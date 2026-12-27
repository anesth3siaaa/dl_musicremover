using System;
using System.IO;

// Silences a compiled Source 2 .vsnd_c whose payload is an MP3 stream.
// Keeps every MP3 frame header (so length, duration and loop points are unchanged)
// and zeroes the side info + main data, which decodes to digital silence.
public static class Silence
{
    static readonly int[] BitrateV1L3 = { 0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320, 0 };
    static readonly int[] BitrateV2L3 = { 0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160, 0 };
    static readonly int[] RateV1 = { 44100, 48000, 32000, 0 };

    public static byte[] SilenceVsnd(byte[] src, out int frames)
    {
        frames = 0;
        var data = (byte[])src.Clone();
        int pos = (int)BitConverter.ToUInt32(data, 0); // resource header size; audio stream follows
        if (pos <= 0 || pos + 4 > data.Length || data[pos] != 0xFF || (data[pos + 1] & 0xE0) != 0xE0)
            throw new Exception("No MP3 stream found right after the resource header (offset " + pos + ")");

        while (pos + 4 <= data.Length)
        {
            if (data[pos] != 0xFF || (data[pos + 1] & 0xE0) != 0xE0) break;
            int ver = (data[pos + 1] >> 3) & 3;      // 3 = MPEG1, 2 = MPEG2, 0 = MPEG2.5
            int layer = (data[pos + 1] >> 1) & 3;    // 1 = Layer III
            bool crc = (data[pos + 1] & 1) == 0;
            int brIdx = (data[pos + 2] >> 4) & 15;
            int srIdx = (data[pos + 2] >> 2) & 3;
            int pad = (data[pos + 2] >> 1) & 1;
            if (layer != 1 || ver == 1 || brIdx == 0 || brIdx == 15 || srIdx == 3)
                throw new Exception("Unsupported MP3 frame at offset " + pos);
            int rate = RateV1[srIdx] >> (ver == 3 ? 0 : ver == 2 ? 1 : 2);
            int br = (ver == 3 ? BitrateV1L3[brIdx] : BitrateV2L3[brIdx]) * 1000;
            int len = (ver == 3 ? 144 : 72) * br / rate + pad;
            // Clear the CRC-protection flag so the (zeroed) CRC bytes are read as side info; frame size is unchanged.
            if (crc) data[pos + 1] |= 1;
            int end = Math.Min(pos + len, data.Length);
            for (int i = pos + 4; i < end; i++) data[i] = 0;
            frames++;
            pos += len;
        }
        if (frames == 0) throw new Exception("No frames silenced");
        return data;
    }
}
