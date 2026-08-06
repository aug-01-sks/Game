using System;
using UnityEngine;

[Serializable]
public sealed class ActorSaveData
{
    public Vector3 position;
    public Quaternion rotation;
    public int health;
}

[Serializable]
public sealed class BattleSaveData
{
    public int version = 1;
    public string sceneName;
    public ActorSaveData player;
    public ActorSaveData enemy;
}
