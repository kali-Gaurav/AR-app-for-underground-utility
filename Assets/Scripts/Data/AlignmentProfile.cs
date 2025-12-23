// Assets/Scripts/Data/AlignmentProfile.cs
using System;
using UnityEngine;

namespace BTP.Data
{
    [Serializable]
    public class AlignmentProfile
    {
        public string profileName;
        public Matrix4x4 transformationMatrix;
        public DateTime creationDate;
    }
}
