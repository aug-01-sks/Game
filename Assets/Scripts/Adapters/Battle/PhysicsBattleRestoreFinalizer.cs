using System;
using Rpg.Contracts;
using UnityEngine;

namespace Rpg.Adapters.Battle
{
    public sealed class PhysicsBattleRestoreFinalizer : IBattleRestoreFinalizer
    {
        public bool Complete()
        {
            try
            {
                Physics.SyncTransforms();
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return false;
            }
        }
    }
}
