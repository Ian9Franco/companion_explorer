using System.Buffers.Binary;

namespace CompanionExplorer.Core;

/// <summary>
/// Cuánto dura una sola pasada de un GIF, sin mirar si el archivo pide loop.
/// La UI lo usa para volver al PNG cuando la animación termina.
/// </summary>
public static class GifPlayDuration
{
    public static int ReadMilliseconds(string path)
    {
        var data = File.ReadAllBytes(path);
        if (data.Length < 13 || data[0] != (byte)'G' || data[1] != (byte)'I' || data[2] != (byte)'F')
            throw new InvalidDataException("No es un GIF.");

        var packed = data[10];
        var i = 13;
        if ((packed & 0x80) != 0)
            i += 3 * (1 << ((packed & 7) + 1));

        var totalCentiseconds = 0;
        while (i < data.Length)
        {
            var block = data[i];
            if (block == 0x3B)
                break;

            if (block == 0x21)
            {
                if (i + 1 >= data.Length)
                    break;
                var label = data[i + 1];
                i += 2;
                if (label == 0xF9)
                {
                    if (i >= data.Length)
                        break;
                    var size = data[i];
                    if (i + 3 < data.Length)
                        totalCentiseconds += BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(i + 2));
                    i += size + 1;
                    if (i < data.Length && data[i] == 0)
                        i++;
                    continue;
                }

                i = SkipSubBlocks(data, i);
                continue;
            }

            if (block == 0x2C)
            {
                if (i + 10 >= data.Length)
                    break;
                var imagePacked = data[i + 9];
                i += 10;
                if ((imagePacked & 0x80) != 0)
                    i += 3 * (1 << ((imagePacked & 7) + 1));
                if (i >= data.Length)
                    break;
                i++;
                i = SkipSubBlocks(data, i);
                continue;
            }

            break;
        }

        if (totalCentiseconds <= 0)
            throw new InvalidDataException("El GIF no tiene duración.");

        return totalCentiseconds * 10;
    }

    private static int SkipSubBlocks(byte[] data, int i)
    {
        while (i < data.Length)
        {
            var size = data[i];
            i++;
            if (size == 0)
                break;
            i += size;
        }

        return i;
    }
}
