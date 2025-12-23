// Assets/Scripts/Interaction/SurveyPointSelector.cs
using BTP.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BTP.Interaction
{
    public class SurveyPointSelector : MonoBehaviour, IPointerClickHandler
    {
        public string pointName;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (BimInfoUI.Instance != null)
            {
                BimInfoUI.Instance.ShowInfo(pointName);
            }
            else
            {
                Debug.LogError("BimInfoUI instance not found in the scene.");
            }
        }
    }
}
