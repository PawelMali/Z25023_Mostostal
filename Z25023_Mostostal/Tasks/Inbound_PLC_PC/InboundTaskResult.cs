using Z25023_Mostostal.PlcCommunication.Models;

namespace Z25023_Mostostal.Tasks.Inbound_PLC_PC;

public sealed record InboundTaskResult(bool Success, PlcWriteUpdate? WriteUpdate = null)
{
    //Definiujemy własną niejawną konwersję typu bool na InboundTaskResult.
    public static implicit operator InboundTaskResult(bool success)
    {
        return new InboundTaskResult(success);
    }
}
