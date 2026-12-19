using System.Buffers.Binary;

namespace Qhlc.Core.Nts;

/// <summary>供二进制资源解析器按小端序读取定长数字。</summary>
public static class NtsBuf
{
    public static ushort ReadU16Le(ReadOnlySpan<byte> s, int offset) =>
        BinaryPrimitives.ReadUInt16LittleEndian(s.Slice(offset));

    public static uint ReadU32Le(ReadOnlySpan<byte> s, int offset) =>
        BinaryPrimitives.ReadUInt32LittleEndian(s.Slice(offset));
}
