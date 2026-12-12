namespace Aperture.Domain.Rules
{
    /// <summary>B2 pure binary image header validation (PNG & JPEG magic bytes, dimensions, and 400 KB limit) with zero external packages.</summary>
    public static class ImageHeaderRules
    {
        public const int MaxBytes = 409600;

        public static bool TryInspect(byte[] bytes, out string contentType, out int width, out int height)
        {
            contentType = "";
            width = 0;
            height = 0;
            if (bytes == null || bytes.Length < 10 || bytes.Length > MaxBytes) return false;

            // PNG: 8-byte signature + IHDR chunk (width @ 16, height @ 20, big-endian uint32)
            if (bytes.Length >= 24
                && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47
                && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A
                && bytes[12] == (byte)'I' && bytes[13] == (byte)'H' && bytes[14] == (byte)'D' && bytes[15] == (byte)'R')
            {
                width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
                height = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
                if (width <= 0 || height <= 0) return false;
                contentType = "image/png";
                return true;
            }

            // JPEG: FF D8 FF followed by marker segments until SOF0..SOF15 (excluding DHT C4, JPG C8, DAC CC)
            if (bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            {
                var i = 2;
                while (i + 3 < bytes.Length)
                {
                    if (bytes[i] != 0xFF) return false;
                    while (i < bytes.Length && bytes[i] == 0xFF) i++;
                    if (i >= bytes.Length) break;
                    var marker = bytes[i++];
                    if (marker == 0xD8 || marker == 0xD9 || marker == 0x01 || (marker >= 0xD0 && marker <= 0xD7))
                        continue;
                    if (i + 1 >= bytes.Length) break;
                    var segLen = (bytes[i] << 8) | bytes[i + 1];
                    if (segLen < 2 || i + segLen > bytes.Length) return false;

                    var isSof = marker >= 0xC0 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC;
                    if (isSof && segLen >= 7 && i + 6 < bytes.Length)
                    {
                        height = (bytes[i + 3] << 8) | bytes[i + 4];
                        width = (bytes[i + 5] << 8) | bytes[i + 6];
                        if (width <= 0 || height <= 0) return false;
                        contentType = "image/jpeg";
                        return true;
                    }
                    i += segLen;
                }
            }

            return false;
        }
    }
}
