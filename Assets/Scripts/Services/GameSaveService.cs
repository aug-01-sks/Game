using System;
using System.IO;
using UnityEngine;

/// <summary>
/// 只负责 BattleSaveData 与磁盘 JSON 之间的转换。
/// </summary>
public sealed class GameSaveService
{
    public const int CurrentVersion = 1;
    private const string SaveFileName = "battle-save.json";

    public string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

    public bool Save(BattleSaveData data)
    {
        if (!IsValid(data))
        {
            Debug.LogError("保存失败：存档数据不完整。");
            return false;
        }

        try
        {
            data.version = CurrentVersion;
            File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("保存游戏失败：" + exception.Message);
            return false;
        }
    }

    public bool TryLoad(out BattleSaveData data)
    {
        data = null;

        if (!File.Exists(SavePath))
        {
            return false;
        }

        try
        {
            data = JsonUtility.FromJson<BattleSaveData>(File.ReadAllText(SavePath));
            if (!IsValid(data) || data.version != CurrentVersion)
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

    public bool HasSave()
    {
        return TryLoad(out _);
    }

    public void DeleteSave()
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

    private static bool IsValid(BattleSaveData data)
    {
        return data != null && data.player != null && data.enemy != null;
    }
}
