// Assets/Scripts/Readers/Flx100SurveyPointReader.cs
using System.Collections.Generic;
using BTP.Interfaces;
using GeospatialTesting;
using UnityEngine;

namespace BTP.Readers
{
    public class Flx100SurveyPointReader : ISurveyPointReader
    {
        private readonly IFLX100Device flx100Device;

        public Flx100SurveyPointReader(IFLX100Device flx100Device)
        {
            this.flx100Device = flx100Device;
        }

        public IEnumerator<BimData> ReadPoints()
        {
            while (flx100Device.IsConnected)
            {
                string data = flx100Device.ReadData();
                if (data != null)
                {
                    BimData bimData = ParseAndValidateData(data);
                    if (bimData != null)
                    {
                        yield return bimData;
                    }
                }
                // Yielding null here allows the coroutine to wait for the next frame.
                yield return null;
            }
        }

        private BimData ParseAndValidateData(string data)
        {
            if (string.IsNullOrEmpty(data))
            {
                return null;
            }

            string[] values = data.Split(',');
            if (values.Length != 4)
            {
                Debug.LogWarning($"Invalid data format from FLX100: {data}");
                return null;
            }

            // Further validation can be added here, e.g., check if the coordinates are valid numbers.

            return new BimData { ComponentName = values[0] };
        }
    }
}
