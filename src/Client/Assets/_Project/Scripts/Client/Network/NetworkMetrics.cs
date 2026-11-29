using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.InputSystem;
using _Project.Scripts.Shared.Protocol;
using Debug = UnityEngine.Debug;

[DisallowMultipleComponent]
public sealed class NetworkMetrics : MonoBehaviour
{
    [SerializeField] private NetworkClient networkClient;
    [SerializeField, Min(1)] private int sampleCount = 20;
    [SerializeField, Min(1)] private int timeoutMs = 5000;

    private readonly Stopwatch timer = new Stopwatch();
    private string pendingTag;
    private double? sample;

    public event Action MetricsUpdated;
    public bool IsMeasuring { get; private set; }
    public double? LastRttMs { get; private set; }
    public double? MedianRttMs { get; private set; }

    private void OnEnable()
    {
        if (networkClient == null)
        {
            Debug.LogError("Не назначен networkClient.", this);
            enabled = false;
            return;
        }

        networkClient.MessageReceived += HandleMessage;
    }

    private void OnDisable()
    {
        if (networkClient != null)
        {
            networkClient.MessageReceived -= HandleMessage;
        }
        ResetMetrics();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame)
        {
            TriggerRttSeries();
        }
    }

    public void ResetMetrics()
    {
        StopAllCoroutines();
        timer.Reset();
        pendingTag = null;
        sample = null;
        IsMeasuring = false;
        LastRttMs = null;
        MedianRttMs = null;
        MetricsUpdated?.Invoke();
    }

    public void TriggerRttSeries()
    {
        if (!isActiveAndEnabled || IsMeasuring || !networkClient.IsConnected)
        {
            return;
        }

        StartCoroutine(Measure(Math.Max(1, sampleCount)));
    }

    private IEnumerator Measure(int count)
    {
        IsMeasuring = true;
        LastRttMs = null;
        MedianRttMs = null;
        MetricsUpdated?.Invoke();

        var samples = new List<double>(count);
        var pause = new WaitForSecondsRealtime(0.05f);
        for (int i = 0; i < count; i++)
        {
            if (!networkClient.IsConnected)
            {
                break;
            }

            pendingTag = Guid.NewGuid().ToString("N");
            sample = null;
            timer.Restart();
            _ = networkClient.SendAsync(Message.Probe(pendingTag));

            while (!sample.HasValue && timer.ElapsedMilliseconds < timeoutMs && networkClient.IsConnected)
            {
                yield return null;
            }

            timer.Stop();
            pendingTag = null;
            if (!IsMeasuring || !networkClient.IsConnected)
            {
                break;
            }

            if (sample.HasValue)
            {
                samples.Add(sample.Value);
                LastRttMs = sample.Value;
                Debug.Log($"[Metrics] Проба #{i + 1} = {sample.Value:F2} мс");
                MetricsUpdated?.Invoke();
            }
            else
            {
                Debug.LogWarning($"[Metrics] Нет ответа на пробу #{i + 1} за {timeoutMs} мс.");
            }

            if (i + 1 < count)
            {
                yield return pause;
            }
        }

        if (!IsMeasuring)
        {
            yield break;
        }

        IsMeasuring = false;
        if (samples.Count > 0)
        {
            samples.Sort();
            int mid = samples.Count / 2;
            MedianRttMs = samples.Count % 2 == 0
                ? (samples[mid - 1] + samples[mid]) / 2
                : samples[mid];
            Debug.Log(
                $"[Metrics] ИТОГ: замеров={samples.Count}, без ответа={count - samples.Count}, " +
                $"медиана={MedianRttMs:F2} мс, минимум={samples[0]:F2} мс, " +
                $"максимум={samples[samples.Count - 1]:F2} мс"
                );
        }
        else
        {
            Debug.LogWarning("[Metrics] Нет успешных замеров.");
        }

        MetricsUpdated?.Invoke();
    }

    private void HandleMessage(Message message)
    {
        if (pendingTag == null || message.Type != "probe_ok" || message.Tag != pendingTag
            || !timer.IsRunning || timer.ElapsedMilliseconds >= timeoutMs)
        {
            return;
        }

        timer.Stop();
        sample = timer.Elapsed.TotalMilliseconds;
    }
}
