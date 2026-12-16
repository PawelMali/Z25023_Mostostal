using System;
using System.Collections.Generic;
using System.Text;
using Z25023_Mostostal.PlcCommunication.Models;

namespace Z25023_Mostostal.Tasks.Inbound_PLC_PC;

public interface IInboundTaskHandler
{
    // Numer taska (np. 50)
    int TaskId { get; }

    // Metoda wykonująca logikę taska
    // Zwraca true jeśli task zakończył się sukcesem, false w przypadku błędu
    // W przypadku błędu, Worker ustawi Error_Status = 2 w strukturze SiemensWriteData
    Task<InboundTaskResult> ExecuteAsync(int plcId, SiemensReadData statusData);
}
