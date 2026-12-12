using System;
using System.Formats.Tar;
using System.IO;
using System.Text;

namespace HoneyGain.ImageRuntime.UnitTests.TestUtilities
{
    /// <summary>
    /// Describes one file that a synthetic layer archive contains.
    /// </summary>
    /// <param name="Name">The entry name inside the archive.</param>
    /// <param name="Content">The text content of the entry.</param>
    /// <param name="EntryType">The tar entry type.</param>
    /// <param name="LinkTarget">The link target of a link entry.</param>
    /// <param name="Mode">The Unix mode of the entry, or <c>UnixFileMode.None</c> to leave it unset.</param>
    public sealed record LayerEntry(
        string Name,
        string Content,
        TarEntryType EntryType = TarEntryType.RegularFile,
        string? LinkTarget = null,
        UnixFileMode Mode = UnixFileMode.None)
    {
        /// <summary>
        /// Builds the tar entry that this descriptor describes.
        /// </summary>
        /// <returns>The tar entry.</returns>
        internal PaxTarEntry ToTarEntry()
        {
            PaxTarEntry entry = new(EntryType, Name)
            {
                Mode = Mode
            };

            if (EntryType is TarEntryType.SymbolicLink or TarEntryType.HardLink)
            {
                string linkName = Content;

                if (LinkTarget is not null)
                {
                    linkName = LinkTarget;
                }

                entry.LinkName = linkName;

                return entry;
            }

            if (EntryType is TarEntryType.RegularFile)
            {
                entry.DataStream = new MemoryStream(Encoding.UTF8.GetBytes(Content));
            }

            return entry;
        }
    }
}