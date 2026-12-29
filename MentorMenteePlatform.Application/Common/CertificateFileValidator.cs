namespace MentorMenteePlatform.Application.Common;

public static class CertificateFileValidator
{
    public static bool TryDetectContentType(ReadOnlySpan<byte> header, out string contentType)
    {
        if (header.Length >= 4 && header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46)
        {
            contentType = "application/pdf";
            return true;
        }

        if (header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
        {
            contentType = "image/jpeg";
            return true;
        }

        if (header.Length >= 8
            && header[0] == 0x89
            && header[1] == 0x50
            && header[2] == 0x4E
            && header[3] == 0x47
            && header[4] == 0x0D
            && header[5] == 0x0A
            && header[6] == 0x1A
            && header[7] == 0x0A)
        {
            contentType = "image/png";
            return true;
        }

        contentType = string.Empty;
        return false;
    }
}
