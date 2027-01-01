using System;
using UnityEngine;
using System.Collections.Generic;

[Serializable]
public sealed class SaveGameData
{
    public int version = 1;
    public int seed;
    public float worldOffsetX;
    public float worldOffsetZ;
    public bool hasBathyscapheState;
    public float bathyscapheX;
    public float bathyscapheY;
    public float bathyscapheZ;
    public float bathyscapheYaw;
    public int leftMotorLevel;
    public int rightMotorLevel;
    public bool hasHelmSettings;
    public float cruise;
    public float altitude;
    public bool manualDepth;
    public bool ended;
    public bool hasPlayerState;
    public bool isSwimming;
    public float swimmerX;
    public float swimmerY;
    public float swimmerZ;
    public float swimmerYaw;
    public float swimmerPitch;
    public float oxygen = 100f;
    public int health;
    public float fullSeconds;
    public float healing;
    public int wood;
    public int metal;
    public int crystals;
    public int plans;
    public List<Vector2Int> discoveries = new();
    public int coins;
    public int biomass;
    public int food;
    public float hunger = 100f;
    public List<string> collectedResources = new List<string>();
    public List<string> openedChests = new();
    public List<string> purchasedModules = new List<string>();
}
