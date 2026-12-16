using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Z25023_Mostostal.PlcCommunication;
using Z25023_Mostostal.PlcCommunication.Models;
using Z25023_Mostostal_Cięcie.Core; // Wykorzystujemy silnik matematyczny z projektu cięcia

namespace Z25023_Mostostal.Tasks.Inbound_PLC_PC;

public class Task60_CalculateCuttingHandler : IInboundTaskHandler
{
    public int TaskId => 60;

    private readonly PlcDriverRegistry _driverRegistry;
    private readonly ILogger<Task60_CalculateCuttingHandler> _logger;

    public Task60_CalculateCuttingHandler(PlcDriverRegistry driverRegistry, ILogger<Task60_CalculateCuttingHandler> logger)
    {
        _driverRegistry = driverRegistry;
        _logger = logger;
    }

    public async Task<InboundTaskResult> ExecuteAsync(int plcId, SiemensReadData statusData)
    {
        _logger.LogInformation("Rozpoczęto obsługę Task 60 (Przeliczenie i optymalizacja pętli cięcia) dla PLC {PlcId}...", plcId);

        var driver = _driverRegistry.GetDriver(plcId);
        if (driver == null || !driver.IsConnected)
        {
            _logger.LogError("Błąd Task 60: Sterownik dla PLC {PlcId} jest rozłączony.", plcId);
            return false;
        }

        // 1. Pobranie aktualnego zlecenia z PLC.
        var currentOrder = await driver.ReadAreaAsync<SiemensOrderData>("ReadOrder");

        if (currentOrder == null || string.IsNullOrWhiteSpace(currentOrder.KOLZLEC.ToString()))
        {
            _logger.LogError("Błąd Task 60: Nie można pobrać danych ReadOrder ze sterownika.");
            return false;
        }

        try
        {
            // 2. Mapowanie parametrów technologicznych detalu.
            double length = Math.Round(currentOrder.DRZECZ_BBL, 2);
            double pitch = Math.Round(currentOrder.OCZKOL_CBS, 2);
            double marginLeft = Math.Round(currentOrder.PSKRAJDL_TEF, 2);
            double marginRight = Math.Round(currentOrder.PSKRAJDL2_DEF, 2);

            string typ = currentOrder.TYP?.ToString()?.Trim().ToLowerInvariant() ?? "";
            string tft = currentOrder.TFT?.ToString()?.Trim().ToLowerInvariant() ?? "";

            bool isSerration = typ.Contains("x5") || typ.Contains("x7");
            CuttingType cuttingType = tft == "bednarka t" ? CuttingType.T : CuttingType.P;

            // 3. Generowanie zweryfikowanej receptury produkcyjnej.
            var machineConfig = MachineConfig.Load() with { EnableSerration = isSerration };
            var detailConfig = new DetailConfig(length, marginLeft, marginRight, pitch, cuttingType);
            var logic = new ProductionLogic(machineConfig);

            var (_, steadyStateSteps) = logic.GenerateProductionRecipe(detailConfig);

            // 4. Przygotowanie struktury danych PLC.
            var cuttingData = new SiemensCuttingData();

            int stepsToTransfer = Math.Min(steadyStateSteps.Count, cuttingData.steps.Length);

            for (int j = 0; j < stepsToTransfer; j++)
            {
                var step = steadyStateSteps[j];

                cuttingData.steps[j].Lp = (short)(j + 1);
                cuttingData.steps[j].Delta = (float)step.StepDisplacement;
                cuttingData.steps[j].CutPosition = (float)step.CutTargetX;
                cuttingData.steps[j].Punch = (int)step.PunchesMask;
                cuttingData.steps[j].Cut = (short)(step.IsCutActive ? 1 : 0);
            }

            // 5. Transmisja zweryfikowanej pętli produkcyjnej do PLC.
            bool success = await driver.WriteAreaAsync("WriteCuttingData", cuttingData);

            if (success)
            {
                _logger.LogInformation("SUKCES Task 60: Przesłano {Count} kroków profilu cięcia dla zlecenia {OrderNo}.",
                    stepsToTransfer, currentOrder.KOLZLEC);

                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Wyjątek krytyczny w trakcie przetwarzania potoku Task 60 dla PLC {PlcId}", plcId);
            return false;
        }
    }
}