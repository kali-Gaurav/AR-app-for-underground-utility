// Assets/Scripts/Interfaces/ISurveyPointReader.cs
using System.Collections.Generic;
using GeospatialTesting;

namespace BTP.Interfaces
{
    public interface ISurveyPointReader
    {
        IEnumerator<BimData> ReadPoints();
    }
}
