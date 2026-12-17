using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace PhasmoSoloXP.App;

internal sealed class SapiVoiceAssistant
{
    public Task SpeakAsync(string message, int volume, int rate)
    {
        if (!OperatingSystem.IsWindows())
            return Task.CompletedTask;

        return Task.Run(() => Speak(message, Math.Clamp(volume, 0, 100), Math.Clamp(rate, -5, 5)));
    }

    [SupportedOSPlatform("windows")]
    private static void Speak(string message, int volume, int rate)
    {
        var type = Type.GetTypeFromProgID("SAPI.SpVoice")
                   ?? throw new InvalidOperationException("Windows SAPI is unavailable.");
        object? voice = null;
        try
        {
            voice = Activator.CreateInstance(type)
                    ?? throw new InvalidOperationException("Could not initialize Windows SAPI.");
            dynamic synthesizer = voice;
            synthesizer.Volume = volume;
            synthesizer.Rate = rate;
            synthesizer.Speak(message);
        }
        finally
        {
            if (voice is not null && Marshal.IsComObject(voice))
                Marshal.FinalReleaseComObject(voice);
        }
    }
}
