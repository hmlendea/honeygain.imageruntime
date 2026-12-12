using System;
using System.Formats.Tar;
using System.IO;
using System.Text;

using HoneyGain.ImageRuntime.UnitTests.TestUtilities;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.UnitTests.TestUtilities
{
    /// <summary>
    /// Builds tar archives that carry the entry shapes which <see cref="LayerArchiveFactory"/> does not produce.
    /// </summary>
    public static class LayerArchiveExtensions
    {
        /// <summary>
        /// Adds a directory entry to an archive.
        /// </summary>
        /// <param name="archive">The archive to extend.</param>
        /// <param name="name">The name of the directory entry.</param>
        /// <returns>The extended archive.</returns>
        public static byte[] WithDirectory(this byte[] archive, string name)
            => Append(archive, new PaxTarEntry(TarEntryType.Directory, name));

        /// <summary>
        /// Adds a symbolic link entry to an archive.
        /// </summary>
        /// <param name="archive">The archive to extend.</param>
        /// <param name="name">The name of the link entry.</param>
        /// <param name="target">The link target.</param>
        /// <returns>The extended archive.</returns>
        public static byte[] WithSymbolicLink(this byte[] archive, string name, string target)
            => Append(
                archive,
                new PaxTarEntry(TarEntryType.SymbolicLink, name)
                {
                    LinkName = target
                });

        /// <summary>
        /// Adds an entry whose mode marks it as executable.
        /// </summary>
        /// <param name="archive">The archive to extend.</param>
        /// <param name="name">The name of the entry.</param>
        /// <param name="content">The content of the entry.</param>
        /// <returns>The extended archive.</returns>
        public static byte[] WithExecutableFile(this byte[] archive, string name, string content)
            => Append(
                archive,
                new PaxTarEntry(TarEntryType.RegularFile, name)
                {
                    DataStream = new MemoryStream(Encoding.UTF8.GetBytes(content)),
                    Mode = (UnixFileMode)Convert.ToInt32("755", 8)
                });

        private static byte[] Append(byte[] archive, PaxTarEntry entry)
        {
            ArgumentNullException.ThrowIfNull(archive);

            using MemoryStream stream = new();

            stream.Write(archive);

            using (TarWriter writer = new(stream, TarEntryFormat.Pax, true))
            {
                writer.WriteEntry(entry);
            }

            return stream.ToArray();
        }
    }
}