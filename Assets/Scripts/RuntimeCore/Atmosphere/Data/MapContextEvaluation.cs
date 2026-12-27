using System;
using UnityEngine;

[Serializable]
public struct MapContextEvaluation
{
    public string MapKey;
    public int ZoneNumber;
    public int LeafIndex;
    public bool CurrentZoneHasInfo;
    public bool DistanceFogEnabled;
    public bool HasDistanceFogEnd;
    public bool ObservedIndoor;
    public bool IsIndoor;
    public float IndoorWeight;
    public float SignedTransitionDepth;
    public bool SunShouldAffect;
    public string ZoneTag;
    public float WorldScaleFactor;
    public float MapAverageIndoorFogEnd;
    public float ActiveSourceFogEnd;
    public bool HasMapSunRotation;
    public Vector3 MapSunEulerDegrees;
    public bool HasMapMoonRotation;
    public Vector3 MapMoonEulerDegrees;
}
