using System.IO;
using Lidgren.Network;

// The pinned engine does not provide the newer message bounds helpers.
namespace Robust.Shared.Network;

public static class CMUNetMessageBounds
{
    // Long constants promote count multiplication before it can overflow an int.
    public const long MinSizeOfString = 1;
    public const long MinSizeOfVariableInt = 1;
    public const long SizeOfNetEntity = 4;
    public const long SizeOfGuid = 16;
    public const long SizeOfTimeSpan = 8;

    public static void AssertAtLeastSize(this NetIncomingMessage message, long size)
    {
        var remainingBits = message.LengthBits - message.Position;
        if (size < 0 || remainingBits < 0 || size > remainingBits / 8)
            throw new InvalidDataException("Message does not contain the requested amount of data.");
    }
}
