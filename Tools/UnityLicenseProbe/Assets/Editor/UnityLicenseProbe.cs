using UnityEngine;

public static class UnityLicenseProbe
{
    // Unity can execute this method only after the actual licensed editor has started.
    // No project source, secrets, activation files, device information or user data are accessed.
    public static void Check()
    {
        if (Application.unityVersion != "6000.7.1f1")
            throw new System.InvalidOperationException("Unexpected Editor version.");
        Debug.Log("UNITY_PERSONAL_PREFLIGHT_EDITOR_READY " + Application.unityVersion);
    }
}
