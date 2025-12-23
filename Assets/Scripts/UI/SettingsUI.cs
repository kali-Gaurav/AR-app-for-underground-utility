using GeospatialTesting.Configuration;
using UnityEngine;
using UnityEngine.UI;

namespace GeospatialTesting.UI
{
    public class SettingsUI : MonoBehaviour
    {
        public ProjectSettings projectSettings;
        public Dropdown dataSourceDropdown;

        void Start()
        {
            if (projectSettings == null || dataSourceDropdown == null)
            {
                Debug.LogError("ProjectSettings or DataSourceDropdown is not set in the Inspector.");
                return;
            }

            dataSourceDropdown.value = (int)projectSettings.dataSourceMode;
            dataSourceDropdown.onValueChanged.AddListener(OnDataSourceChanged);
        }

        public void OnDataSourceChanged(int index)
        {
            projectSettings.dataSourceMode = (DataSourceMode)index;
        }
    }
}
