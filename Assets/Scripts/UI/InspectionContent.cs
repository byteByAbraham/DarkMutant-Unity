using System;
using UnityEngine;

namespace DarkMutant
{
    [Serializable]
    public struct InspectionContent
    {
        public string title;
        [TextArea] public string description;
        [TextArea(3, 16)] public string documentText;
        [Tooltip("Prefab, modelo o elemento de la escena. Solo se muestran sus mallas; no se ejecutan sus scripts.")]
        public GameObject model;
        public Sprite image;
        public Vector3 rotation;
    }
}
