using System;
using System.Runtime.InteropServices;
using AutomatedSolutions.ASCommStd.SI.S7.Data;

namespace Z25023_Mostostal.PlcCommunication.Models
{
    [StructLayout(LayoutKind.Sequential)]
    public class SiemensWriteData : UDT
    {
        public Int16 Life;
        public UInt16 Task_Counter;
        public Int16 Task_Recived_From_PC;
        public Int16 Task_Confirm_From_PC;
        public UInt16 Task_Succes_Counter;
        public Int16 Error_Status;
        public Int16 Last_Part_Counter;
        public Int16 Reserve2;
        public Int16 Reserve3;
        public Int16 Reserve4;
        public Int16 Reserve5;
    }
}
