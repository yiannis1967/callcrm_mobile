using System;
using System.Linq;
using System.Management; // Add reference or NuGet: System.Management

public static class BluetoothMicDetector
{
    /// <summary>
    /// Returns true if the selected capture device appears to be Bluetooth (HFP/HSP).
    /// We look for Bluetooth enumerator signatures in PnP IDs (BTHENUM, BTHHFENUM, BTH…).
    /// </summary>
    /// <param name="micFriendlyName">
    /// The friendly name you store/selected (e.g., "Headset (soundcore P40i)" or "Microphone (GENERAL - AUDIO)").
    /// A case-insensitive 'contains' match is used to resolve the PnP entity.
    /// </param>
    public static bool IsBluetoothMicByWmi(string micFriendlyName)
    {
        if (string.IsNullOrWhiteSpace(micFriendlyName))
            return false;

        try
        {
            // C# 7 - using(...) { ... }
            using (var searcher = new ManagementObjectSearcher(
                "SELECT Name, PNPDeviceID, HardwareID FROM Win32_PnPEntity WHERE ConfigManagerErrorCode = 0"))
            {
                foreach (ManagementObject mo in searcher.Get())
                {
                    string name = (mo["Name"] as string) ?? "";
                    if (name.IndexOf(micFriendlyName, StringComparison.OrdinalIgnoreCase) < 0)
                        continue;

                    string pnpId = (mo["PNPDeviceID"] as string) ?? "";
                    string[] hwIds = mo["HardwareID"] as string[] ?? new string[0];

                    // Look for Bluetooth enumerator IDs
                    if (ContainsAny(pnpId, "BTHHFENUM", "BTHENUM", "BTH#"))
                        return true;

                    foreach (string hw in hwIds)
                    {
                        if (ContainsAny(hw, "BTHHFENUM", "BTHENUM", "BTH#"))
                            return true;
                    }
                }
            }
        }
        catch
        {
            // ignore errors and just return false
        }

        return false;
    }

    public static bool IsBluetoothFriendlyName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;

        name = name.ToLowerInvariant();

        return
            name.Contains("bluetooth") ||
            name.Contains("hands-free") ||
            name.Contains("hands free") ||
            name.Contains("headset") ||
            name.Contains("ag audio") ||
            name.Contains("soundcore") ||
            name.Contains("buds") ||
            name.Contains("airpods") ||
            name.Contains("wh-") ||          // Sony
            name.Contains("jbl") ||          // JBL
            name.Contains("p40i") ||         // Your device
            name.Contains("hfp") ||
            name.Contains("hf audio");
    }

    private static bool ContainsAny(string s, params string[] needles)
    {
        if (string.IsNullOrEmpty(s)) return false;

        foreach (var n in needles)
            if (s.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

        return false;
    }

  
}