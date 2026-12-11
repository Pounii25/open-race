namespace OpenRace;

internal static class RaceHubHook
{
    public const string CallbackField = "OpenRaceApplyButtonColors";
    public const string StatusCallbackField = "OpenRaceWheelStatusReceived";
    public const string WheelServiceType =
        "Race_Hub_Scripts.Services.SteeringWheel.SteeringWheelCommunicationService";
    public const string DisplayWheelServiceType =
        "Race_Hub_Scripts.Services.SteeringWheel.SteeringWheelWithDisplayCommunicationService";
}
