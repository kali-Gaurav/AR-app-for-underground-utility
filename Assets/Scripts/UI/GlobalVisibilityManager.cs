using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages the visibility of the currently active model.
/// This script should be placed on a persistent GameObject in the scene (e.g., a UIManager).
/// </summary>
public class GlobalVisibilityManager : MonoBehaviour
{
    public static GlobalVisibilityManager Instance { get; private set; }

    [Tooltip("The slider that controls the visibility of the active model.")]
    public Slider visibilitySlider;
    private GameObject _targetModel;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    void Start()
    {
        if (visibilitySlider != null)
        {
            visibilitySlider.onValueChanged.AddListener(OnVisibilitySliderChanged);
        }
        else
        {
            Debug.LogError("GlobalVisibilityManager: Visibility Slider is not assigned.", this);
        }
    }

    /// <summary>
    /// Sets the model that the visibility slider will control.
    /// </summary>
    /// <param name="model">The parent GameObject of the model.</param>
    public void SetTargetModel(GameObject model)
    {
        _targetModel = model;

        // Set the slider's initial value based on the new target model's visibility.
        // This will find the first VisibilityController in the model and use its alpha.
        if (_targetModel != null)
        {
            VisibilityController vc = _targetModel.GetComponentInChildren<VisibilityController>();
            if (vc != null && visibilitySlider != null)
            {
                Renderer rend = vc.GetComponent<Renderer>();
                if (rend != null)
                {
                    visibilitySlider.value = rend.material.color.a;
                }
            }
        }
    }

    /// <summary>
    /// Called when the visibility slider's value changes.
    /// This method updates the visibility of all objects with a VisibilityController
    /// that are children of the currently targeted model.
    /// </summary>
    /// <param name="value">The new alpha value from the slider.</param>
    void OnVisibilitySliderChanged(float value)
    {
        if (_targetModel == null)
        {
            return;
        }

        // Find all VisibilityController components in the children of the active model
        VisibilityController[] controllers = _targetModel.GetComponentsInChildren<VisibilityController>();
        foreach (var controller in controllers)
        {
            controller.SetVisibility(value);
        }
    }
}
