using System.Collections.Generic;

namespace GeospatialTesting
{
    public class LiveDataUpdate
    {
        public List<LiveCoordinateData> LiveData { get; }

        public LiveDataUpdate(List<LiveCoordinateData> liveData)
        {
            LiveData = liveData;
        }
    }
}
