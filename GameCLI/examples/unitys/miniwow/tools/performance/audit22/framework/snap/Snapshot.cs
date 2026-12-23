using System.Runtime.InteropServices;
using System.Text;

namespace SnapSurvey;

/// <summary>Reads the queried snapshot container from local Unity 2022.3 captures.</summary>
internal sealed class Snapshot : IDisposable
{
    private const uint Layout = 0x20170724;
    private readonly FileStream stream;
    private readonly BinaryReader reader;
    private readonly long[] entries;
    private readonly Block[] blocks;

    private readonly record struct Block(long Chunk, long Size, long[] Parts);
    private readonly record struct Entry(int Format, int Block, int Meta, long Value);

    public Snapshot(string file)
    {
        stream = File.OpenRead(file);
        reader = new BinaryReader(stream);
        Require(BitConverter.IsLittleEndian && reader.ReadUInt32() == 0xAEABCDCD);
        stream.Position = stream.Length - 12;
        long directory = reader.ReadInt64();
        Require(reader.ReadUInt32() == 0xABCDCDAE);
        stream.Position = directory;
        Require(reader.ReadUInt32() == 0xCDCDAEAB && reader.ReadUInt32() == Layout);
        long table = reader.ReadInt64();
        entries = Offsets(reader.ReadInt32());
        stream.Position = table;
        Require(reader.ReadUInt32() == Layout);
        var offsets = Offsets(reader.ReadInt32());
        blocks = new Block[offsets.Length];
        for (int i = 0; i < blocks.Length; i++)
        {
            stream.Position = offsets[i];
            var chunk = reader.ReadInt64();
            var size = reader.ReadInt64();
            Require(chunk > 0 && size >= 0 && size <= stream.Length);
            blocks[i] = new Block(chunk, size, Offsets(checked((int)Math.Ceiling((double)size / chunk))));
        }
    }

    private static void Require(bool condition)
    {
        if (!condition)
            throw new InvalidDataException("Unsupported or incomplete snapshot.");
    }

    private long[] Offsets(int count)
    {
        Require(count >= 0 && count <= (stream.Length - stream.Position) / 8);
        var result = new long[count];
        stream.ReadExactly(MemoryMarshal.AsBytes(result.AsSpan()));

        return result;
    }

    private Entry EntryFor(int id)
    {
        if (id >= entries.Length || entries[id] == 0)
            return default;

        stream.Position = entries[id];
        var header = new Entry(reader.ReadUInt16(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt64());
        Require(header.Block >= 0 && header.Block < blocks.Length && header.Meta >= 0);

        return header;
    }

    private byte[] Bytes(int blockId, long start, long size)
    {
        var block = blocks[blockId];
        Require(size >= 0 && size <= Array.MaxLength && start >= 0 && start <= block.Size - size);
        var data = GC.AllocateUninitializedArray<byte>((int)size);
        int copied = 0;
        while (copied < size)
        {
            long local = start % block.Chunk;
            long fileOffset = block.Parts[start / block.Chunk] + local;
            int length = checked((int)Math.Min(size - copied, block.Chunk - local));
            if (stream.Position != fileOffset)
                stream.Position = fileOffset;

            stream.ReadExactly(data.AsSpan(copied, length));
            start += length;
            copied += length;
        }

        return data;
    }

    public byte[] Data(int id)
    {
        var item = EntryFor(id);

        return item.Format switch
        {
            0 => [],
            1 => Bytes(item.Block, item.Value, item.Meta),
            2 => Bytes(item.Block, 0, (item.Value & 0xffffffffL) * item.Meta),
            _ => throw new InvalidDataException($"Expected fixed entry {id}.")
        };
    }

    public T[] Fixed<T>(int id) where T : unmanaged =>
        MemoryMarshal.Cast<byte, T>(Data(id)).ToArray();

    public byte[][] Rows(int id)
    {
        var item = EntryFor(id);
        if (item.Format == 0)
            return [];

        Require(item.Format == 3);
        var ends = Offsets(item.Meta);
        var rows = new byte[item.Meta][];
        long start = item.Value;
        for (int i = 0; i < rows.Length; i++)
        {
            rows[i] = Bytes(item.Block, start, ends[i] - start);
            start = ends[i];
        }

        return rows;
    }

    public string[] Names(int id) =>
        Rows(id).Select(bytes => Encoding.UTF8.GetString(bytes).TrimEnd('\0')).ToArray();

    public void Dispose() => reader.Dispose();
}
