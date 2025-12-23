// In file: Assets/MVP_Scripts/FLX100_Manager.cs
using UnityEngine;
using System.Collections;
using UnityEngine.Networking;
using System;

// A simple data structure for the parsed GNSS data.
public struct GNSSData
{
    public double Easting;
    public double Northing;
    public double Elevation;
    public bool IsValid;
}

public class FLX100_Manager : MonoBehaviour
{
    [Header("Configuration")]
    public DeviceSettings settings;

    // Public property to let other scripts know the connection status.
    public bool IsConnected { get; private set; } = false;

    // Event to broadcast new data. The Alignment_Manager will listen to this.
    public static event Action<GNSSData> OnGNSSDataReceived;

    private void Start()
    {
        if (settings == null)
        {
            Debug.LogError("DeviceSettings not assigned to FLX100_Manager!");
            return;
        }
        // Start trying to connect and get data.
        StartCoroutine(StreamDataCoroutine());
    }

    private IEnumerator StreamDataCoroutine()
    {
        string url = $"http://{settings.Flx100_IPAddress}:{settings.Flx100_Port}/coordinates";
        Debug.Log($"[FLX100_MVP] Attempting to stream from: {url}");

        while (true)
        {
            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    IsConnected = true;
                    // Try to parse the data. The server should return JSON like:
                    // { "easting": 123.45, "northing": 678.90, "elevation": 10.0 }
                    try
                    {
                        var text = request.downloadHandler.text;
                        var jsonData = JsonUtility.FromJson<GNSSData>(text);
                        jsonData.IsValid = true;
                        OnGNSSDataReceived?.Invoke(jsonData); // Broadcast the new data.
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning($"[FLX100_MVP] Error parsing data: {e.Message}");
                    }
                }
                else
                {
                    IsConnected = false;
                    Debug.LogWarning($"[FLX100_MVP] Connection error: {request.error}");
                }
            }
            // Wait for 1 second before trying again.
            yield return new WaitForSeconds(1.0f);
        }
    }
}
