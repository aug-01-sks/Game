using System;
using System.IO;
using Rpg.Contracts;
using Rpg.Infrastructure.Persistence;
using Rpg.Models;
using UnityEngine;

namespace Rpg.Services
{
    public interface ISaveFileSystem
    {
        bool Exists(string path);
        string ReadAllText(string path);
        void WriteAllText(string path, string contents);
        void Move(string source, string destination);
        void Replace(string source, string destination);
        void Delete(string path);
    }

    public interface ISaveJsonSerializer
    {
        string Serialize(V1BattleSaveRecord record, bool prettyPrint);
        bool TryDeserialize(string json, out V1BattleSaveRecord record);
    }

    public interface ISaveLog
    {
        void Error(string message);
    }

    public sealed class SystemSaveFileSystem : ISaveFileSystem
    {
        public bool Exists(string path) => File.Exists(path);
        public string ReadAllText(string path) => File.ReadAllText(path);
        public void WriteAllText(string path, string contents) => File.WriteAllText(path, contents);
        public void Move(string source, string destination) => File.Move(source, destination);
        public void Replace(string source, string destination) => File.Replace(source, destination, null);
        public void Delete(string path) => File.Delete(path);
    }

    public sealed class UnitySaveJsonSerializer : ISaveJsonSerializer
    {
        public string Serialize(V1BattleSaveRecord record, bool prettyPrint)
        {
            return JsonUtility.ToJson(record, prettyPrint);
        }

        public bool TryDeserialize(string json, out V1BattleSaveRecord record)
        {
            record = null;
            if (!V1BattleSaveJsonShapeValidator.IsComplete(json))
            {
                return false;
            }

            try
            {
                record = JsonUtility.FromJson<V1BattleSaveRecord>(json);
                return record != null;
            }
            catch (Exception)
            {
                record = null;
                return false;
            }
        }
    }

    public sealed class UnitySaveLog : ISaveLog
    {
        public void Error(string message)
        {
            Debug.LogError(message);
        }
    }

    /// <summary>
    /// 在 battle snapshot 与磁盘上的 v1 JSON 之间提供验证、映射和原子替换。
    /// </summary>
    public sealed class GameSaveService : IBattleSavePort<BattleSnapshot, ActorHealthLimits>
    {
        public const int CurrentVersion = V1BattleSaveMapper.CurrentVersion;
        private const string SaveFileName = "battle-save.json";

        private readonly ISaveFileSystem fileSystem;
        private readonly ISaveJsonSerializer serializer;
        private readonly ISaveLog log;

        public GameSaveService()
            : this(
                Path.Combine(Application.persistentDataPath, SaveFileName),
                new SystemSaveFileSystem(),
                new UnitySaveJsonSerializer(),
                new UnitySaveLog())
        {
        }

        public GameSaveService(
            string savePath,
            ISaveFileSystem fileSystem,
            ISaveJsonSerializer serializer,
            ISaveLog log)
        {
            if (string.IsNullOrWhiteSpace(savePath))
            {
                throw new ArgumentException("A save path is required.", nameof(savePath));
            }

            SavePath = savePath;
            this.fileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
            this.serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
            this.log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public string SavePath { get; }

        public bool Save(BattleSnapshot snapshot)
        {
            if (!V1BattleSaveMapper.TryToRecord(snapshot, out V1BattleSaveRecord record))
            {
                log.Error("保存失败：存档数据不完整。");
                return false;
            }

            string temporaryPath = SavePath + ".tmp";
            try
            {
                TryDelete(temporaryPath);
                fileSystem.WriteAllText(temporaryPath, serializer.Serialize(record, true));

                if (fileSystem.Exists(SavePath))
                {
                    fileSystem.Replace(temporaryPath, SavePath);
                }
                else
                {
                    fileSystem.Move(temporaryPath, SavePath);
                }

                return true;
            }
            catch (Exception exception)
            {
                log.Error("保存游戏失败：" + exception.Message);
                return false;
            }
            finally
            {
                TryDelete(temporaryPath);
            }
        }

        public bool TryLoad(out BattleSnapshot snapshot)
        {
            return TryLoad(ActorHealthLimits.Conservative, out snapshot);
        }

        public bool TryLoad(ActorHealthLimits healthLimits, out BattleSnapshot snapshot)
        {
            snapshot = null;
            if (!fileSystem.Exists(SavePath))
            {
                return false;
            }

            try
            {
                string json = fileSystem.ReadAllText(SavePath);
                return serializer.TryDeserialize(json, out V1BattleSaveRecord record) &&
                       V1BattleSaveMapper.TryToSnapshot(record, healthLimits, out snapshot);
            }
            catch (Exception exception)
            {
                log.Error("读取存档失败：" + exception.Message);
                snapshot = null;
                return false;
            }
        }

        public bool HasSave()
        {
            return TryLoad(out _);
        }

        public bool TryDeleteSave()
        {
            try
            {
                if (fileSystem.Exists(SavePath))
                {
                    fileSystem.Delete(SavePath);
                }

                return true;
            }
            catch (Exception exception)
            {
                log.Error("删除存档失败：" + exception.Message);
                return false;
            }
        }

        public void DeleteSave()
        {
            TryDeleteSave();
        }

        private void TryDelete(string path)
        {
            try
            {
                if (fileSystem.Exists(path))
                {
                    fileSystem.Delete(path);
                }
            }
            catch (Exception exception)
            {
                log.Error("清理临时存档失败：" + exception.Message);
            }
        }
    }
}
