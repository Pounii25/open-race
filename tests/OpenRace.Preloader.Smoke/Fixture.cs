using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Race_Hub_Scripts.SimSportsDevices.DataObjects.HumanInterfaceObjects;

namespace Race_Hub_Scripts.SimSportsDevices.DataObjects.HumanInterfaceObjects
{
    public sealed class HIO_LED
    {
        public int Color { get; private set; }
        public void SetColor(int color) => Color = color;
    }
}

namespace Race_Hub_Scripts.Services.SteeringWheel
{
    public sealed class SteeringWheelCommunicationService
    {
        private readonly List<HIO_LED> _steeringWheel = new() { new(), new() };

        [MethodImpl(MethodImplOptions.NoInlining)]
        public int[] SetAllLedColorsOnWheel()
        {
            for (int i = 0; i < _steeringWheel.Count; i++)
                _steeringWheel[i].SetColor(i + 10);

            return _steeringWheel.Select(led => led.Color).ToArray();
        }
    }

    public sealed class SteeringWheelWithDisplayCommunicationService
    {
        private readonly object _steeringWheel = new();
        public bool HasStatus { get; set; }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public void GetStatusPacket()
        {
            if (HasStatus)
                CheckAndLogStatusPacketErrors();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void CheckAndLogStatusPacketErrors() => System.GC.KeepAlive(_steeringWheel);
    }
}
