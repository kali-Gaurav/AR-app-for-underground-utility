using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Manages multiple location providers and selects the best one available.
/// Implements automatic fallback and provider switching.
/// </summary>
public class LocationProviderManager : MonoBehaviour
{
    public static LocationProviderManager Instance { get; private set; }

    [Header("Provider Priorities")]
    [Tooltip("Order of preference for location providers. Higher index = higher priority.")]
    [SerializeField]
    private string[] _providerPriority = new string[] { "RTK", "ARCore Geospatial", "Phone GPS" };

    [Header("Provider Instances")]
    [SerializeField]
    private RTKProvider _rtkProvider;
    [SerializeField]
    private ARCoreGeospatialProvider _arCoreProvider;
    [SerializeField]
    private PhoneGPSProvider _phoneGPSProvider;

    private ILocationProvider _currentProvider;
    private Dictionary<string, ILocationProvider> _providers = new Dictionary<string, ILocationProvider>();

    public event Action<ILocationProvider> OnProviderChanged;
    public event Action<GeoCoordinate> OnLocationUpdate;

    public ILocationProvider CurrentProvider => _currentProvider;
    public string CurrentProviderName => _currentProvider?.ProviderName ?? "None";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        InitializeProviders();
    }

    private void Start()
    {
        SelectBestProvider();
    }

    private void Update()
    {
        // Update providers that need per-frame updates
        if (_phoneGPSProvider != null) _phoneGPSProvider.Update();
        if (_arCoreProvider != null) _arCoreProvider.Update();
    }

    private void OnDestroy()
    {
        StopCurrentProvider();
    }

    private void InitializeProviders()
    {
        // Create provider instances if not assigned
        if (_rtkProvider == null) _rtkProvider = new RTKProvider();
        if (_arCoreProvider == null) _arCoreProvider = new ARCoreGeospatialProvider();
        if (_phoneGPSProvider == null) _phoneGPSProvider = new PhoneGPSProvider();

        // Add to dictionary
        _providers["RTK"] = _rtkProvider;
        _providers["ARCore Geospatial"] = _arCoreProvider;
        _providers["Phone GPS"] = _phoneGPSProvider;

        // Subscribe to provider events
        foreach (var provider in _providers.Values)
        {
            provider.OnProviderStateChanged += OnProviderStateChanged;
            provider.OnLocationUpdate += OnProviderLocationUpdate;
        }
    }

    /// <summary>
    /// Selects the best available provider based on priority and availability.
    /// </summary>
    public void SelectBestProvider()
    {
        ILocationProvider bestProvider = null;

        foreach (string providerName in _providerPriority)
        {
            if (_providers.TryGetValue(providerName, out ILocationProvider provider))
            {
                // For now, just check if it's not in error state
                // In future, could check accuracy, availability, etc.
                if (provider.CurrentState != ProviderState.Error)
                {
                    bestProvider = provider;
                    break;
                }
            }
        }

        if (bestProvider != null && bestProvider != _currentProvider)
        {
            SwitchToProvider(bestProvider);
        }
        else if (bestProvider == null)
        {
            Debug.LogWarning("LocationProviderManager: No suitable provider found!");
        }
    }

    /// <summary>
    /// Forces switching to a specific provider by name.
    /// </summary>
    public void SwitchToProvider(string providerName)
    {
        if (_providers.TryGetValue(providerName, out ILocationProvider provider))
        {
            SwitchToProvider(provider);
        }
        else
        {
            Debug.LogError($"LocationProviderManager: Provider '{providerName}' not found!");
        }
    }

    private void SwitchToProvider(ILocationProvider newProvider)
    {
        if (newProvider == _currentProvider) return;

        // Stop current provider
        StopCurrentProvider();

        // Start new provider
        _currentProvider = newProvider;
        _currentProvider.Start();

        Debug.Log($"LocationProviderManager: Switched to provider '{newProvider.ProviderName}'");
        OnProviderChanged?.Invoke(newProvider);
    }

    private void StopCurrentProvider()
    {
        if (_currentProvider != null)
        {
            _currentProvider.Stop();
        }
    }

    private void OnProviderStateChanged(ProviderState state)
    {
        // If current provider fails, try to find a better one
        if (_currentProvider != null && state == ProviderState.Error)
        {
            Debug.LogWarning($"LocationProviderManager: Current provider '{_currentProvider.ProviderName}' entered error state. Attempting fallback.");
            SelectBestProvider();
        }
    }

    private void OnProviderLocationUpdate(GeoCoordinate coordinate)
    {
        // Forward location updates to listeners
        OnLocationUpdate?.Invoke(coordinate);
    }

    /// <summary>
    /// Gets all available providers and their states.
    /// </summary>
    public Dictionary<string, ProviderState> GetProviderStates()
    {
        var states = new Dictionary<string, ProviderState>();
        foreach (var kvp in _providers)
        {
            states[kvp.Key] = kvp.Value.CurrentState;
        }
        return states;
    }
}
