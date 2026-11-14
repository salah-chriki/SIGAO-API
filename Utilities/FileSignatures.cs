namespace sigao.api.Utilities
{
    /// <summary>
    /// Does a file's content start the way its extension says it should? Uploads are accepted by extension
    /// (FileStorageService.AcceptedMimeType); without this check an executable or an HTML page renamed "cps.pdf" was
    /// stored and handed back to every reader of the dossier (security audit 2026-11-14).
    /// </summary>
    public static class FileSignatures
    {
        /// <summary>How many leading bytes <see cref="Matches"/> needs at most.</summary>
        public const int HeadLength = 1024;

        private static readonly byte[] Ole = [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];
        private static readonly byte[][] Zip = [[0x50, 0x4B, 0x03, 0x04], [0x50, 0x4B, 0x05, 0x06], [0x50, 0x4B, 0x07, 0x08]];
        private static readonly byte[] Pdf = "%PDF-"u8.ToArray();
        private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF];
        private static readonly byte[][] Gif = ["GIF87a"u8.ToArray(), "GIF89a"u8.ToArray()];
        private static readonly byte[] Bmp = "BM"u8.ToArray();
        private static readonly byte[] Rar = "Rar!"u8.ToArray();
        private static readonly byte[] SevenZip = [0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C];

        /// <param name="extension">The file name's extension, with its dot (".pdf")</param>
        /// <param name="head">The first bytes of the file (up to <see cref="HeadLength"/>)</param>
        public static bool Matches(string extension, ReadOnlySpan<byte> head) => extension.ToLowerInvariant() switch
        {
            // readers accept a PDF header anywhere in the first 1024 bytes
            ".pdf" => head.IndexOf(Pdf) >= 0,
            ".doc" or ".xls" or ".ppt" => head.StartsWith(Ole),
            ".docx" or ".xlsx" or ".pptx" or ".zip" => StartsWithAny(head, Zip),
            ".png" => head.StartsWith(Png),
            ".jpg" or ".jpeg" => head.StartsWith(Jpeg),
            ".gif" => StartsWithAny(head, Gif),
            ".bmp" => head.StartsWith(Bmp),
            ".rar" => head.StartsWith(Rar),
            ".7z" => head.StartsWith(SevenZip),
            // plain text: no NUL byte, which no text file has and every binary format does
            ".txt" or ".csv" => !head.Contains((byte)0),
            _ => false,
        };

        private static bool StartsWithAny(ReadOnlySpan<byte> head, byte[][] prefixes)
        {
            foreach (var prefix in prefixes)
                if (head.StartsWith(prefix)) return true;
            return false;
        }
    }
}
