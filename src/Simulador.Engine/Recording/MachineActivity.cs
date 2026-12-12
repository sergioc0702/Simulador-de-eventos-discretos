namespace Simulador.Engine.Recording;

public enum MachineActivity { Idle, Working, SettingUp, Blocked, Down, OffShift }

public readonly record struct ActivitySpan(double Start, double End, MachineActivity Activity, string? Stage = null);
