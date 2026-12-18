using System.Collections.Concurrent;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Adawat.App;

/// <summary>
/// Shell icons for executable files, cached by path. Missing, protected or inaccessible files
/// return null so the row falls back to its glyph tile.
/// </summary>
internal static class ProgramIcon
{
    private static readonly ConcurrentDictionary<(string Path, int Pixels), ImageSource?> Cache = new();

    public static ImageSource? Get(string? path, int pixels = 40)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        return Cache.GetOrAdd((path, pixels), key =>
        {
            try
            {
                if (!File.Exists(key.Path)) return null;
                var source = ShellThumbnail.ForIcon(key.Path, key.Pixels) ?? ShellThumbnail.For(key.Path, key.Pixels * 2);
                return source;
            }
            catch (Exception)
            {
                return null;
            }
        });
    }
}
