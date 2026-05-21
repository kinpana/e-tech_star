using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

public class RealSenseZoneUdpReceiver : MonoBehaviour
{
    [Serializable]
    public class RealSenseZonePacket
    {
        public bool present;
        public string zone;
        public float x;
        public float y;
        public float z;
        public double timestamp;
    }

    [Header("UDP")]
    [SerializeField] private int port = 50000;

    [Header("Timeout")]
    [SerializeField] private float lostTimeoutSeconds = 0.25f;

    [Header("Debug Object")]
    [SerializeField] private Transform debugTarget;
    [SerializeField] private float positionScale = 1.0f;
    [SerializeField] private Vector3 offset = Vector3.zero;

    [Header("Debug")]
    [SerializeField] private bool logDebug = false;

    private UdpClient udpClient;
    private IPEndPoint remoteEndPoint;
    private float lastReceiveTime = -999f;

    public bool IsPresent { get; private set; }
    public string Zone { get; private set; } = "NONE";
    public Vector3 LatestPosition { get; private set; }

    public bool HasRecentPacket
    {
        get
        {
            return Time.time - lastReceiveTime <= lostTimeoutSeconds;
        }
    }

    public bool HasObject
    {
        get
        {
            return HasRecentPacket && IsPresent;
        }
    }

    private void Start()
    {
        udpClient = new UdpClient(port);
        udpClient.Client.Blocking = false;
        remoteEndPoint = new IPEndPoint(IPAddress.Any, port);

        Debug.Log($"[RealSenseZoneUdpReceiver] Started on port {port}");
    }

    private void Update()
    {
        if (udpClient == null)
        {
            return;
        }

        byte[] latestData = null;

        while (udpClient.Available > 0)
        {
            latestData = udpClient.Receive(ref remoteEndPoint);
        }

        if (latestData == null)
        {
            return;
        }

        string json = Encoding.UTF8.GetString(latestData);

        RealSenseZonePacket packet;

        try
        {
            packet = JsonUtility.FromJson<RealSenseZonePacket>(json);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[RealSenseZoneUdpReceiver] Invalid JSON: {e.Message}");
            return;
        }

        lastReceiveTime = Time.time;

        IsPresent = packet.present;
        Zone = string.IsNullOrEmpty(packet.zone) ? "NONE" : packet.zone;
        LatestPosition = new Vector3(packet.x, packet.y, packet.z);

        if (debugTarget != null && IsPresent)
        {
            debugTarget.localPosition = offset + LatestPosition * positionScale;
        }

        if (logDebug)
        {
            Debug.Log($"[RealSenseZoneUdpReceiver] present={IsPresent}, zone={Zone}, pos={LatestPosition}");
        }
    }

    private void OnApplicationQuit()
    {
        udpClient?.Close();
        udpClient = null;
    }
}