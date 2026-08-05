using System.Collections;
using System.Collections.Generic;
using System;
using System.IO;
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

public static class GameSaveSystem
{
    private const int CurrentVersion = 1;
    private const string SaveFileName = "battle-save.json";
    private static bool continueRequested;
    public static string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

    public static bool Save(PlayerHealth player, Enemy enemy)
    {
        if (player == null || enemy == null)
        {
            Debug.LogError("保存失败：找不到玩家或敌人。");
            return false;
        }

        if (player.IsDead || enemy.IsDead)
        {
            Debug.LogWarning("战斗已经结束，不能保存当前进度。");
            return false;
        }

        BattleSaveData data = new BattleSaveData
        {
            version = CurrentVersion,
            sceneName = GameSceneNames.Battle,

            player = new ActorSaveData 
            { 
                position = player.transform.position,
                rotation = player.transform.rotation,
                health = player.CurrentHealth
            },

            enemy = new ActorSaveData
            {
                position = enemy.transform.position,
                rotation = enemy.transform.rotation,
                health = enemy.CurrentHealth
            }
        };

        try
        {
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SavePath, json);
            return true;
        }

        catch (Exception exception)
        {
            Debug.LogError("保存游戏失败：" + exception.Message);
            return false;
        }
    }

    public static bool TryLoad(out BattleSaveData data)
    {
        data = null;
        if (!File.Exists(SavePath))
            return false;
        try
        {
            string json = File.ReadAllText(SavePath);
            data = JsonUtility.FromJson<BattleSaveData>(json);

            if (data == null || data.version != CurrentVersion || data.player == null || data.enemy == null)
            {
                data = null;
                return false;
            }
            return true;
        }

        catch (Exception exception)
        {
            Debug.LogError("读取存档失败：" + exception.Message);
            data = null;
            return false;
        }
    }

    public static bool HasSave()
    {
        return TryLoad(out _);
    }

    public static void DeleteSave()
    {
        try
        {
            if (File.Exists(SavePath))
            {
                File.Delete(SavePath);
            }
        }

        catch (Exception exception)
        {
            Debug.LogError("删除存档失败：" + exception.Message);
        }
    }

    public static void RequestContinue()
    {
        continueRequested = true;
    }

    public static void CancelContinue()
    {
        continueRequested = false;
    }

    public static bool ConsumeContinueRequest()
    {
        bool requeset = continueRequested;
        continueRequested = false;
        return requeset;
    }
}
